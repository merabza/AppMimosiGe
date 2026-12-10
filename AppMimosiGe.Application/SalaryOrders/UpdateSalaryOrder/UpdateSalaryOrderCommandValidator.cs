using AppMimosiGe.Application.SalaryOrders.Validation;
using BackendCarcassShared.Contracts.Errors;
using FluentValidation;

namespace AppMimosiGe.Application.SalaryOrders.UpdateSalaryOrder;

// ReSharper disable once UnusedType.Global
public sealed class UpdateSalaryOrderCommandValidator : AbstractValidator<UpdateSalaryOrderCommand>
{
    public UpdateSalaryOrderCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().WithErrorCode(CrudApiErrors.UploadedInformationCouldNotBeDecrypted.Code)
            .WithMessage(CrudApiErrors.UploadedInformationCouldNotBeDecrypted.Description);

        When(x => x.Request is not null, () => RuleFor(x => x.Request!).SetValidator(new SalaryOrderRequestValidator()));
    }
}
