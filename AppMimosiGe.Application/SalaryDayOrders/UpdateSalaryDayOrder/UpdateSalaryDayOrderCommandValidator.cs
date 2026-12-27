using AppMimosiGe.Application.SalaryDayOrders.Validation;
using BackendCarcassShared.Contracts.Errors;
using FluentValidation;

namespace AppMimosiGe.Application.SalaryDayOrders.UpdateSalaryDayOrder;

// ReSharper disable once UnusedType.Global
public sealed class UpdateSalaryDayOrderCommandValidator : AbstractValidator<UpdateSalaryDayOrderCommand>
{
    public UpdateSalaryDayOrderCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().WithErrorCode(CrudApiErrors.UploadedInformationCouldNotBeDecrypted.Code)
            .WithMessage(CrudApiErrors.UploadedInformationCouldNotBeDecrypted.Description);

        When(x => x.Request is not null,
            () => RuleFor(x => x.Request!).SetValidator(new SalaryDayOrderRequestValidator()));
    }
}
