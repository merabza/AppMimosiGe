using AppMimosiGe.Application.WeekDaysOrders.Validation;
using BackendCarcassShared.Contracts.Errors;
using FluentValidation;

namespace AppMimosiGe.Application.WeekDaysOrders.UpdateWeekDaysOrder;

// ReSharper disable once UnusedType.Global
public sealed class UpdateWeekDaysOrderCommandValidator : AbstractValidator<UpdateWeekDaysOrderCommand>
{
    public UpdateWeekDaysOrderCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().WithErrorCode(CrudApiErrors.UploadedInformationCouldNotBeDecrypted.Code)
            .WithMessage(CrudApiErrors.UploadedInformationCouldNotBeDecrypted.Description);

        When(x => x.Request is not null,
            () => RuleFor(x => x.Request!).SetValidator(new WeekDaysOrderRequestValidator()));
    }
}
