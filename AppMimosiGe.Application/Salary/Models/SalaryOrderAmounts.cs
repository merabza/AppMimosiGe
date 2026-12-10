namespace AppMimosiGe.Application.Salary.Models;

/// <summary>
///     ხელფასის ბრძანების თანხები უწყისის ფორმულებით (SalaryCalculator, D225). უწყისის „მთლიანი ნამუშევარი“ N =
///     0.8 × დარიცხული; საპენსიოში ჩართულისთვის საპენსიო 2% = 0.025 N, საშემოსავლო 0.245 N, ხელზე 0.98 N, სხვებისთვის
///     საშემოსავლო N/4, ხელზე N. დარიცხული უწყისის ბადეზეა (N 2-ის ან 0.04-ის ჯერადი), ამიტომ ყველა თანხა თეთრამდე
///     ზუსტია და უწყისი, სხვა მდგენელების გარეშე, ბრძანების თანხას ზუსტად იხდის
/// </summary>
public static class SalaryOrderAmounts
{
    private const decimal NetShare = 0.8m;
    private const decimal GrossPerNet = 1.25m;
    private const decimal PensionShare = 0.025m;
    private const decimal PensionIncomeTaxShare = 0.245m;
    private const decimal PensionNetShare = 0.98m;
    private const decimal IncomeTaxDivisor = 4m;

    //უწყისის „მთლიანი ნამუშევარი“ (მდგენელის თანხა) დარიცხულიდან
    public static decimal NetBase(decimal grossAmount)
    {
        return grossAmount * NetShare;
    }

    //უახლოესი დარიცხული ზემოთ, რომლის N ბადეზეა: საპენსიოში ჩართულისთვის 2-ის, სხვებისთვის 0.04-ის ჯერადი (უწყისი
    //ჯამს იგივენაირად ამრგვალებს)
    public static decimal RoundUpGross(decimal grossAmount, bool pensionScheme)
    {
        decimal net = NetBase(grossAmount);
        decimal roundedNet = pensionScheme
            ? SalaryCalculator.RoundUpToTwo(net)
            : SalaryCalculator.RoundUpToFourHundredths(net);
        return roundedNet * GrossPerNet;
    }

    public static bool IsRounded(decimal grossAmount, bool pensionScheme)
    {
        return RoundUpGross(grossAmount, pensionScheme) == grossAmount;
    }

    public static SalaryOrderAmountsResult FromGross(decimal grossAmount, bool pensionScheme)
    {
        decimal net = NetBase(grossAmount);
        return pensionScheme
            ? new SalaryOrderAmountsResult(grossAmount, SalaryCalculator.Money(net * PensionShare),
                SalaryCalculator.Money(net * PensionIncomeTaxShare), SalaryCalculator.Money(net * PensionNetShare))
            : new SalaryOrderAmountsResult(grossAmount, 0m, SalaryCalculator.Money(net / IncomeTaxDivisor),
                SalaryCalculator.Money(net));
    }
}
