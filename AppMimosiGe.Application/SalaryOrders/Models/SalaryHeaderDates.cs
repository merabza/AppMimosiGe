using System;

namespace AppMimosiGe.Application.SalaryOrders.Models;

/// <summary>
///     უწყისის დარიცხვისა და გადარიცხვის (გაცემის) თარიღები
/// </summary>
public sealed record SalaryHeaderDates(DateTime ChargeDate, DateTime TransferDate);
