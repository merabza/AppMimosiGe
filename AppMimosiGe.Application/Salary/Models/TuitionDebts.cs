using System;
using System.Collections.Generic;
using System.Linq;
using AppMimosiGe.Application.Balances.Models;

namespace AppMimosiGe.Application.Salary.Models;

/// <summary>
///     მოსწავლეების დავალიანება ხელფასის დარიცხვიდან ერთ თვეში (AppMimosiGe#14), EF-ის გარეშე. ითვლება მოსწავლის მთელი
///     ანგარიში (ყველა კონტრაქტი, D147) დარიცხვის თარიღს + 1 თვის ჩათვლით: 5 იანვრის დარიცხვაზე 5 თებერვლის ბოლომდე
/// </summary>
public static class TuitionDebts
{
    //პირველი დღე, რომელიც დავალიანებაში აღარ შედის
    public static DateTime HorizonEnd(DateTime chargeDate)
    {
        return chargeDate.Date.AddMonths(1).AddDays(1);
    }

    //მოსწავლის ID → დავალიანება, თეთრამდე ზემოთ დამრგვალებული; ვალის გარეშე 0
    public static Dictionary<int, decimal> Calculate(IEnumerable<ChargeData> charges,
        IEnumerable<PaymentData> payments, IReadOnlyDictionary<int, int> studentByContract, DateTime chargeDate)
    {
        DateTime horizonEnd = HorizonEnd(chargeDate);
        Dictionary<int, decimal> balances = BalanceOperations.Build(charges, payments)
            .Where(x => x.OperationDate < horizonEnd)
            .GroupBy(x => StudentAccounts.AccountOf(studentByContract, x.StudentContractId))
            .ToDictionary(g => g.Key, g => BalanceOperations.RoundMoney(g.Sum(x => x.Amount)));
        return balances.ToDictionary(x => x.Key, x => x.Value < 0m ? Math.Ceiling(-x.Value * 100m) / 100m : 0m);
    }
}
