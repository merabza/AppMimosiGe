using System;
using System.Collections.Generic;

namespace AppMimosiGe.Application.Salary.Models;

/// <summary>
///     ხელფასის დანიშვნის ბრძანება გამოთვლისთვის: StartDate პირველი ანაზღაურებადი დღეა, RemovalDate მისი მოხსნის თარიღი
///     (პირველი დღე ხელფასის გარეშე), ContractEndDate კონტრაქტის დასრულება (ბოლო ანაზღაურებადი დღე),
///     WorkingWeekDayIds თანამშრომლის სამუშაო კვირის დღეები (1 = ორშაბათი … 7 = კვირა)
/// </summary>
public sealed record SalaryAssignmentData(
    int OrderId,
    int TeacherContractId,
    int SalaryPartTypeId,
    DateTime StartDate,
    decimal GrossAmount,
    int? RemovalOrderId,
    DateTime? RemovalDate,
    DateTime? ContractEndDate,
    IReadOnlyCollection<int> WorkingWeekDayIds);
