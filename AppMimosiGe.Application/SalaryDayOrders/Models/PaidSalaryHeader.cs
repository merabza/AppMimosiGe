using System;

namespace AppMimosiGe.Application.SalaryDayOrders.Models;

/// <summary>
///     გაცემული უწყისი: ხელფასის თვე, დარიცხვისა და გადარიცხვის თარიღები
/// </summary>
public sealed record PaidSalaryHeader(DateTime SalaryMonth, DateTime ChargeDate, DateTime TransferDate);
