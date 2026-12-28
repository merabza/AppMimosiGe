using System;

namespace AppMimosiGe.Application.Salary.Models;

/// <summary>
///     დაუბეგრავი მინიმუმის ბრძანება (AppMimosiGe#17). TeacherHumanId ადამიანია, მისი ყველა კონტრაქტით; YearAmount
///     წლიური დაუბეგრავი თანხა, გაუქმების ბრძანებაში 0
/// </summary>
public sealed record TaxFreeOrderData(int OrderId, int TeacherHumanId, DateTime OrderDate, decimal YearAmount);
