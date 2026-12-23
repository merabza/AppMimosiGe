using System.Collections.Generic;
using System.Linq;
using AppMimosiGeShared.Contracts.Errors;
using AppMimosiGeShared.Contracts.V1.Requests;
using FluentValidation;

namespace AppMimosiGe.Application.WeekDaysOrders.Validation;

/// <summary>
///     კვირის დღეების ბრძანების ფორმა: თარიღი შევსებულია, კვირის შვიდივე დღე ზუსტად ერთხელაა და ცენტრისთვის ერთი დღე
///     მაინც სამუშაოა. ბაზით შესამოწმებელ წესებს WeekDaysOrderChecks ამოწმებს
/// </summary>
public sealed class WeekDaysOrderRequestValidator : AbstractValidator<WeekDaysOrderRequest>
{
    private static readonly int[] WeekDayIds = [1, 2, 3, 4, 5, 6, 7];

    public WeekDaysOrderRequestValidator()
    {
        RuleFor(x => x.EffectiveDate).NotNull().WithErrorCode(WeekDaysOrderErrors.EffectiveDateIsRequired.Code)
            .WithMessage(WeekDaysOrderErrors.EffectiveDateIsRequired.Description);

        RuleFor(x => x.Days).Must(HasEveryWeekDayOnce).WithErrorCode(WeekDaysOrderErrors.WeekDaysAreInvalid.Code)
            .WithMessage(WeekDaysOrderErrors.WeekDaysAreInvalid.Description);

        When(x => HasEveryWeekDayOnce(x.Days),
            () => RuleFor(x => x.Days).Must(days => days!.Any(day => !day.IsOwn))
                .WithErrorCode(WeekDaysOrderErrors.NoWorkingWeekDay.Code)
                .WithMessage(WeekDaysOrderErrors.NoWorkingWeekDay.Description));
    }

    private static bool HasEveryWeekDayOnce(IReadOnlyList<WeekDaysOrderDayRequest>? days)
    {
        return days is not null && days.All(day => day is not null) &&
               days.Select(day => day.WeekDayId).Order().SequenceEqual(WeekDayIds);
    }
}
