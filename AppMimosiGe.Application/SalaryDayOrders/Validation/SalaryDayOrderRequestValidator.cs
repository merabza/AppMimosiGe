using System.Collections.Generic;
using System.Linq;
using AppMimosiGeShared.Contracts.Errors;
using AppMimosiGeShared.Contracts.V1.Requests;
using FluentValidation;
using MimosiGeCore.Domain.Models;

namespace AppMimosiGe.Application.SalaryDayOrders.Validation;

/// <summary>
///     ხელფასის დარიცხვის რიცხვის ბრძანების ფორმა (AppMimosiGe#15). მიმდინარე თვით დარიცხვა ჯერ არ კეთდება, ამიტომ
///     ასეთი ბრძანება არც იქმნება და არც შეცვლით მიიღება
/// </summary>
public sealed class SalaryDayOrderRequestValidator : AbstractValidator<SalaryDayOrderRequest>
{
    private const int WeekDaysCount = 7;

    public SalaryDayOrderRequestValidator()
    {
        RuleFor(x => x.OrderDate).NotNull().WithErrorCode(SalaryDayOrderErrors.EffectiveDateIsRequired.Code)
            .WithMessage(SalaryDayOrderErrors.EffectiveDateIsRequired.Description);

        RuleFor(x => x.SalaryDay).InclusiveBetween(1, 31).WithErrorCode(SalaryDayOrderErrors.SalaryDayIsInvalid.Code)
            .WithMessage(SalaryDayOrderErrors.SalaryDayIsInvalid.Description);

        RuleFor(x => x.MonthKind).Cascade(CascadeMode.Stop)
            .Must(kind => kind is (int)ESalaryMonthKind.Previous or (int)ESalaryMonthKind.Current)
            .WithErrorCode(SalaryDayOrderErrors.MonthKindIsInvalid.Code)
            .WithMessage(SalaryDayOrderErrors.MonthKindIsInvalid.Description)
            .NotEqual((int)ESalaryMonthKind.Current)
            .WithErrorCode(SalaryDayOrderErrors.CurrentMonthIsNotSupported.Code)
            .WithMessage(SalaryDayOrderErrors.CurrentMonthIsNotSupported.Description);

        RuleFor(x => x.OfficialNonWorkingWeekDayIds).Cascade(CascadeMode.Stop).Must(AreWeekDays)
            .WithErrorCode(SalaryDayOrderErrors.NonWorkingWeekDaysAreInvalid.Code)
            .WithMessage(SalaryDayOrderErrors.NonWorkingWeekDaysAreInvalid.Description)
            .Must(ids => ids is null || ids.Count < WeekDaysCount)
            .WithErrorCode(SalaryDayOrderErrors.OfficialWorkingWeekDayIsRequired.Code)
            .WithMessage(SalaryDayOrderErrors.OfficialWorkingWeekDayIsRequired.Description);

        RuleFor(x => x.OwnNonWorkingWeekDayIds).Must(AreWeekDays)
            .WithErrorCode(SalaryDayOrderErrors.NonWorkingWeekDaysAreInvalid.Code)
            .WithMessage(SalaryDayOrderErrors.NonWorkingWeekDaysAreInvalid.Description);
    }

    private static bool AreWeekDays(IReadOnlyList<int>? ids)
    {
        return ids is null || ids.All(id => id is >= 1 and <= WeekDaysCount) && ids.Distinct().Count() == ids.Count;
    }
}
