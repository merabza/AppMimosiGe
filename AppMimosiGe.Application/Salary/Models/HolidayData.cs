using System;

namespace AppMimosiGe.Application.Salary.Models;

/// <summary>
///     არასამუშაო დღე (Holidays): ყოველწლიური დღე HolidayDate-ის დღესა და თვეზე მეორდება ამ თარიღიდან ValidTo-მდე
///     (ჩათვლით) ან მუდმივად, მოძრავი მხოლოდ HolidayDate-ია (D224)
/// </summary>
public sealed record HolidayData(DateTime HolidayDate, bool IsYearly, DateTime? ValidTo);
