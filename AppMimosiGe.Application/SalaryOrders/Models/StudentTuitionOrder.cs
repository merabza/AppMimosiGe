using System;

namespace AppMimosiGe.Application.SalaryOrders.Models;

/// <summary>
///     მოსწავლის სწავლის საფასურის ბრძანება გადაფარვის შესამოწმებლად (AppMimosiGe#14): LastDate ბოლო მოქმედი დღეა
///     (დასრულების თარიღი ან კონტრაქტის სასწავლო წლის ბოლო დღე)
/// </summary>
public sealed record StudentTuitionOrder(
    int OrderId,
    string Number,
    string EmployeeName,
    DateTime StartDate,
    DateTime LastDate);
