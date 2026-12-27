using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.SalaryDayOrders.Models;
using AppMimosiGeShared.Contracts.V1.Responses;

namespace AppMimosiGe.Application.SalaryDayOrders;

/// <summary>
///     ბრძანებების წაკითხვა ჩაკეტვის ნიშნით. ბრძანება ცოტაა, ამიტომ ერთიც მთელი სიიდან აიღება: ჩაკეტვისთვის ყველა
///     მაინც საჭიროა
/// </summary>
public static class SalaryDayOrderReader
{
    public static async Task<List<SalaryDayOrderResponse>> Read(ISalaryDayOrdersRepository repository, DateTime today,
        CancellationToken cancellationToken)
    {
        List<SalaryDayOrderData> orders = await repository.GetOrders(cancellationToken);
        List<PaidSalaryHeader> paidHeaders = await repository.GetPaidHeaders(today, cancellationToken);
        return
        [
            .. orders.Select(x => new SalaryDayOrderResponse(x.Id, x.Number.ToString(), x.IssueDate, x.OrderDate,
                x.SalaryDay, (int)x.MonthKind, x.OfficialNonWorkingWeekDayIds, x.OwnNonWorkingWeekDayIds,
                SalaryDayOrderLock.FindPaidHeader(x.Id, orders, paidHeaders) is not null))
        ];
    }
}
