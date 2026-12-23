using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.GroupOrders.Models;
using AppMimosiGe.Application.WeekDaysOrders;
using AppMimosiGe.Application.WeekDaysOrders.Models;
using Microsoft.EntityFrameworkCore;
using MimosiGeCore.Application.Abstractions;
using MimosiGeCore.Domain.Models;

namespace AppMimosiGe.Infrastructure.Repositories;

public sealed class WeekDaysOrdersRepository(IMimosiGeDbContext context) : IWeekDaysOrdersRepository
{
    public Task<List<WeekDaysOrder>> GetOrders(CancellationToken cancellationToken = default)
    {
        return context.WeekDaysOrders.AsNoTracking().Include(o => o.Days).ToListAsync(cancellationToken);
    }

    public Task<WeekDaysOrder?> GetOrderForChange(int orderId, CancellationToken cancellationToken = default)
    {
        return context.WeekDaysOrders.Include(o => o.Days)
            .SingleOrDefaultAsync(o => o.Id == orderId, cancellationToken);
    }

    public async Task<List<PaidSalary>> GetPaidSalaries(DateTime today, CancellationToken cancellationToken = default)
    {
        var rows = await context.SalaryHeaderOrders.AsNoTracking().Where(l => l.SalaryHeader.ShTransferDate < today)
            .Select(l => new
            {
                l.SalaryHeader.ShChargeDate, l.SalaryHeader.ShTransferDate, l.SalaryOrder.TeacherContract.NextMonth
            }).Distinct().ToListAsync(cancellationToken);
        return [.. rows.Select(r => new PaidSalary(r.ShChargeDate, r.ShTransferDate, r.NextMonth))];
    }

    public async Task<OrderNumber> NextNumber(int numberYear, CancellationToken cancellationToken = default)
    {
        //Find ჯერ კონტექსტში უკვე არსებულ მთვლელს ეძებს: ერთ კონტექსტში მეორე ნომერი პირველს მოსდევს
        WeekDaysOrderNumber? counter =
            await context.WeekDaysOrderNumbers.FindAsync([numberYear], cancellationToken);
        OrderNumber number = OrderNumber.Next(numberYear, counter?.LastNumber);
        if (counter is null)
        {
            context.WeekDaysOrderNumbers.Add(
                new WeekDaysOrderNumber { NumberYear = numberYear, LastNumber = number.Number });
        }
        else
        {
            counter.LastNumber = number.Number;
        }

        return number;
    }

    public void AddOrder(WeekDaysOrder order)
    {
        context.WeekDaysOrders.Add(order);
    }

    public void RemoveOrder(WeekDaysOrder order)
    {
        context.WeekDaysOrders.Remove(order);
    }
}
