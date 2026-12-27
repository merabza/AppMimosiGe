using System;
using System.Collections.Generic;
using AppMimosiGe.Application.GroupOrders.Models;
using MimosiGeCore.Domain.Models;

namespace AppMimosiGe.Application.SalaryDayOrders.Models;

/// <summary>
///     ხელფასის დარიცხვის რიცხვის ბრძანება წესებისთვის და სიისთვის; კვირის დღეები WeekDays-ის Id-ებია, კვირის რიგით
/// </summary>
public sealed record SalaryDayOrderData(
    int Id,
    OrderNumber Number,
    DateTime IssueDate,
    DateTime OrderDate,
    int SalaryDay,
    ESalaryMonthKind MonthKind,
    IReadOnlyList<int> OfficialNonWorkingWeekDayIds,
    IReadOnlyList<int> OwnNonWorkingWeekDayIds);
