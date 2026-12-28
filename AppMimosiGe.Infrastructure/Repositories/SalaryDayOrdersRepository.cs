using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.GroupOrders.Models;
using AppMimosiGe.Application.Salary.Models;
using AppMimosiGe.Application.SalaryDayOrders;
using AppMimosiGe.Application.SalaryDayOrders.Models;
using AppMimosiGeShared.Contracts.V1.Responses;
using Microsoft.EntityFrameworkCore;
using MimosiGeCore.Application.Abstractions;
using MimosiGeCore.Domain.Models;

namespace AppMimosiGe.Infrastructure.Repositories;

public sealed class SalaryDayOrdersRepository(IMimosiGeDbContext context) : ISalaryDayOrdersRepository
{
    public async Task<List<SalaryDayOrderData>> GetOrders(CancellationToken cancellationToken = default)
    {
        List<SalaryDayOrder> orders = await context.SalaryDayOrders.AsNoTracking()
            .Include(o => o.SalaryDayOrderWeekDays).ToListAsync(cancellationToken);
        return
        [
            .. orders.Select(o => new SalaryDayOrderData(o.Id, new OrderNumber(o.NumberYear, o.Number), o.IssueDate,
                o.OrderDate, o.SalaryDay, o.MonthKind, OfficialWeekDayIds(o), OwnWeekDayIds(o)))
                .OrderByDescending(o => o.Number)
        ];
    }

    public Task<List<PaidSalaryHeader>> GetPaidHeaders(DateTime today, CancellationToken cancellationToken = default)
    {
        return context.SalaryHeaders.AsNoTracking().Where(h => h.ShTransferDate < today)
            .Select(h => new PaidSalaryHeader(h.ShSalaryMonth, h.ShChargeDate, h.ShTransferDate))
            .ToListAsync(cancellationToken);
    }

    public async Task<SalaryDayOrderPrintResponse?> GetPrint(int orderId,
        CancellationToken cancellationToken = default)
    {
        SalaryDayOrder? order = await context.SalaryDayOrders.AsNoTracking().Include(o => o.SalaryDayOrderWeekDays)
            .SingleOrDefaultAsync(o => o.Id == orderId, cancellationToken);
        return order is null
            ? null
            : new SalaryDayOrderPrintResponse(order.Id, new OrderNumber(order.NumberYear, order.Number).ToString(),
                order.IssueDate, order.OrderDate, order.OrganizationName, order.SignerTitle, order.SignerName,
                order.SalaryDay, (int)order.MonthKind, OfficialWeekDayIds(order), OwnWeekDayIds(order));
    }

    public Task<List<HolidayData>> GetOfficialHolidays(CancellationToken cancellationToken = default)
    {
        return context.Holidays.AsNoTracking().Where(h => h.IsOfficial)
            .Select(h => new HolidayData(h.HolidayDate, h.IsYearly, h.ValidTo)).ToListAsync(cancellationToken);
    }

    public Task<SalaryDayOrder?> GetOrderForChange(int orderId, CancellationToken cancellationToken = default)
    {
        return context.SalaryDayOrders.Include(o => o.SalaryDayOrderWeekDays)
            .SingleOrDefaultAsync(o => o.Id == orderId, cancellationToken);
    }

    public Task<List<StudentContract>> GetTuitionStudentContractsForChange(DateTime today,
        CancellationToken cancellationToken = default)
    {
        return context.StudentContracts.Where(c => context.SalaryOrders.Any(o =>
                o.OrderType == ESalaryOrderType.TuitionDeduction && o.StudentContractId == c.ScId &&
                (o.EndDate == null || o.EndDate >= today) && c.AcademicYear.FinishDate > today))
            .ToListAsync(cancellationToken);
    }

    public void AddOrder(SalaryDayOrder order)
    {
        context.SalaryDayOrders.Add(order);
    }

    public void RemoveOrder(SalaryDayOrder order)
    {
        context.SalaryDayOrders.Remove(order);
    }

    private static List<int> OfficialWeekDayIds(SalaryDayOrder order)
    {
        return [.. order.SalaryDayOrderWeekDays.Where(d => d.IsOfficial).Select(d => d.WeekDayId).Order()];
    }

    private static List<int> OwnWeekDayIds(SalaryDayOrder order)
    {
        return [.. order.SalaryDayOrderWeekDays.Where(d => d.IsOwn).Select(d => d.WeekDayId).Order()];
    }
}
