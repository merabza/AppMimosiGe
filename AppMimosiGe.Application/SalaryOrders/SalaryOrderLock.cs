using System;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.SalaryOrders.Models;
using AppMimosiGeShared.Contracts.Errors;
using SystemTools.SharedKernel;

namespace AppMimosiGe.Application.SalaryOrders;

/// <summary>
///     D230: ბრძანება იცვლება და იშლება მანამ, სანამ მისით დათვლილი არც ერთი უწყისის გადარიცხვის (გაცემის) თარიღი
///     წარსულში არაა. რომელი ბრძანებებით დაითვალა უწყისი, უწყისის გამოთვლა წერს (SalaryHeaderOrders)
/// </summary>
public static class SalaryOrderLock
{
    public static async Task<Error?> Check(ISalaryOrdersRepository repository, int orderId, DateTime today,
        CancellationToken cancellationToken)
    {
        SalaryHeaderDates? paidHeader = await repository.GetPaidHeaderOfOrder(orderId, today, cancellationToken);
        return paidHeader is null
            ? null
            : SalaryOrderErrors.OrderIsLocked(paidHeader.ChargeDate, paidHeader.TransferDate);
    }
}
