using AppMimosiGe.Application.SalaryOrders.Validation;
using BackendCarcassShared.Contracts.Errors;
using FluentValidation;

namespace AppMimosiGe.Application.SalaryOrders.CreateSalaryOrder;

// ReSharper disable once UnusedType.Global
public sealed class CreateSalaryOrderCommandValidator : AbstractValidator<CreateSalaryOrderCommand>
{
    public CreateSalaryOrderCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().WithErrorCode(CrudApiErrors.UploadedInformationCouldNotBeDecrypted.Code)
            .WithMessage(CrudApiErrors.UploadedInformationCouldNotBeDecrypted.Description);

        When(x => x.Request is not null, () => RuleFor(x => x.Request!).SetValidator(new SalaryOrderRequestValidator()));
    }
}
