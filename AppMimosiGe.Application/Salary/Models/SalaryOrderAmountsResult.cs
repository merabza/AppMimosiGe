namespace AppMimosiGe.Application.Salary.Models;

/// <summary>
///     ხელფასის ბრძანების თანხები: დარიცხული, საპენსიო 2%, საშემოსავლო და ხელზე ასაღები
/// </summary>
public sealed record SalaryOrderAmountsResult(
    decimal GrossAmount,
    decimal Pension2,
    decimal IncomeTax,
    decimal NetAmount);
