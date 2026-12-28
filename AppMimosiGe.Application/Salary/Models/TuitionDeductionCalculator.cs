using System;
using System.Collections.Generic;
using System.Linq;

namespace AppMimosiGe.Application.Salary.Models;

/// <summary>
///     ხელფასიდან დასაკავებელი სწავლის საფასური (AppMimosiGe#14), EF-ის გარეშე. გამოქვითვა მოსწავლის დავალიანებაა,
///     დანამატი გამოქვითვის დაფინანსების პროცენტი. თუ თანამშრომელს ხელზე 1 ლარზე ნაკლები რჩება, მისი ყველა მოსწავლის
///     გამოქვითვა პროპორციულად მცირდება იმ უდიდეს ჯამამდე, რომელზეც 1 ლარი მაინც რჩება; დანამატი შემცირებულისაა
/// </summary>
public static class TuitionDeductionCalculator
{
    public const decimal MinimalNetAmount = 1m;
    private const decimal Tetri = 0.01m;

    //დანამატების ჯამის ერთ საფეხურზე დამრგვალების უდიდესი ნახტომი (SalaryCalculator.RoundAdditions)
    private const decimal MaximalRoundingJump = 2m;

    //debts: მოსწავლის ID → დავალიანება; parts: უწყისის ყველა სხვა მდგენელი, ჩატარებული გაკვეთილების ხელფასითაც
    public static List<TuitionDeduction> Calculate(IEnumerable<TuitionOrderData> orders,
        IReadOnlyDictionary<int, decimal> debts, IReadOnlyDictionary<int, SalaryContractData> contracts,
        IReadOnlyCollection<SalaryPartData> parts, IReadOnlyDictionary<int, int?> countPlaces)
    {
        List<TuitionDeduction> result = [];
        foreach (IGrouping<int, TuitionOrderData> employeeOrders in orders
                     .Where(x => debts.GetValueOrDefault(x.StudentHumanId) > 0m).GroupBy(x => x.TeacherContractId)
                     .OrderBy(g => g.Key))
        {
            List<SalaryPartData> employeeParts = [.. parts.Where(x => x.TeacherContractId == employeeOrders.Key)];
            result.AddRange(CalculateEmployee([.. employeeOrders.OrderBy(x => x.OrderId)], debts,
                contracts[employeeOrders.Key],
                SalaryCalculator.SumByCountPlace(employeeParts, countPlaces, SalaryCalculator.AdditionCountPlaceId),
                SalaryCalculator.SumByCountPlace(employeeParts, countPlaces,
                    SalaryCalculator.DeductionCountPlaceId)));
        }

        return result;
    }

    private static List<TuitionDeduction> CalculateEmployee(List<TuitionOrderData> orders,
        IReadOnlyDictionary<int, decimal> debts, SalaryContractData contract, decimal additions, decimal deductions)
    {
        //საფასურის გარეშეც 1 ლარზე ნაკლები რჩება: დასაკავებელი არაფერია
        if (Net(contract, additions, deductions, []) < MinimalNetAmount)
        {
            return [];
        }

        List<decimal> amounts = [.. orders.Select(x => debts[x.StudentHumanId])];
        decimal fullTotal = amounts.Sum();
        decimal total = fullTotal;
        while (total > 0m)
        {
            List<TuitionDeduction> tuition =
            [
                .. Distribute(amounts, fullTotal, total).Select((amount, index) =>
                        new TuitionDeduction(orders[index], amount, Bonus(amount, orders[index].FundingPercent)))
                    .Where(x => x.Amount > 0m)
            ];
            decimal shortage = MinimalNetAmount - Net(contract, additions, deductions, tuition);
            if (shortage <= 0m)
            {
                return tuition;
            }

            //ჯამის შემცირება ხელზე ასაღებს მაქსიმუმ იმავე თანხით ზრდის, დამრგვალებების სიზუსტით. ნაბიჯს ეს სიზუსტე
            //აკლდება, ამიტომ ვარგისი ჯამი არ გამოტოვდება
            decimal step = Math.Floor(shortage * 100m) / 100m - MaximalRoundingJump - Tetri * (orders.Count + 1);
            total -= Math.Max(step, Tetri);
        }

        return [];
    }

    private static decimal Net(SalaryContractData contract, decimal additions, decimal deductions,
        List<TuitionDeduction> tuition)
    {
        return SalaryCalculator.NetAmount(contract,
            SalaryCalculator.RoundAdditions(contract, additions + tuition.Sum(x => x.Bonus)),
            deductions + tuition.Sum(x => x.Amount));
    }

    private static decimal Bonus(decimal amount, decimal fundingPercent)
    {
        return Math.Round(amount * fundingPercent / 100m, 2, MidpointRounding.AwayFromZero);
    }

    //total-ის პროპორციული განაწილება თეთრებში; ჯამი ზუსტად total-ია: დარჩენილი თეთრები უდიდესი ნაშთის მქონეებს ემატება
    private static List<decimal> Distribute(List<decimal> amounts, decimal fullTotal, decimal total)
    {
        List<decimal> exact = [.. amounts.Select(x => x * total / fullTotal)];
        List<decimal> result = [.. exact.Select(x => Math.Floor(x * 100m) / 100m)];
        int restTetri = (int)Math.Round((total - result.Sum()) * 100m);
        foreach (int index in Enumerable.Range(0, exact.Count).OrderByDescending(i => exact[i] - result[i])
                     .ThenBy(i => i).Take(restTetri))
        {
            result[index] += Tetri;
        }

        return result;
    }
}
