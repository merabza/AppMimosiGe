namespace AppMimosiGe.Application.Salary.Models;

/// <summary>
///     უწყისის დარიცხვის თარიღზე მოქმედი სწავლის საფასურის ბრძანება (AppMimosiGe#14). OrderNumber „26.5“,
///     StudentName "გვარი სახელი / ნომერი"
/// </summary>
public sealed record TuitionOrderData(
    int OrderId,
    string OrderNumber,
    int TeacherContractId,
    int StudentContractId,
    int StudentHumanId,
    string StudentName,
    decimal FundingPercent);
