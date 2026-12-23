using AppMimosiGe.Application.WeekDaysOrders.Validation;
using BackendCarcassShared.Contracts.Errors;
using FluentValidation;

namespace AppMimosiGe.Application.WeekDaysOrders.CreateWeekDaysOrder;

// ReSharper disable once UnusedType.Global
public sealed class CreateWeekDaysOrderCommandValidator : AbstractValidator<CreateWeekDaysOrderCommand>
{
    public CreateWeekDaysOrderCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().WithErrorCode(CrudApiErrors.UploadedInformationCouldNotBeDecrypted.Code)
            .WithMessage(CrudApiErrors.UploadedInformationCouldNotBeDecrypted.Description);

        When(x => x.Request is not null,
            () => RuleFor(x => x.Request!).SetValidator(new WeekDaysOrderRequestValidator()));
    }
}
