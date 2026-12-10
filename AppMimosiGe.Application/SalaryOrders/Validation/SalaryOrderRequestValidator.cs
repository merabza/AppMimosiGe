using AppMimosiGeShared.Contracts.Errors;
using AppMimosiGeShared.Contracts.V1.Requests;
using FluentValidation;
using MimosiGeCore.Domain.Models;

namespace AppMimosiGe.Application.SalaryOrders.Validation;

/// <summary>
///     ხელფასის ბრძანების ფორმა: სახე 1 ან 2, თარიღი შევსებულია; დანიშვნას თანამშრომელი, ხელფასის სახე და დადებითი
///     დარიცხული სჭირდება, მოხსნას დანიშვნის ბრძანება. ბაზით შესამოწმებელ წესებს SalaryOrderWriter ამოწმებს
/// </summary>
public sealed class SalaryOrderRequestValidator : AbstractValidator<SalaryOrderRequest>
{
    public SalaryOrderRequestValidator()
    {
        RuleFor(x => x.OrderType)
            .Must(type => type is (int)ESalaryOrderType.Assignment or (int)ESalaryOrderType.Removal)
            .WithErrorCode(SalaryOrderErrors.OrderTypeIsInvalid.Code)
            .WithMessage(SalaryOrderErrors.OrderTypeIsInvalid.Description);

        RuleFor(x => x.OrderDate).NotNull().WithErrorCode(SalaryOrderErrors.OrderDateIsRequired.Code)
            .WithMessage(SalaryOrderErrors.OrderDateIsRequired.Description);

        When(x => x.OrderType == (int)ESalaryOrderType.Assignment, () =>
        {
            RuleFor(x => x.TeacherContractId).NotNull().WithErrorCode(SalaryOrderErrors.EmployeeIsRequired.Code)
                .WithMessage(SalaryOrderErrors.EmployeeIsRequired.Description);

            RuleFor(x => x.SalaryPartTypeId).NotNull().WithErrorCode(SalaryOrderErrors.SalaryTypeIsRequired.Code)
                .WithMessage(SalaryOrderErrors.SalaryTypeIsRequired.Description);

            RuleFor(x => x.GrossAmount).Must(grossAmount => grossAmount is > 0m)
                .WithErrorCode(SalaryOrderErrors.GrossAmountMustBePositive.Code)
                .WithMessage(SalaryOrderErrors.GrossAmountMustBePositive.Description);
        });

        When(x => x.OrderType == (int)ESalaryOrderType.Removal,
            () => RuleFor(x => x.AssignmentOrderId).NotNull()
                .WithErrorCode(SalaryOrderErrors.AssignmentIsRequired.Code)
                .WithMessage(SalaryOrderErrors.AssignmentIsRequired.Description));
    }
}
