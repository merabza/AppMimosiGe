namespace AppMimosiGe.Application.Salary.Models;

/// <summary>
///     ბრძანებით ხელფასიდან დაკავებული საფასური და ცენტრის დაფინანსების დანამატი (0, თუ არ ეკუთვნის)
/// </summary>
public sealed record TuitionDeduction(TuitionOrderData Order, decimal Amount, decimal Bonus);
