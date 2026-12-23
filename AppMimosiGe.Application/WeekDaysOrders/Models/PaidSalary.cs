using System;

namespace AppMimosiGe.Application.WeekDaysOrders.Models;

/// <summary>
///     გაცემული უწყისი, რომელშიც ხელფასის ბრძანება გამოიყენეს. NextMonth: ბრძანების კონტრაქტის ნიშანი, რომელიც
///     ხელფასის თვეს განსაზღვრავს
/// </summary>
public sealed record PaidSalary(DateTime ChargeDate, DateTime TransferDate, bool NextMonth);
