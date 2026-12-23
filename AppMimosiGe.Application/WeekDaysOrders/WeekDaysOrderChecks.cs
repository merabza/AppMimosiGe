using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.WeekDaysOrders.Models;
using AppMimosiGeShared.Contracts.Errors;
using MimosiGeCore.Domain.Models;
using SystemTools.SharedKernel;

namespace AppMimosiGe.Application.WeekDaysOrders;

/// <summary>
///     ბრძანების შენახვისა და წაშლის წინა შემოწმება ბაზით: ერთ დღეს ერთი ბრძანება ამოქმედდება და ცვლილება უკვე გაცემულ
///     ხელფასს არ ეხება
/// </summary>
public static class WeekDaysOrderChecks
{
    //periodStarts: პერიოდების დასაწყისები, რომლებსაც ცვლილება ეხება: შეცვლისას ძველი და ახალი თარიღი
    public static async Task<Error?> Check(IWeekDaysOrdersRepository repository, WeekDaysOrder order, DateTime today,
        IReadOnlyCollection<DateTime> periodStarts, CancellationToken cancellationToken)
    {
        List<WeekDaysOrder> orders = await repository.GetOrders(cancellationToken);
        List<DateTime> otherDates = [.. orders.Where(x => x.Id != order.Id).Select(x => x.EffectiveDate.Date)];
        if (periodStarts.Any(x => otherDates.Contains(x.Date)))
        {
            return WeekDaysOrderErrors.EffectiveDateIsUsed;
        }

        List<PaidSalary> paidSalaries = await repository.GetPaidSalaries(today, cancellationToken);
        PaidSalary? paid = periodStarts.Select(x => WeekDaysOrderLock.Find(x, order.IssueDate, otherDates, paidSalaries))
            .FirstOrDefault(x => x is not null);
        return paid is null ? null : WeekDaysOrderErrors.SalaryIsPaid(paid.ChargeDate, paid.TransferDate);
    }
}
