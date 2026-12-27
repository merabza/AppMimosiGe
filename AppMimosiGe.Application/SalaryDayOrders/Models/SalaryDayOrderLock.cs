using System.Collections.Generic;
using System.Linq;

namespace AppMimosiGe.Application.SalaryDayOrders.Models;

/// <summary>
///     ბრძანება იცვლება და იშლება მანამ, სანამ მისი მოქმედების პერიოდის არც ერთი უწყისი გაცემული არ არის
///     (AppMimosiGe#15, ხელფასის სხვა ბრძანებების D230-ის მსგავსად)
/// </summary>
public static class SalaryDayOrderLock
{
    //უადრესი გაცემული უწყისი, რომლის თვეზეც ბრძანება მოქმედებს; null: ბრძანება არ არის ჩაკეტილი
    public static PaidSalaryHeader? FindPaidHeader(int orderId, IReadOnlyCollection<SalaryDayOrderData> orders,
        IEnumerable<PaidSalaryHeader> paidHeaders)
    {
        return paidHeaders.Where(x => SalaryDates.InForce(orders, x.SalaryMonth)?.Id == orderId)
            .MinBy(x => x.TransferDate);
    }
}
