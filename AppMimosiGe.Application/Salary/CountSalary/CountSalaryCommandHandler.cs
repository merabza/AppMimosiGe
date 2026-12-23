using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.Salary.Models;
using AppMimosiGeShared.Contracts.Errors;
using AppMimosiGeShared.Contracts.V1.Responses;
using MimosiGeCore.Domain.Models;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.Domain.Abstractions;
using SystemTools.SharedKernel;

namespace AppMimosiGe.Application.Salary.CountSalary;

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class CountSalaryCommandHandler(ISalaryRepository repository, IUnitOfWork unitOfWork)
    : ICommandHandler<CountSalaryCommand, SalaryCountResponse>
{
    //Access-ის CountSalary: უწყისის სტრიქონები (დეტალებით) და ტიპი 1-ის მდგენელები იშლება, ხელით შეტანილი
    //მდგენელები რჩება, შემდეგ ყველაფერი თავიდან ითვლება. ბრძანებით დანიშნული ხელფასის მდგენელები და ბრძანებების
    //კავშირებიც თავიდან იწერება (D227, D230). ყველაფერი ერთი SaveChanges-ით (ერთ ტრანზაქციაში). დადასტურებას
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
        SalaryOrderPartsResult orderParts = SalaryOrderPartsCalculator.Calculate(header.ShChargeDate,
            await repository.GetSalaryAssignments(cancellationToken), contracts.ToDictionary(x => x.Id),
            await repository.GetHolidays(cancellationToken), await repository.GetWeekDaysOrders(cancellationToken));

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

        //ჩვეულებრივ კონტრაქტს წინა თვის გაკვეთილები ეკუთვნის, NextMonth-ისას იმავე თვისა
        DateTime from = SalaryCalculator.LineMonthDate(header.ShChargeDate);
        var input = new SalaryCalculationInput(header.ShChargeDate, contracts,
            await repository.GetLessonRows(from, from.AddMonths(2), cancellationToken),
            (await repository.GetOperationMonths(cancellationToken)).ToHashSet(),
            await repository.GetHourRates(cancellationToken),
            await repository.GetPartTypeCountPlaces(cancellationToken), [
                .. manualParts,
                .. orderParts.Parts.Select(x =>
                    new SalaryPartData(x.TeacherContractId, x.SalaryPartTypeId, x.Amount))
            ]);
        SalaryCalculationResult result = SalaryCalculator.Calculate(input);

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

        foreach (int orderId in orderParts.UsedOrderIds)
        {
            header.SalaryHeaderOrders.Add(new SalaryHeaderOrder { SalaryOrderId = orderId });
        }

        foreach (CalculatedSalaryLine line in result.Lines)
        {
            header.SalaryLines.Add(ToSalaryLine(line));
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new SalaryCountResponse(result.LessonParts.Count, result.Lines.Count,
            result.Lines.Sum(x => x.Details.Count), orderParts.Parts.Count);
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
