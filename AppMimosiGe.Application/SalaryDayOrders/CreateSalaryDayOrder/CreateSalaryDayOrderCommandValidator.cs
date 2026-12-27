using AppMimosiGe.Application.SalaryDayOrders.Validation;
using BackendCarcassShared.Contracts.Errors;
using FluentValidation;

namespace AppMimosiGe.Application.SalaryDayOrders.CreateSalaryDayOrder;

// ReSharper disable once UnusedType.Global
public sealed class CreateSalaryDayOrderCommandValidator : AbstractValidator<CreateSalaryDayOrderCommand>
{
    public CreateSalaryDayOrderCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().WithErrorCode(CrudApiErrors.UploadedInformationCouldNotBeDecrypted.Code)
            .WithMessage(CrudApiErrors.UploadedInformationCouldNotBeDecrypted.Description);

        When(x => x.Request is not null,
            () => RuleFor(x => x.Request!).SetValidator(new SalaryDayOrderRequestValidator()));
    }
}
