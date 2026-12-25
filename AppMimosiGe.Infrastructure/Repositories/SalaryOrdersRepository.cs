using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.GroupOrders.Models;
using AppMimosiGe.Application.Salary.Models;
using AppMimosiGe.Application.SalaryOrders;
using AppMimosiGe.Application.SalaryOrders.Models;
using AppMimosiGeShared.Contracts.V1.Responses;
using Microsoft.EntityFrameworkCore;
using MimosiGeCore.Application.Abstractions;
using MimosiGeCore.Domain.Models;

namespace AppMimosiGe.Infrastructure.Repositories;

public sealed class SalaryOrdersRepository(IMimosiGeDbContext context) : ISalaryOrdersRepository
{
    //მოხსნის სტრიქონი მოსახსნელი დანიშვნის ხელფასის სახესა და თანხებს აჩვენებს
    public async Task<List<SalaryOrderRowResponse>> GetOrders(DateTime today,
        CancellationToken cancellationToken = default)
    {
        var rows = await context.SalaryOrders.AsNoTracking().Select(o => new
        {
            o.Id,
            o.OrderType,
            o.NumberYear,
            o.Number,
            o.IssueDate,
            o.OrderDate,
            o.TeacherContractId,
            EmployeeName =
                o.TeacherContract.TeacherHuman.LastName + " " + o.TeacherContract.TeacherHuman.FirstName + " / " +
                o.TeacherContract.ContractNumber,
            OwnTypeName = o.SalaryPartType == null ? null : o.SalaryPartType.SptName,
            AssignmentTypeName = o.AssignmentOrder == null || o.AssignmentOrder.SalaryPartType == null
                ? null
                : o.AssignmentOrder.SalaryPartType.SptName,
            GrossAmount = o.AssignmentOrder == null ? o.GrossAmount : o.AssignmentOrder.GrossAmount,
            NetAmount = o.AssignmentOrder == null ? o.NetAmount : o.AssignmentOrder.NetAmount,
            o.AssignmentOrderId,
            AssignmentNumberYear = o.AssignmentOrder == null ? (int?)null : o.AssignmentOrder.NumberYear,
            AssignmentNumber = o.AssignmentOrder == null ? (int?)null : o.AssignmentOrder.Number,
            RemovalOrderId = o.RemovalOrder == null ? (int?)null : o.RemovalOrder.Id,
            RemovalNumberYear = o.RemovalOrder == null ? (int?)null : o.RemovalOrder.NumberYear,
            RemovalNumber = o.RemovalOrder == null ? (int?)null : o.RemovalOrder.Number,
            RemovalDate = o.RemovalOrder == null ? (DateTime?)null : o.RemovalOrder.OrderDate,
            IsLocked = o.SalaryHeaderOrders.Any(l => l.SalaryHeader.ShTransferDate < today)
        }).ToListAsync(cancellationToken);

        return
        [
            .. rows.OrderByDescending(r => new OrderNumber(r.NumberYear, r.Number)).Select(r =>
                new SalaryOrderRowResponse(r.Id, (int)r.OrderType, Number(r.NumberYear, r.Number), r.IssueDate,
                    r.OrderDate, r.TeacherContractId, r.EmployeeName, r.AssignmentTypeName ?? r.OwnTypeName,
                    r.GrossAmount,
                    r.NetAmount, r.AssignmentOrderId, Number(r.AssignmentNumberYear, r.AssignmentNumber),
                    r.RemovalOrderId, Number(r.RemovalNumberYear, r.RemovalNumber), r.RemovalDate, r.IsLocked))
        ];
    }

    public async Task<SalaryOrderResponse?> GetOrder(int orderId, DateTime today,
        CancellationToken cancellationToken = default)
    {
        var row = await context.SalaryOrders.AsNoTracking().Where(o => o.Id == orderId).Select(o => new
        {
            o.Id,
            o.OrderType,
            o.NumberYear,
            o.Number,
            o.IssueDate,
            o.OrderDate,
            o.TeacherContractId,
            o.AssignmentOrderId,
            o.SalaryPartTypeId,
            o.GrossAmount,
            o.Pension2,
            o.IncomeTax,
            o.NetAmount,
            WorkingWeekDayIds = o.SalaryOrderWeekDays.OrderBy(d => d.WeekDayId).Select(d => d.WeekDayId).ToList(),
            RemovalOrderId = o.RemovalOrder == null ? (int?)null : o.RemovalOrder.Id,
            IsLocked = o.SalaryHeaderOrders.Any(l => l.SalaryHeader.ShTransferDate < today)
        }).SingleOrDefaultAsync(cancellationToken);

        return row is null
            ? null
            : new SalaryOrderResponse(row.Id, (int)row.OrderType, Number(row.NumberYear, row.Number), row.IssueDate,
                row.OrderDate, row.TeacherContractId, row.AssignmentOrderId, row.SalaryPartTypeId, row.GrossAmount,
                row.Pension2, row.IncomeTax, row.NetAmount, row.WorkingWeekDayIds, row.RemovalOrderId,
                row.IsLocked);
    }

    //მოხსნისას ხელფასის სახე და თანხები მოსახსნელი დანიშვნისაა
    public async Task<SalaryOrderPrintResponse?> GetPrint(int orderId, CancellationToken cancellationToken = default)
    {
        var row = await context.SalaryOrders.AsNoTracking().Where(o => o.Id == orderId).Select(o => new
        {
            o.Id,
            o.OrderType,
            o.NumberYear,
            o.Number,
            o.IssueDate,
            o.OrderDate,
            o.OrganizationName,
            o.SignerTitle,
            o.SignerName,
            EmployeeName = o.TeacherContract.TeacherHuman.FirstName + " " + o.TeacherContract.TeacherHuman.LastName,
            o.TeacherContract.ContractNumber,
            AssignmentNumberYear = o.AssignmentOrder == null ? (int?)null : o.AssignmentOrder.NumberYear,
            AssignmentNumber = o.AssignmentOrder == null ? (int?)null : o.AssignmentOrder.Number,
            AssignmentIssueDate = o.AssignmentOrder == null ? (DateTime?)null : o.AssignmentOrder.IssueDate,
            AssignmentOrderDate = o.AssignmentOrder == null ? (DateTime?)null : o.AssignmentOrder.OrderDate,
            OwnTypeName = o.SalaryPartType == null ? null : o.SalaryPartType.SptName,
            AssignmentTypeName = o.AssignmentOrder == null || o.AssignmentOrder.SalaryPartType == null
                ? null
                : o.AssignmentOrder.SalaryPartType.SptName,
            GrossAmount = o.AssignmentOrder == null ? o.GrossAmount : o.AssignmentOrder.GrossAmount,
            Pension2 = o.AssignmentOrder == null ? o.Pension2 : o.AssignmentOrder.Pension2,
            IncomeTax = o.AssignmentOrder == null ? o.IncomeTax : o.AssignmentOrder.IncomeTax,
            NetAmount = o.AssignmentOrder == null ? o.NetAmount : o.AssignmentOrder.NetAmount,
            WorkingWeekDayIds = o.SalaryOrderWeekDays.OrderBy(d => d.WeekDayId).Select(d => d.WeekDayId).ToList()
        }).SingleOrDefaultAsync(cancellationToken);

        return row is null
            ? null
            : new SalaryOrderPrintResponse(row.Id, (int)row.OrderType, Number(row.NumberYear, row.Number),
                row.IssueDate, row.OrderDate, row.OrganizationName, row.SignerTitle, row.SignerName, row.EmployeeName,
                row.ContractNumber, row.AssignmentTypeName ?? row.OwnTypeName ?? string.Empty, row.GrossAmount ?? 0m,
                row.Pension2 ?? 0m, row.IncomeTax ?? 0m, row.NetAmount ?? 0m,
                row.WorkingWeekDayIds, Number(row.AssignmentNumberYear, row.AssignmentNumber), row.AssignmentIssueDate,
                row.AssignmentOrderDate);
    }

    //ყველა კონტრაქტი, როგორც უწყისის ფორმაზე; სახელი უნიკალური ნომრით მთავრდება
    public Task<List<SalaryOrderEmployeeResponse>> GetEmployees(CancellationToken cancellationToken = default)
    {
        return context.TeacherContracts.AsNoTracking().Select(x => new
        {
            x.Id,
            Name = x.TeacherHuman.LastName + " " + x.TeacherHuman.FirstName + " / " + x.ContractNumber,
            x.PensionScheme,
            x.IndEnt,
            x.ContractDate,
            x.ContractEndDate
        }).OrderBy(x => x.Name).Select(x => new SalaryOrderEmployeeResponse(x.Id, x.Name, x.PensionScheme, x.IndEnt,
            x.ContractDate, x.ContractEndDate)).ToListAsync(cancellationToken);
    }

    public Task<SalaryOrderEmployeeResponse?> GetEmployee(int teacherContractId,
        CancellationToken cancellationToken = default)
    {
        return context.TeacherContracts.AsNoTracking().Where(x => x.Id == teacherContractId).Select(x =>
            new SalaryOrderEmployeeResponse(x.Id,
                x.TeacherHuman.LastName + " " + x.TeacherHuman.FirstName + " / " + x.ContractNumber, x.PensionScheme,
                x.IndEnt, x.ContractDate, x.ContractEndDate)).SingleOrDefaultAsync(cancellationToken);
    }

    //დანამატის ტიპები (გამოთვლის ადგილი 1), ჩატარებული გაკვეთილების ხელფასის (ტიპი 1) გარდა
    public Task<List<LookupItemResponse>> GetSalaryTypes(CancellationToken cancellationToken = default)
    {
        return SalaryTypes().OrderBy(x => x.SptId).Select(x => new LookupItemResponse(x.SptId, x.SptName))
            .ToListAsync(cancellationToken);
    }

    public Task<bool> IsSalaryType(int salaryPartTypeId, CancellationToken cancellationToken = default)
    {
        return SalaryTypes().AnyAsync(x => x.SptId == salaryPartTypeId, cancellationToken);
    }

    public async Task<List<SalaryOrderAssignmentLookupResponse>> GetAssignments(
        CancellationToken cancellationToken = default)
    {
        var rows = await context.SalaryOrders.AsNoTracking()
            .Where(o => o.OrderType == ESalaryOrderType.Assignment).Select(o => new
            {
                o.Id,
                o.NumberYear,
                o.Number,
                o.OrderDate,
                o.TeacherContractId,
                EmployeeName =
                    o.TeacherContract.TeacherHuman.LastName + " " + o.TeacherContract.TeacherHuman.FirstName +
                    " / " + o.TeacherContract.ContractNumber,
                SalaryPartTypeName = o.SalaryPartType == null ? null : o.SalaryPartType.SptName,
                o.GrossAmount,
                RemovalOrderId = o.RemovalOrder == null ? (int?)null : o.RemovalOrder.Id
            }).ToListAsync(cancellationToken);

        return
        [
            .. rows.OrderByDescending(r => new OrderNumber(r.NumberYear, r.Number)).Select(r =>
                new SalaryOrderAssignmentLookupResponse(r.Id, Number(r.NumberYear, r.Number), r.OrderDate,
                    r.TeacherContractId, r.EmployeeName, r.SalaryPartTypeName, r.GrossAmount ?? 0m,
                    r.RemovalOrderId))
        ];
    }

    public Task<SalaryOrder?> GetOrderForChange(int orderId, CancellationToken cancellationToken = default)
    {
        return context.SalaryOrders.Include(o => o.RemovalOrder).Include(o => o.SalaryParts)
            .Include(o => o.SalaryOrderWeekDays).AsSplitQuery()
            .SingleOrDefaultAsync(o => o.Id == orderId, cancellationToken);
    }

    public Task<SalaryHeaderDates?> GetPaidHeaderOfOrder(int orderId, DateTime today,
        CancellationToken cancellationToken = default)
    {
        return context.SalaryHeaderOrders.AsNoTracking()
            .Where(l => l.SalaryOrderId == orderId && l.SalaryHeader.ShTransferDate < today)
            .OrderBy(l => l.SalaryHeader.ShTransferDate).ThenBy(l => l.ShId)
            .Select(l => new SalaryHeaderDates(l.SalaryHeader.ShChargeDate, l.SalaryHeader.ShTransferDate))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<OrderNumber> NextNumber(int numberYear, CancellationToken cancellationToken = default)
    {
        //Find ჯერ კონტექსტში უკვე არსებულ მთვლელს ეძებს: ერთ კონტექსტში მეორე ნომერი პირველს მოსდევს
        SalaryOrderNumber? counter = await context.SalaryOrderNumbers.FindAsync([numberYear], cancellationToken);
        OrderNumber number = OrderNumber.Next(numberYear, counter?.LastNumber);
        if (counter is null)
        {
            context.SalaryOrderNumbers.Add(new SalaryOrderNumber { NumberYear = numberYear, LastNumber = number.Number });
        }
        else
        {
            counter.LastNumber = number.Number;
        }

        return number;
    }

    public void AddOrder(SalaryOrder order)
    {
        context.SalaryOrders.Add(order);
    }

    public void RemoveOrder(SalaryOrder order)
    {
        context.SalaryOrders.Remove(order);
    }

    public void RemovePart(SalaryPart part)
    {
        context.SalaryParts.Remove(part);
    }

    private IQueryable<SalaryPartType> SalaryTypes()
    {
        return context.SalaryPartTypes.AsNoTracking().Where(x =>
            x.SptCountPlaceId == SalaryCalculator.AdditionCountPlaceId &&
            x.SptId != SalaryCalculator.LessonSalaryPartTypeId);
    }

    private static string? Number(int? numberYear, int? number)
    {
        return numberYear is { } year && number is { } n ? new OrderNumber(year, n).ToString() : null;
    }

    private static string Number(int numberYear, int number)
    {
        return new OrderNumber(numberYear, number).ToString();
    }
}
