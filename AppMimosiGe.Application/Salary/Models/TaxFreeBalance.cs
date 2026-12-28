using System.Collections.Generic;

namespace AppMimosiGe.Application.Salary.Models;

/// <summary>
///     დაუბეგრავი მინიმუმის ნაშთი ერთი უწყისის გამოთვლისას (AppMimosiGe#17). ადამიანის რამდენიმე კონტრაქტი საერთო ნაშთს
///     ხარჯავს, კონტრაქტების ID-ის რიგით
/// </summary>
public sealed class TaxFreeBalance(IReadOnlyDictionary<int, decimal> remaining)
{
    private readonly Dictionary<int, decimal> _remaining = new(remaining);

    public decimal Available(SalaryContractData contract)
    {
        return _remaining.GetValueOrDefault(contract.TeacherHumanId);
    }

    //n: კონტრაქტის დანამატების დამრგვალებული ჯამი; აბრუნებს თანხას, რომელიც არ იბეგრება
    public decimal Use(SalaryContractData contract, decimal n)
    {
        decimal available = Available(contract);
        decimal amount = SalaryCalculator.TaxFreeAmount(contract, n, available);
        _remaining[contract.TeacherHumanId] = available - amount;
        return amount;
    }
}
