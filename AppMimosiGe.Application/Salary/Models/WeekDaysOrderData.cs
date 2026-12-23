using System;
using System.Collections.Generic;

namespace AppMimosiGe.Application.Salary.Models;

/// <summary>
///     კვირის დღეების ბრძანება სამუშაო დღეების დასათვლელად: ამოქმედების თარიღი და ცენტრის დასვენების კვირის დღეები
///     (WeekDays-ის Id: 1 = ორშაბათი … 7 = კვირა)
/// </summary>
public sealed record WeekDaysOrderData(DateTime EffectiveDate, IReadOnlyCollection<int> OwnRestWeekDayIds);
