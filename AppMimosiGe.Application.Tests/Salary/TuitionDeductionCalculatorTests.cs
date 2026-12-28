using System;
using System.Collections.Generic;
using System.Linq;
using AppMimosiGe.Application.Salary.Models;
using Xunit;

namespace AppMimosiGe.Application.Tests.Salary;

public sealed class TuitionDeductionCalculatorTests
{
    private const int Addition = 3;
    private const int Deduction = 4;

    private static readonly Dictionary<int, int?> CountPlaces = new() { [Addition] = 1, [Deduction] = 2 };

    //კონტრაქტები: 1 საპენსიოში ჩართული, 2 ჩაურთველი, 3 ინდ. მეწარმე
    private static readonly Dictionary<int, SalaryContractData> Contracts = new()
    {
        [1] = new SalaryContractData(1, true, false, false, 1),
        [2] = new SalaryContractData(2, false, false, false, 2),
        [3] = new SalaryContractData(3, false, true, false, 3)
    };

    private static readonly Dictionary<int, decimal> NoTaxFree = [];

    //ბრძანების, მოსწავლისა და კონტრაქტის Id ერთი და იგივეა
    private static TuitionOrderData Order(int id, decimal percent, int employee = 1) =>
        new(id, $"26.{id}", employee, id, id, $"Student {id}", percent);

    private static List<TuitionDeduction> Calculate(IEnumerable<TuitionOrderData> orders,
        Dictionary<int, decimal> debts, params SalaryPartData[] parts) =>
        TuitionDeductionCalculator.Calculate(orders, debts, Contracts, parts, CountPlaces, NoTaxFree);

    private static (int, decimal, decimal)[] Amounts(List<TuitionDeduction> deductions) =>
        [.. deductions.Select(x => (x.Order.OrderId, x.Amount, x.Bonus))];

    private static decimal Net(int employee, decimal additions, decimal deductions, List<TuitionDeduction> tuition,
        decimal taxFree = 0m)
    {
        SalaryContractData contract = Contracts[employee];
        decimal n = SalaryCalculator.RoundAdditions(contract, additions + tuition.Sum(x => x.Bonus));
        return SalaryCalculator.NetAmount(contract, n, deductions + tuition.Sum(x => x.Amount),
            SalaryCalculator.TaxFreeAmount(contract, n, taxFree));
    }

    [Fact]
    public void EnoughSalary_DeductsTheWholeDebtAndAddsThePercent()
    {
        List<TuitionDeduction> result = Calculate([Order(10, 50m)], new Dictionary<int, decimal> { [10] = 200.01m },
            new SalaryPartData(1, Addition, 1000m));

        Assert.Equal([(10, 200.01m, 100.01m)], Amounts(result));
    }

    [Fact]
    public void SeveralStudents_AreAllDeducted()
    {
        List<TuitionDeduction> result = Calculate([Order(11, 0m), Order(10, 100m)],
            new Dictionary<int, decimal> { [10] = 200m, [11] = 50m }, new SalaryPartData(1, Addition, 1000m));

        Assert.Equal([(10, 200m, 200m), (11, 50m, 0m)], Amounts(result));
    }

    //სხვა დანამატი 100, ვალი 400, 50%: N = RoundUp2(196.52) = 198, 198 × 0.98 − 193.04 = 1.00
    [Fact]
    public void NotEnoughSalary_ReducesTheDeductionAndItsBonusUntilOneLariRemains()
    {
        List<TuitionDeduction> result = Calculate([Order(10, 50m)], new Dictionary<int, decimal> { [10] = 400m },
            new SalaryPartData(1, Addition, 100m));

        Assert.Equal([(10, 193.04m, 96.52m)], Amounts(result));
        Assert.Equal(1m, Net(1, 100m, 0m, result));
    }

    [Fact]
    public void NotEnoughSalary_ReducesTheStudentsProportionally()
    {
        List<TuitionDeduction> result = Calculate([Order(10, 0m, 2), Order(11, 0m, 2)],
            new Dictionary<int, decimal> { [10] = 300m, [11] = 100m }, new SalaryPartData(2, Addition, 101m));

        Assert.Equal([(10, 75m, 0m), (11, 25m, 0m)], Amounts(result));
    }

    //100 ლარი ნაწილდება: მეტი თეთრი უდიდესი ნაშთის მქონეს ხვდება, თანაბარი ნაშთისას უფრო ადრინდელ ბრძანებას
    [Theory]
    [InlineData(new[] { 500, 100 }, new[] { 8333, 1667 })]
    [InlineData(new[] { 100, 100, 100 }, new[] { 3334, 3333, 3333 })]
    public void RestTetri_GoToTheLargestRemainders(int[] debts, int[] expectedTetri)
    {
        // Act
        List<TuitionDeduction> result = Calculate(debts.Select((_, i) => Order(10 + i, 0m, 2)),
            debts.Select((debt, i) => (Id: 10 + i, Debt: (decimal)debt)).ToDictionary(x => x.Id, x => x.Debt),
            new SalaryPartData(2, Addition, 101m));

        // Assert
        Assert.Equal(expectedTetri.Select(x => x / 100m), result.Select(x => x.Amount));
    }

    [Fact]
    public void ShareUnderOneTetri_IsNotWritten()
    {
        List<TuitionDeduction> result = Calculate([Order(10, 0m, 2), Order(11, 0m, 2)],
            new Dictionary<int, decimal> { [10] = 10000m, [11] = 0.01m }, new SalaryPartData(2, Addition, 101m));

        Assert.Equal([(10, 100m, 0m)], Amounts(result));
    }

    [Fact]
    public void SeveralEmployees_AreCalculatedSeparatelyInTheirOrder()
    {
        List<TuitionDeduction> result = Calculate([Order(10, 0m, 2), Order(11, 0m)],
            new Dictionary<int, decimal> { [10] = 300m, [11] = 50m }, new SalaryPartData(1, Addition, 1000m),
            new SalaryPartData(2, Addition, 101m));

        Assert.Equal([(11, 50m, 0m), (10, 100m, 0m)], Amounts(result));
    }

    [Fact]
    public void ManualDeductions_AreTakenFirst()
    {
        List<TuitionDeduction> result = Calculate([Order(10, 0m, 2)], new Dictionary<int, decimal> { [10] = 300m },
            new SalaryPartData(2, Addition, 101m), new SalaryPartData(2, Deduction, 40m),
            new SalaryPartData(1, Addition, 5000m));

        Assert.Equal([(10, 60m, 0m)], Amounts(result));
    }

    [Fact]
    public void NoSalaryOrNoDebt_DeductsNothing()
    {
        Assert.Empty(Calculate([Order(10, 50m)], new Dictionary<int, decimal> { [10] = 300m }));
        Assert.Empty(Calculate([Order(10, 50m), Order(11, 50m)], new Dictionary<int, decimal> { [10] = 0m },
            new SalaryPartData(1, Addition, 100m)));
    }

    //ყველა თეთრიანი ჯამის გადარჩევით: უფრო დიდი ჯამი, რომელზეც 1 ლარი რჩება, არ არსებობს
    [Theory]
    [InlineData(1, "100", "0", "50", "50", "150", "250")]
    [InlineData(1, "100", "0", "50", "50", "250", "350", "5000")]
    [InlineData(1, "37.77", "3.33", "33.33", "66.67", "101.01", "157.13", "60.55")]
    [InlineData(1, "12.5", "0", "99", "0", "80", "190.09", "33.33")]
    [InlineData(2, "55.55", "1.11", "12.5", "87.5", "170.07", "330", "100")]
    [InlineData(1, "37.77", "3.33", "33.33", "66.67", "101.01", "57.13")]
    [InlineData(1, "12.5", "0", "99", "1", "80", "90.09")]
    [InlineData(1, "64.4", "20", "90", "95", "720.35", "599.95")]
    [InlineData(2, "55.55", "1.11", "12.5", "87.5", "70.07", "130")]
    [InlineData(2, "20", "0", "100", "0", "33.33", "66.66")]
    [InlineData(3, "48.21", "0", "75", "25", "111.11", "77.77")]
    public void ReducedTotal_IsTheLargestPossible(int employee, string additions, string deductions,
        string firstPercent, string secondPercent, string firstDebt, string secondDebt, string taxFree = "0")
    {
        // Arrange
        decimal add = Number(additions);
        decimal deduct = Number(deductions);
        TuitionOrderData[] orders =
        [
            Order(10, Number(firstPercent), employee), Order(11, Number(secondPercent), employee)
        ];
        var debts = new Dictionary<int, decimal> { [10] = Number(firstDebt), [11] = Number(secondDebt) };

        // Act
        decimal free = Number(taxFree);
        List<TuitionDeduction> result = TuitionDeductionCalculator.Calculate(orders, debts, Contracts,
            [new SalaryPartData(employee, Addition, add), new SalaryPartData(employee, Deduction, deduct)], CountPlaces,
            new Dictionary<int, decimal> { [employee] = free });

        // Assert
        decimal total = result.Sum(x => x.Amount);
        decimal full = debts.Values.Sum();
        Assert.True(total < full);
        Assert.True(Net(employee, add, deduct, result, free) >= 1m);
        for (decimal larger = total + 0.01m; larger <= full; larger += 0.01m)
        {
            Assert.True(Net(employee, add, deduct, Split(orders, debts, larger), free) < 1m, $"{larger}");
        }
    }

    //AppMimosiGe#17: ერთი ადამიანის ორი კონტრაქტი. N = 100, დასაბეგრი 122.5: პირველი ნაშთს მთლიანად ხარჯავს (ხელზე
    //122.5), მეორეს აღარაფერი რჩება (ხელზე 98)
    [Fact]
    public void ContractsOfOnePerson_ShareTheTaxFreeRemainder()
    {
        // Arrange
        var contracts = new Dictionary<int, SalaryContractData>
        {
            [2] = new SalaryContractData(2, true, false, false, 9), [1] = new SalaryContractData(1, true, false, false, 9)
        };

        // Act
        List<TuitionDeduction> result = TuitionDeductionCalculator.Calculate([Order(10, 0m), Order(11, 0m, 2)],
            new Dictionary<int, decimal> { [10] = 500m, [11] = 500m }, contracts,
            [new SalaryPartData(1, Addition, 100m), new SalaryPartData(2, Addition, 100m)], CountPlaces,
            new Dictionary<int, decimal> { [9] = 122.5m });

        // Assert
        Assert.Equal([(10, 121.5m, 0m), (11, 97m, 0m)], Amounts(result));
    }

    //პირველი კონტრაქტის ბონუსი (100) მის დასაბეგრსაც ზრდის: N = 1100, დასაბეგრი 1347.5, ნაშთი მთლიანად იხარჯება
    [Fact]
    public void BonusOfTheFirstContract_SpendsTheSharedTaxFreeRemainder()
    {
        // Arrange
        var contracts = new Dictionary<int, SalaryContractData>
        {
            [1] = new SalaryContractData(1, true, false, false, 9), [2] = new SalaryContractData(2, true, false, false, 9)
        };

        // Act
        List<TuitionDeduction> result = TuitionDeductionCalculator.Calculate([Order(10, 100m), Order(11, 0m, 2)],
            new Dictionary<int, decimal> { [10] = 100m, [11] = 500m }, contracts,
            [new SalaryPartData(1, Addition, 1000m), new SalaryPartData(2, Addition, 100m)], CountPlaces,
            new Dictionary<int, decimal> { [9] = 1347.5m });

        // Assert
        Assert.Equal([(10, 100m, 100m), (11, 97m, 0m)], Amounts(result));
    }

    private static decimal Number(string text) =>
        decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture);

    //ორი მოსწავლის პროპორცია თეთრებში, კალკულატორისგან დამოუკიდებლად
    private static List<TuitionDeduction> Split(TuitionOrderData[] orders, Dictionary<int, decimal> debts,
        decimal total)
    {
        decimal first = Math.Round(debts[10] * total / (debts[10] + debts[11]), 2, MidpointRounding.AwayFromZero);
        return
        [
            new TuitionDeduction(orders[0], first, Bonus(first, orders[0])),
            new TuitionDeduction(orders[1], total - first, Bonus(total - first, orders[1]))
        ];
    }

    private static decimal Bonus(decimal amount, TuitionOrderData order) =>
        Math.Round(amount * order.FundingPercent / 100m, 2, MidpointRounding.AwayFromZero);
}
