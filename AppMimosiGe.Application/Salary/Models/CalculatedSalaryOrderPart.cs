namespace AppMimosiGe.Application.Salary.Models;

/// <summary>
///     ბრძანებით დანიშნული ხელფასის მდგენელი უწყისის თვისთვის (თანხა N, არასრულ თვეზე სამუშაო დღეების პროპორციით)
/// </summary>
public sealed record CalculatedSalaryOrderPart(
    int SalaryOrderId,
    int TeacherContractId,
    int SalaryPartTypeId,
    decimal Amount);
