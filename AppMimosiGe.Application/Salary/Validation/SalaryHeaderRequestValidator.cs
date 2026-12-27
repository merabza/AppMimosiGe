using AppMimosiGeShared.Contracts.Errors;
using AppMimosiGeShared.Contracts.V1.Requests;
using FluentValidation;

namespace AppMimosiGe.Application.Salary.Validation;

/// <summary>
///     უწყისის ხელფასის თვე და ორივე თარიღი სავალდებულოა (Access-ის REQ, AppMimosiGe#15)
/// </summary>
public sealed class SalaryHeaderRequestValidator : AbstractValidator<SalaryHeaderRequest>
{
    public SalaryHeaderRequestValidator()
    {
        RuleFor(x => x.ShSalaryMonth).NotEmpty().WithErrorCode(SalaryErrors.SalaryMonthIsRequired.Code)
            .WithMessage(SalaryErrors.SalaryMonthIsRequired.Description);

        RuleFor(x => x.ShChargeDate).NotEmpty().WithErrorCode(SalaryErrors.ChargeDateIsRequired.Code)
            .WithMessage(SalaryErrors.ChargeDateIsRequired.Description);

        RuleFor(x => x.ShTransferDate).NotEmpty().WithErrorCode(SalaryErrors.TransferDateIsRequired.Code)
            .WithMessage(SalaryErrors.TransferDateIsRequired.Description);
    }
}
