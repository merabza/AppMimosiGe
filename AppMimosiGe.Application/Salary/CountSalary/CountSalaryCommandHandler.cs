using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.Balances;
using AppMimosiGe.Application.LessonGenerator.GenerateGroupsLessons;
using AppMimosiGe.Application.Salary.Models;
using AppMimosiGeShared.Contracts.Errors;
using AppMimosiGeShared.Contracts.V1.Responses;
using MimosiGeCore.Domain.Models;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.Domain.Abstractions;
using SystemTools.SharedKernel;

namespace AppMimosiGe.Application.Salary.CountSalary;

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class CountSalaryCommandHandler(
    ISalaryRepository repository,
    IBalancesRepository balancesRepository,
    ICommandHandler<GenerateGroupsLessonsCommand, LessonsGenerationResponse> lessonsGenerator,
    IUnitOfWork unitOfWork) : ICommandHandler<CountSalaryCommand, SalaryCountResponse>
{
    //Access-ის CountSalary: უწყისის სტრიქონები (დეტალებით) და ტიპი 1-ის მდგენელები იშლება, ხელით შეტანილი
    //მდგენელები რჩება, შემდეგ ყველაფერი თავიდან ითვლება. ბრძანებით დანიშნული ხელფასის მდგენელები და ბრძანებების
    //კავშირებიც თავიდან იწერება (D227, D230), ისევე როგორც ხელფასიდან დაკავებული სწავლის საფასურის გამოქვითვები,
    //დანამატები და მოსწავლეების გადახდები (AppMimosiGe#14). დაუბეგრავი მინიმუმის ნაშთი იმავე წლის წინა უწყისებიდან
    //ითვლება (AppMimosiGe#17). ყველაფერი ერთი SaveChanges-ით (ერთ ტრანზაქციაში). დადასტურებას
    //("Clear old data?") UI ითხოვს
    public async Task<Result<SalaryCountResponse>> Handle(CountSalaryCommand command,
        CancellationToken cancellationToken)
    {
        SalaryHeader? header = await repository.GetHeaderWithDataForChange(command.ShId, cancellationToken);
        if (header is null)
        {
            return SalaryErrors.SalaryHeaderNotFound;
        }

        List<SalaryContractData> contracts = await repository.GetContracts(cancellationToken);
        SalaryOrderPartsResult orderParts = SalaryOrderPartsCalculator.Calculate(header.ShSalaryMonth,
            await repository.GetSalaryAssignments(cancellationToken), contracts.ToDictionary(x => x.Id),
            await repository.GetHolidays(cancellationToken));

        List<SalaryPartData> manualParts =
        [
            .. header.SalaryParts
                .Where(x => x.SalaryPartTypeId != SalaryCalculator.LessonSalaryPartTypeId && x.SalaryOrderId is null)
                .Select(x => new SalaryPartData(x.TeacherContractId, x.SalaryPartTypeId, x.SpAmount))
        ];
        if (await DuplicatedOrderParts(orderParts, manualParts, cancellationToken) is { } duplicatesError)
        {
            return duplicatesError;
        }

        List<TuitionOrderData> tuitionOrders =
            await repository.GetTuitionOrders(header.ShChargeDate, cancellationToken);
        if (tuitionOrders.Count > 0)
        {
            //დავალიანება გაკვეთილებიდან ითვლება, ამიტომ ჯერ შეცვლილი ჯგუფების გაკვეთილები განახლდება (როგორც
            //RecountBalances-ში); თითო ჯგუფი ცალკე ტრანზაქციაა
            Result<LessonsGenerationResponse> lessons =
                await lessonsGenerator.Handle(new GenerateGroupsLessonsCommand(true, false), cancellationToken);
            if (lessons.IsFailure)
            {
                return Result.Failure<SalaryCountResponse>(lessons.Error);
            }
        }

        Dictionary<int, TaxFreeOrderData> taxFreeOrders =
            TaxFreeMinimum.OrdersInForce(await repository.GetTaxFreeOrders(header.ShTransferDate, cancellationToken));
        Dictionary<int, decimal> taxFreeRemaining = TaxFreeMinimum.Remaining(taxFreeOrders,
            await repository.GetUsedTaxFreeAmounts(header.ShId, header.ShTransferDate, cancellationToken));

        //ჩვეულებრივ კონტრაქტს უწყისის თვის გაკვეთილები ეკუთვნის, NextMonth-ისას შემდეგი თვისა
        DateTime from = header.ShSalaryMonth;
        var input = new SalaryCalculationInput(from, contracts,
            await repository.GetLessonRows(from, from.AddMonths(2), cancellationToken),
            (await repository.GetOperationMonths(cancellationToken)).ToHashSet(),
            await repository.GetHourRates(cancellationToken),
            await repository.GetPartTypeCountPlaces(cancellationToken), [
                .. manualParts,
                .. orderParts.Parts.Select(x =>
                    new SalaryPartData(x.TeacherContractId, x.SalaryPartTypeId, x.Amount))
            ], taxFreeRemaining);
        SalaryCalculationResult result = SalaryCalculator.Calculate(input);

        List<Payment> payments = await repository.GetSalaryPaymentsForChange(header.ShId, header.ShChargeDate,
            [.. tuitionOrders.Select(x => x.StudentContractId)], cancellationToken);
        Dictionary<int, decimal> debts = await TuitionPayments.ReadDebts(repository, balancesRepository,
            tuitionOrders, payments, header.ShChargeDate, cancellationToken);
        List<TuitionDeduction> deductions = TuitionDeductionCalculator.Calculate(tuitionOrders, debts,
            contracts.ToDictionary(x => x.Id), [
                .. input.ManualParts,
                .. result.LessonParts.Select(x =>
                    new SalaryPartData(x.TeacherContractId, SalaryCalculator.LessonSalaryPartTypeId, x.Amount))
            ], input.PartTypeCountPlaces, taxFreeRemaining);
        if (await TuitionPayments.Write(repository, header, deductions, payments, cancellationToken) is
            { } paymentsError)
        {
            return paymentsError;
        }

        List<SalaryPart> tuitionParts = [.. deductions.SelectMany(ToSalaryParts)];
        if (tuitionParts.Count > 0)
        {
            result = SalaryCalculator.Calculate(input with
            {
                ManualParts =
                [
                    .. input.ManualParts,
                    .. tuitionParts.Select(x =>
                        new SalaryPartData(x.TeacherContractId, x.SalaryPartTypeId, x.SpAmount))
                ]
            });
        }

        Dictionary<int, int> humans = contracts.Where(x => !x.IndEnt).ToDictionary(x => x.Id, x => x.TeacherHumanId);
        List<DateTime> monthsToRecount = await MonthsToRecount(header, result.Lines, humans, cancellationToken);
        RemoveCalculatedData(header);

        foreach (CalculatedSalaryPart part in result.LessonParts)
        {
            header.SalaryParts.Add(new SalaryPart
            {
                TeacherContractId = part.TeacherContractId,
                SalaryPartTypeId = SalaryCalculator.LessonSalaryPartTypeId,
                SpAmount = part.Amount
            });
        }

        foreach (CalculatedSalaryOrderPart part in orderParts.Parts)
        {
            header.SalaryParts.Add(new SalaryPart
            {
                TeacherContractId = part.TeacherContractId,
                SalaryPartTypeId = part.SalaryPartTypeId,
                SpAmount = part.Amount,
                SalaryOrderId = part.SalaryOrderId
            });
        }

        foreach (SalaryPart part in tuitionParts)
        {
            header.SalaryParts.Add(part);
        }

        foreach (int orderId in orderParts.UsedOrderIds.Concat(deductions.Select(x => x.Order.OrderId))
                     .Concat(UsedTaxFreeOrderIds(result.Lines, humans, taxFreeOrders)))
        {
            header.SalaryHeaderOrders.Add(new SalaryHeaderOrder { SalaryOrderId = orderId });
        }

        foreach (CalculatedSalaryLine line in result.Lines)
        {
            header.SalaryLines.Add(ToSalaryLine(line));
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new SalaryCountResponse(result.LessonParts.Count, result.Lines.Count,
            result.Lines.Sum(x => x.Details.Count), orderParts.Parts.Count, deductions.Count,
            await ManualDeductionEmployees(tuitionOrders, manualParts, cancellationToken), monthsToRecount);
    }

    //ბრძანება (გაუქმებაც), რომელიც უწყისის რომელიმე სტრიქონის ადამიანზე მოქმედებს. humans: კონტრაქტი → ადამიანი, ინდ.
    //მეწარმეების გარეშე
    private static IEnumerable<int> UsedTaxFreeOrderIds(IReadOnlyList<CalculatedSalaryLine> lines,
        Dictionary<int, int> humans, Dictionary<int, TaxFreeOrderData> orders)
    {
        return lines.Where(x => humans.ContainsKey(x.TeacherContractId)).Select(x => humans[x.TeacherContractId])
            .Distinct().Where(orders.ContainsKey).Select(x => orders[x].OrderId);
    }

    //თუ ამ უწყისში დაუბეგრავი თანხა შეიცვალა, იმავე წლის შემდეგი უწყისები ძველი ნაშთით დათვლილი რჩება (AppMimosiGe#17):
    //თავიდან არ ითვლება, მომხმარებელი ფრთხილდება
    private async Task<List<DateTime>> MonthsToRecount(SalaryHeader header, IReadOnlyList<CalculatedSalaryLine> lines,
        Dictionary<int, int> humans, CancellationToken cancellationToken)
    {
        List<int> changedHumans =
        [
            .. header.SalaryLines.Select(x => (x.TeacherContractId, Amount: -x.SaTaxFreeAmount))
                .Concat(lines.Select(x => (x.TeacherContractId, Amount: x.TaxFreeAmount)))
                .Where(x => humans.ContainsKey(x.TeacherContractId)).GroupBy(x => humans[x.TeacherContractId])
                .Where(g => g.Sum(x => x.Amount) != 0m).Select(g => g.Key)
        ];
        return changedHumans.Count == 0
            ? []
            : await repository.GetLaterCountedMonths(header.ShId, header.ShTransferDate, changedHumans,
                cancellationToken);
    }

    //გამოქვითვა დადებითი თანხით იწერება; 0-ის ტოლი დანამატი არ იწერება
    private static IEnumerable<SalaryPart> ToSalaryParts(TuitionDeduction deduction)
    {
        yield return TuitionPart(deduction, TuitionFromSalary.DeductionPartTypeId, deduction.Amount);
        if (deduction.Bonus > 0m)
        {
            yield return TuitionPart(deduction, TuitionFromSalary.BonusPartTypeId, deduction.Bonus);
        }
    }

    private static SalaryPart TuitionPart(TuitionDeduction deduction, int partTypeId, decimal amount)
    {
        return new SalaryPart
        {
            TeacherContractId = deduction.Order.TeacherContractId,
            SalaryPartTypeId = partTypeId,
            SpAmount = amount,
            SalaryOrderId = deduction.Order.OrderId
        };
    }

    //ხელით ჩაწერილი გამოქვითვა შეიძლება იგივე საფასური იყოს: გამოთვლა არ ჩერდება, მომხმარებელი ფრთხილდება
    private async Task<List<string>> ManualDeductionEmployees(List<TuitionOrderData> tuitionOrders,
        List<SalaryPartData> manualParts, CancellationToken cancellationToken)
    {
        HashSet<int> contractIds =
        [
            .. manualParts.Where(x => x.SalaryPartTypeId == TuitionFromSalary.DeductionPartTypeId)
                .Select(x => x.TeacherContractId).Intersect(tuitionOrders.Select(x => x.TeacherContractId))
        ];
        if (contractIds.Count == 0)
        {
            return [];
        }

        List<LookupItemResponse> employees = await repository.GetEmployeeLookups(cancellationToken);
        return [.. employees.Where(x => contractIds.Contains(x.Id)).Select(x => x.Name)];
    }

    //D229: ბრძანების ხელფასი და იმავე თანამშრომლის იმავე სახის ხელით ჩაწერილი მდგენელი ორმაგი ხელფასი იქნებოდა
    private async Task<Error?> DuplicatedOrderParts(SalaryOrderPartsResult orderParts,
        List<SalaryPartData> manualParts, CancellationToken cancellationToken)
    {
        HashSet<int> duplicatedContractIds =
        [
            .. orderParts.Parts.Where(orderPart => manualParts.Any(manualPart =>
                    manualPart.TeacherContractId == orderPart.TeacherContractId &&
                    manualPart.SalaryPartTypeId == orderPart.SalaryPartTypeId))
                .Select(orderPart => orderPart.TeacherContractId)
        ];
        if (duplicatedContractIds.Count == 0)
        {
            return null;
        }

        List<LookupItemResponse> employees = await repository.GetEmployeeLookups(cancellationToken);
        return SalaryErrors.ManualPartDuplicatesOrder([
            .. employees.Where(x => duplicatedContractIds.Contains(x.Id)).Select(x => x.Name)
        ]);
    }

    //დეტალებს ბაზა შლის კასკადით
    private void RemoveCalculatedData(SalaryHeader header)
    {
        foreach (SalaryLine line in header.SalaryLines.ToList())
        {
            repository.RemoveLine(line);
        }

        foreach (SalaryPart part in header.SalaryParts.Where(x =>
                     x.SalaryPartTypeId == SalaryCalculator.LessonSalaryPartTypeId || x.SalaryOrderId is not null)
                     .ToList())
        {
            repository.RemovePart(part);
        }

        foreach (SalaryHeaderOrder headerOrder in header.SalaryHeaderOrders.ToList())
        {
            repository.RemoveHeaderOrder(headerOrder);
        }
    }

    private static SalaryLine ToSalaryLine(CalculatedSalaryLine line)
    {
        return new SalaryLine
        {
            TeacherContractId = line.TeacherContractId,
            SaNetAmountRound = line.NetAmountRound,
            SaAmountGross = line.AmountGross,
            SaPension2 = line.Pension2,
            SaGrossMinusPension = line.GrossMinusPension,
            SaIncomeTax = line.IncomeTax,
            SaGamokvitva = line.Gamokvitva,
            SaPension4 = line.Pension4,
            SaAmountNet = line.AmountNet,
            SaMonthDate = line.MonthDate,
            RsQuoteTypeId = line.RsQuoteTypeId,
            SaIndividualIncomeTax = line.IndividualIncomeTax,
            SaTaxFreeAmount = line.TaxFreeAmount,
            SalaryLinesDetails = new List<SalaryLineDetail>(line.Details.Select(x => new SalaryLineDetail
            {
                GroupId = x.GroupId,
                SadAmount = x.Amount,
                SadHoursCount = x.HoursCount,
                SadHourCost = x.HourCost
            }))
        };
    }
}
