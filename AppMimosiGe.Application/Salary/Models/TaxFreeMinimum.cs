using System;
using System.Collections.Generic;
using System.Linq;

namespace AppMimosiGe.Application.Salary.Models;

/// <summary>
///     დაუბეგრავი მინიმუმის ნაშთი უწყისის გამოთვლამდე (AppMimosiGe#17), EF-ის გარეშე. მოქმედებს ადამიანის ბოლო
///     ბრძანება; ნაშთი მისი წლიური თანხაა, გამოკლებული იმავე წლის წინა უწყისებში უკვე დაუბეგრავი თანხა. უკვე
///     დაბეგრილი ხელფასი ნაშთს არ ამცირებს
/// </summary>
public static class TaxFreeMinimum
{
    //orders: გადარიცხვის თარიღისთვის უკვე ამოქმედებული ბრძანებები. ადამიანის ID → მოქმედი ბრძანება
    public static Dictionary<int, TaxFreeOrderData> OrdersInForce(IEnumerable<TaxFreeOrderData> orders)
    {
        return orders.GroupBy(x => x.TeacherHumanId).ToDictionary(g => g.Key, g => g.MaxBy(x => x.OrderDate)!);
    }

    //ადამიანის ID → ნაშთი; შემცირებული წლიური თანხა შეიძლება უკვე გამოყენებულზე ნაკლები იყოს, მაშინ ნაშთი 0-ია
    public static Dictionary<int, decimal> Remaining(IReadOnlyDictionary<int, TaxFreeOrderData> ordersInForce,
        IReadOnlyDictionary<int, decimal> usedAmounts)
    {
        return ordersInForce.ToDictionary(x => x.Key,
            x => Math.Max(0m, x.Value.YearAmount - usedAmounts.GetValueOrDefault(x.Key)));
    }
}
