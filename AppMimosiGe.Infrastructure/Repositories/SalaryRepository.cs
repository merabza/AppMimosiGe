using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.GroupOrders.Models;
using AppMimosiGe.Application.Salary;
using AppMimosiGe.Application.Salary.Models;
using AppMimosiGeShared.Contracts.V1.Responses;
using Microsoft.EntityFrameworkCore;
using MimosiGeCore.Application.Abstractions;
using MimosiGeCore.Domain.Models;

namespace AppMimosiGe.Infrastructure.Repositories;

public sealed class SalaryRepository(IMimosiGeDbContext context) : ISalaryRepository
{
    public Task<List<SalaryHeaderRowResponse>> GetHeaders(CancellationToken cancellationToken = default)
    {
        return context.SalaryHeaders.AsNoTracking().OrderBy(h => h.ShChargeDate).ThenBy(h => h.ShId).Select(h =>
            new SalaryHeaderRowResponse(h.ShId, h.ShSalaryMonth, h.ShChargeDate, h.ShTransferDate, h.SalaryLines.Count,
                h.SalaryLines.Sum(l => (decimal?)l.SaAmountNet) ?? 0m)).ToListAsync(cancellationToken);
    }

    //მდგენელები თანამშრომლით; სტრიქონები Access-ის ქვეფორმის რიგით (დარიცხული თანხა კლებადობით, თანამშრომელი);
    //დეტალები თანამშრომლით და ჯგუფით
    public async Task<SalaryHeaderResponse?> GetHeader(int shId, CancellationToken cancellationToken = default)
    {
        SalaryHeader? header = await context.SalaryHeaders.AsNoTracking()
            .SingleOrDefaultAsync(h => h.ShId == shId, cancellationToken);
        if (header is null)
        {
            return null;
        }

        var partRows = await context.SalaryParts.AsNoTracking().Where(p => p.ShId == shId)
            .Select(p => new
            {
                p.SpId,
                p.TeacherContractId,
                EmployeeName =
                    p.TeacherContract.TeacherHuman.LastName + " " + p.TeacherContract.TeacherHuman.FirstName +
                    " / " + p.TeacherContract.ContractNumber,
                p.SalaryPartTypeId,
                SalaryPartTypeName = p.SalaryPartType == null ? null : p.SalaryPartType.SptName,
                p.SpAmount,
                p.SalaryOrderId,
                OrderNumberYear = p.SalaryOrder == null ? (int?)null : p.SalaryOrder.NumberYear,
                OrderNumber = p.SalaryOrder == null ? (int?)null : p.SalaryOrder.Number
            }).OrderBy(p => p.EmployeeName).ThenBy(p => p.SalaryPartTypeId).ThenBy(p => p.SpId)
            .ToListAsync(cancellationToken);
        List<SalaryPartResponse> parts =
        [
            .. partRows.Select(p => new SalaryPartResponse(p.SpId, p.TeacherContractId, p.EmployeeName,
                p.SalaryPartTypeId, p.SalaryPartTypeName, p.SpAmount, p.SalaryOrderId,
                p.OrderNumberYear is { } numberYear && p.OrderNumber is { } number
                    ? new OrderNumber(numberYear, number).ToString()
                    : null))
        ];

        List<SalaryLineResponse> lines = await context.SalaryLines.AsNoTracking().Where(l => l.ShId == shId)
            .Select(l => new
            {
                Line = l,
                EmployeeName =
                    l.TeacherContract.TeacherHuman.LastName + " " + l.TeacherContract.TeacherHuman.FirstName +
                    " / " + l.TeacherContract.ContractNumber
            }).OrderByDescending(x => x.Line.SaAmountGross).ThenBy(x => x.EmployeeName).ThenBy(x => x.Line.SaId)
            .Select(x => new SalaryLineResponse(x.Line.SaId, x.Line.TeacherContractId, x.EmployeeName,
                x.Line.SaNetAmountRound, x.Line.SaAmountGross, x.Line.SaPension2, x.Line.SaGrossMinusPension,
                x.Line.SaIncomeTax, x.Line.SaGamokvitva, x.Line.SaPension4, x.Line.SaAmountNet, x.Line.SaMonthDate,
                x.Line.RsQuoteTypeId, x.Line.SaIndividualIncomeTax,
                x.Line.SaTaxFreeAmount)).ToListAsync(cancellationToken);

        List<SalaryLineDetailResponse> details = await context.SalaryLinesDetails.AsNoTracking()
            .Where(d => d.SalaryLine.ShId == shId).Select(d => new
            {
                d.SadId,
                d.SaId,
                EmployeeName =
                    d.SalaryLine.TeacherContract.TeacherHuman.LastName + " " +
                    d.SalaryLine.TeacherContract.TeacherHuman.FirstName + " / " +
                    d.SalaryLine.TeacherContract.ContractNumber,
                d.GroupId,
                d.Group.GroupCode,
                d.SadHoursCount,
                d.SadAmount,
                d.SadHourCost
            }).OrderBy(d => d.EmployeeName).ThenBy(d => d.GroupCode).ThenBy(d => d.SadId).Select(d =>
                new SalaryLineDetailResponse(d.SadId, d.SaId, d.EmployeeName, d.GroupId, d.GroupCode, d.SadHoursCount,
                    d.SadAmount, d.SadHourCost)).ToListAsync(cancellationToken);

        return new SalaryHeaderResponse(header.ShId, header.ShSalaryMonth, header.ShChargeDate, header.ShTransferDate,
            parts, lines, details);
    }

    public Task<SalaryHeader?> GetHeaderForChange(int shId, CancellationToken cancellationToken = default)
    {
        return context.SalaryHeaders.SingleOrDefaultAsync(h => h.ShId == shId, cancellationToken);
    }

    public Task<SalaryHeader?> GetHeaderWithDataForChange(int shId, CancellationToken cancellationToken = default)
    {
        return context.SalaryHeaders.Include(h => h.SalaryParts).Include(h => h.SalaryLines)
            .Include(h => h.SalaryHeaderOrders).AsSplitQuery().SingleOrDefaultAsync(h => h.ShId == shId, cancellationToken);
    }

    public Task<bool> HeaderExists(int shId, CancellationToken cancellationToken = default)
    {
        return context.SalaryHeaders.AnyAsync(h => h.ShId == shId, cancellationToken);
    }

    public Task<bool> MonthHasHeader(DateTime salaryMonth, int? exceptShId,
        CancellationToken cancellationToken = default)
    {
        return context.SalaryHeaders.AnyAsync(h => h.ShSalaryMonth == salaryMonth && h.ShId != exceptShId,
            cancellationToken);
    }

    public async Task<bool> HeaderHasData(int shId, CancellationToken cancellationToken = default)
    {
        return await context.SalaryParts.AnyAsync(p => p.ShId == shId, cancellationToken) ||
               await context.SalaryLines.AnyAsync(l => l.ShId == shId, cancellationToken);
    }

    public Task<SalaryPart?> GetPartForChange(int spId, CancellationToken cancellationToken = default)
    {
        return context.SalaryParts.SingleOrDefaultAsync(p => p.SpId == spId, cancellationToken);
    }

    public Task<bool> EmployeeExists(int teacherContractId, CancellationToken cancellationToken = default)
    {
        return context.TeacherContracts.AnyAsync(x => x.Id == teacherContractId, cancellationToken);
    }

    public Task<SalaryPartTypeLookupResponse?> GetPartType(int sptId, CancellationToken cancellationToken = default)
    {
        return context.SalaryPartTypes.AsNoTracking().Where(x => x.SptId == sptId)
            .Select(x => new SalaryPartTypeLookupResponse(x.SptId, x.SptName, x.SptCountPlaceId))
            .SingleOrDefaultAsync(cancellationToken);
    }

    //Access-ის ჩამოსაშლელი სიის მსგავსად ყველა კონტრაქტი, დასრულებულიც; სახელი უნიკალური ნომრით მთავრდება
    public Task<List<LookupItemResponse>> GetEmployeeLookups(CancellationToken cancellationToken = default)
    {
        return context.TeacherContracts.AsNoTracking()
            .Select(x => new
            {
                x.Id, Name = x.TeacherHuman.LastName + " " + x.TeacherHuman.FirstName + " / " + x.ContractNumber
            }).OrderBy(x => x.Name).Select(x => new LookupItemResponse(x.Id, x.Name))
            .ToListAsync(cancellationToken);
    }

    public Task<List<SalaryPartTypeLookupResponse>> GetPartTypeLookups(CancellationToken cancellationToken = default)
    {
        return context.SalaryPartTypes.AsNoTracking().OrderBy(x => x.SptId)
            .Select(x => new SalaryPartTypeLookupResponse(x.SptId, x.SptName, x.SptCountPlaceId))
            .ToListAsync(cancellationToken);
    }

    //vSalaryCountBase0shtc: ყველა კონტრაქტი
    public Task<List<SalaryContractData>> GetContracts(CancellationToken cancellationToken = default)
    {
        return context.TeacherContracts.AsNoTracking()
            .Select(x => new SalaryContractData(x.Id, x.PensionScheme, x.IndEnt, x.NextMonth, x.TeacherHumanId))
            .ToListAsync(cancellationToken);
    }

    //VR16TSBase1ChargeDates-ის JOIN-ები: მოსწავლის სტრიქონი ჯგუფის მოსწავლის სტრიქონით (იგივე კონტრაქტი) გაკვეთილის
    //ჯგუფს ეკუთვნის. სტატუსს, შემცვლელს და მაქსიმუმს SalaryCalculator ამუშავებს
    public Task<List<SalaryLessonStudentRow>> GetLessonRows(DateTime from, DateTime toExclusive,
        CancellationToken cancellationToken = default)
    {
        return context.LessonsByStudents.AsNoTracking()
            .Where(s => s.GroupByStudent != null && s.GroupByStudent.StudentContractId == s.StudentContractId &&
                        s.GroupByStudent.GroupId == s.Lesson.GroupId && s.Lesson.LessonDt >= from &&
                        s.Lesson.LessonDt < toExclusive).Select(s => new SalaryLessonStudentRow(s.LessonId,
                s.Lesson.GroupId, s.Lesson.TeacherContractId, s.Lesson.SubstituteTeacherContractId,
                s.Lesson.SalarySchemaId, s.Lesson.LessonDt, s.Lesson.LessonStatusId, s.HoursCount))
            .ToListAsync(cancellationToken);
    }

    public Task<List<DateTime>> GetOperationMonths(CancellationToken cancellationToken = default)
    {
        return context.OperationMonths.AsNoTracking().Select(x => x.MonthDate).ToListAsync(cancellationToken);
    }

    public Task<Dictionary<int, decimal>> GetHourRates(CancellationToken cancellationToken = default)
    {
        return context.TeacherSalarySchemes.AsNoTracking()
            .ToDictionaryAsync(x => x.Id, x => x.HourSalaryNet, cancellationToken);
    }

    public Task<Dictionary<int, int?>> GetPartTypeCountPlaces(CancellationToken cancellationToken = default)
    {
        return context.SalaryPartTypes.AsNoTracking()
            .ToDictionaryAsync(x => x.SptId, x => x.SptCountPlaceId, cancellationToken);
    }

    //დანიშვნის ბრძანებები მოხსნის თარიღით (პირველი დღე ხელფასის გარეშე), კონტრაქტის დასრულებითა და სამუშაო კვირის დღეებით
    public Task<List<SalaryAssignmentData>> GetSalaryAssignments(CancellationToken cancellationToken = default)
    {
        return context.SalaryOrders.AsNoTracking().Where(o => o.OrderType == ESalaryOrderType.Assignment).Select(o =>
            new SalaryAssignmentData(o.Id, o.TeacherContractId, o.SalaryPartTypeId ?? 0, o.OrderDate,
                o.GrossAmount ?? 0m, o.RemovalOrder == null ? (int?)null : o.RemovalOrder.Id,
                o.RemovalOrder == null ? (DateTime?)null : o.RemovalOrder.OrderDate, o.TeacherContract.ContractEndDate,
                o.SalaryOrderWeekDays.Select(d => d.WeekDayId).ToList()))
            .ToListAsync(cancellationToken);
    }

    //FinishDate შემდეგი სასწავლო წლის პირველი დღეა
    public async Task<List<TuitionOrderData>> GetTuitionOrders(DateTime chargeDate,
        CancellationToken cancellationToken = default)
    {
        var rows = await context.SalaryOrders.AsNoTracking().Where(o =>
            o.OrderType == ESalaryOrderType.TuitionDeduction && o.StudentContract != null &&
            o.OrderDate <= chargeDate && (o.EndDate == null || o.EndDate >= chargeDate) &&
            o.StudentContract.AcademicYear.FinishDate > chargeDate).Select(o => new
        {
            o.Id,
            o.NumberYear,
            o.Number,
            o.TeacherContractId,
            o.StudentContract!.ScId,
            o.StudentContract.StudentHumanId,
            StudentName =
                o.StudentContract.StudentHuman.LastName + " " + o.StudentContract.StudentHuman.FirstName + " / " +
                o.StudentContract.ContractNumber,
            o.FundingPercent
        }).OrderBy(o => o.Id).ToListAsync(cancellationToken);

        return
        [
            .. rows.Select(r => new TuitionOrderData(r.Id, new OrderNumber(r.NumberYear, r.Number).ToString(),
                r.TeacherContractId, r.ScId, r.StudentHumanId, r.StudentName, r.FundingPercent ?? 0m))
        ];
    }

    public Task<List<TaxFreeOrderData>> GetTaxFreeOrders(DateTime transferDate,
        CancellationToken cancellationToken = default)
    {
        return context.SalaryOrders.AsNoTracking().Where(o =>
            (o.OrderType == ESalaryOrderType.TaxFreeMinimum ||
             o.OrderType == ESalaryOrderType.TaxFreeMinimumCancellation) && o.OrderDate <= transferDate).Select(o =>
            new TaxFreeOrderData(o.Id, o.TeacherContract.TeacherHumanId, o.OrderDate,
                o.OrderType == ESalaryOrderType.TaxFreeMinimum ? o.TaxFreeAmount ?? 0m : 0m))
            .ToListAsync(cancellationToken);
    }

    public Task<Dictionary<int, decimal>> GetUsedTaxFreeAmounts(int shId, DateTime transferDate,
        CancellationToken cancellationToken = default)
    {
        var yearStart = new DateTime(transferDate.Year, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);
        return context.SalaryLines.AsNoTracking().Where(l =>
                l.SaTaxFreeAmount != 0m && l.SalaryHeader.ShTransferDate >= yearStart &&
                (l.SalaryHeader.ShTransferDate < transferDate ||
                 l.SalaryHeader.ShTransferDate == transferDate && l.ShId < shId))
            .GroupBy(l => l.TeacherContract.TeacherHumanId)
            .Select(g => new { TeacherHumanId = g.Key, Amount = g.Sum(l => l.SaTaxFreeAmount) })
            .ToDictionaryAsync(x => x.TeacherHumanId, x => x.Amount, cancellationToken);
    }

    public Task<List<DateTime>> GetLaterCountedMonths(int shId, DateTime transferDate,
        IReadOnlyCollection<int> teacherHumanIds, CancellationToken cancellationToken = default)
    {
        var nextYearStart = new DateTime(transferDate.Year + 1, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);
        return context.SalaryHeaders.AsNoTracking().Where(h =>
                h.ShTransferDate < nextYearStart &&
                (h.ShTransferDate > transferDate || h.ShTransferDate == transferDate && h.ShId > shId) &&
                h.SalaryLines.Any(l => teacherHumanIds.Contains(l.TeacherContract.TeacherHumanId)))
            .OrderBy(h => h.ShSalaryMonth).Select(h => h.ShSalaryMonth).ToListAsync(cancellationToken);
    }

    public Task<List<Payment>> GetSalaryPaymentsForChange(int shId, DateTime chargeDate,
        IReadOnlyCollection<int> scIds, CancellationToken cancellationToken = default)
    {
        DateTime nextDay = chargeDate.Date.AddDays(1);
        return context.Payments.Include(p => p.StudentContract).ThenInclude(c => c.StudentHuman).Where(p =>
                p.SalaryHeaderId == shId || p.SalaryHeaderId == null &&
                p.BankAccountId == TuitionFromSalary.SalaryBankAccountId && p.PayDate >= chargeDate.Date &&
                p.PayDate < nextDay && scIds.Contains(p.StudentContractId)).OrderBy(p => p.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<List<int>> GetLaterSalaryPaymentIds(DateTime chargeDate, IReadOnlyCollection<int> scIds,
        CancellationToken cancellationToken = default)
    {
        DateTime nextDay = chargeDate.Date.AddDays(1);
        return context.Payments.AsNoTracking().Where(p =>
                p.BankAccountId == TuitionFromSalary.SalaryBankAccountId && p.PayDate >= nextDay &&
                scIds.Contains(p.StudentContractId)).Select(p => p.Id).ToListAsync(cancellationToken);
    }

    public Task<List<StudentContract>> GetStudentContractsForChange(IReadOnlyCollection<int> scIds,
        CancellationToken cancellationToken = default)
    {
        return context.StudentContracts.Where(x => scIds.Contains(x.ScId)).ToListAsync(cancellationToken);
    }

    //მხოლოდ ცენტრის („ჩვენი“) დასვენება: მხოლოდ ოფიციალური დღე ხელფასის სამუშაო დღეა (AppMimosiGe#16)
    public Task<List<HolidayData>> GetHolidays(CancellationToken cancellationToken = default)
    {
        return context.Holidays.AsNoTracking().Where(h => h.IsOwn)
            .Select(h => new HolidayData(h.HolidayDate, h.IsYearly, h.ValidTo))
            .ToListAsync(cancellationToken);
    }

    //Access-ის ExportTransferFile-ის query (GROUP BY-ისა და განაცემის სახის INNER JOIN-ის გარეშე, D107)
    public async Task<List<TransferFileRow>> GetTransferFileRows(int shId,
        CancellationToken cancellationToken = default)
    {
        Dictionary<int, string> monthNames = await context.GeoMonths.AsNoTracking()
            .ToDictionaryAsync(x => x.GmnId, x => x.GmnName, cancellationToken);
        var lines = await context.SalaryLines.AsNoTracking().Where(l => l.ShId == shId).Select(l => new
        {
            l.TeacherContract.BankAccount,
            l.TeacherContract.TeacherHuman.LegalName,
            l.TeacherContract.TeacherHuman.FirstName,
            l.TeacherContract.TeacherHuman.LastName,
            l.TeacherContract.TeacherHuman.PersonalId,
            l.SaAmountNet,
            l.TeacherContract.Description,
            QuoteTypeName = l.TeacherContract.RsQuoteType == null ? null : l.TeacherContract.RsQuoteType.QtName,
            l.SaMonthDate
        }).ToListAsync(cancellationToken);

        return
        [
            .. lines.Select(l => new TransferFileRow(l.BankAccount, l.LegalName, l.FirstName, l.LastName, l.PersonalId,
                l.SaAmountNet, l.Description, l.QuoteTypeName,
                monthNames.GetValueOrDefault(l.SaMonthDate.Month, string.Empty), l.SaMonthDate.Year))
        ];
    }

    public Task<List<DeclarationFileRow>> GetDeclarationFileRows(DateTime from, DateTime toExclusive,
        CancellationToken cancellationToken = default)
    {
        return context.SalaryLines.AsNoTracking()
            .Where(l => l.SalaryHeader.ShTransferDate >= from && l.SalaryHeader.ShTransferDate < toExclusive)
            .Select(l => new DeclarationFileRow(l.SaId, l.TeacherContract.TeacherHuman.PersonalId,
                l.TeacherContract.TeacherHuman.LegalName, l.TeacherContract.TeacherHuman.FirstName,
                l.TeacherContract.TeacherHuman.LastName, l.TeacherContract.TeacherHuman.LegalAddress,
                l.TeacherContract.RsCountry.Code, l.TeacherContract.RsQuoteTypeId, l.SaAmountGross,
                l.SalaryHeader.ShTransferDate, l.SaTaxFreeAmount)).ToListAsync(cancellationToken);
    }

    public void AddHeader(SalaryHeader header)
    {
        context.SalaryHeaders.Add(header);
    }

    public void RemoveHeader(SalaryHeader header)
    {
        context.SalaryHeaders.Remove(header);
    }

    public void AddPart(SalaryPart part)
    {
        context.SalaryParts.Add(part);
    }

    public void RemovePart(SalaryPart part)
    {
        context.SalaryParts.Remove(part);
    }

    public void RemoveLine(SalaryLine line)
    {
        context.SalaryLines.Remove(line);
    }

    public void RemoveHeaderOrder(SalaryHeaderOrder headerOrder)
    {
        context.SalaryHeaderOrders.Remove(headerOrder);
    }

    public void AddPayment(Payment payment)
    {
        context.Payments.Add(payment);
    }

    public void RemovePayment(Payment payment)
    {
        context.Payments.Remove(payment);
    }
}
