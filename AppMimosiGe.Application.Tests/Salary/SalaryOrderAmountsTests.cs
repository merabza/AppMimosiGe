using AppMimosiGe.Application.Salary.Models;
using Xunit;

namespace AppMimosiGe.Application.Tests.Salary;

//D225: ბრძანების თანხები უწყისის ფორმულებითაა (N = 0.8 × დარიცხული), დარიცხული კი უწყისის ბადეზე
public sealed class SalaryOrderAmountsTests
{
    //დარიცხული, საპენსიოში ჩართულობა, ზემოთ დამრგვალებული დარიცხული
    public static TheoryData<decimal, bool, decimal> RoundUpCases =>
        new()
        {
            { 1000m, true, 1000m },
            { 1250m, true, 1250m },
            //N = 987.2 → 988 (2-ის ჯერადი ზემოთ)
            { 1234m, true, 1235m },
            //N = 1000.008 → 1002
            { 1250.01m, true, 1252.5m },
            //N = 987.648 → 987.68 (0.04-ის ჯერადი ზემოთ)
            { 1234.56m, false, 1234.6m },
            { 1234.6m, false, 1234.6m },
            { 0.05m, false, 0.05m }
        };

    [Fact]
    public void NetBase_IsEightyPercentOfTheGross()
    {
        Assert.Equal(1000m, SalaryOrderAmounts.NetBase(1250m));
    }

    [Theory]
    [MemberData(nameof(RoundUpCases))]
    public void RoundUpGross_RoundsUpToTheStatementGrid(decimal grossAmount, bool pensionScheme, decimal expected)
    {
        Assert.Equal(expected, SalaryOrderAmounts.RoundUpGross(grossAmount, pensionScheme));
    }

    [Theory]
    [MemberData(nameof(RoundUpCases))]
    public void IsRounded_IsTrueOnlyOnTheGrid(decimal grossAmount, bool pensionScheme, decimal expected)
    {
        Assert.Equal(expected == grossAmount, SalaryOrderAmounts.IsRounded(grossAmount, pensionScheme));
    }

    [Fact]
    public void FromGross_PensionScheme_DeductsPensionThenIncomeTax()
    {
        // 2% საპენსიო, 20% საშემოსავლო საპენსიოს გამოკლების შემდეგ
        Assert.Equal(new SalaryOrderAmountsResult(1000m, 20m, 196m, 784m), SalaryOrderAmounts.FromGross(1000m, true));
    }

    [Fact]
    public void FromGross_WithoutPensionScheme_DeductsOnlyIncomeTax()
    {
        Assert.Equal(new SalaryOrderAmountsResult(1000m, 0m, 200m, 800m), SalaryOrderAmounts.FromGross(1000m, false));
    }

    //უწყისის სტრიქონის ფორმულები N = 988-ზე (SalaryCalculator): 0.025 N, 0.245 N, 0.98 N
    [Fact]
    public void FromGross_RoundedPensionGross_MatchesTheStatementLine()
    {
        Assert.Equal(new SalaryOrderAmountsResult(1235m, 24.7m, 242.06m, 968.24m),
            SalaryOrderAmounts.FromGross(1235m, true));
    }
}
