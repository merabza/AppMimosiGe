using System;
using System.Linq;
using AppMimosiGeShared.Contracts.Errors;
using AppMimosiGeShared.Contracts.V1.Requests;
using FluentValidation;
using MimosiGeCore.Domain.Models;

namespace AppMimosiGe.Application.SalaryOrders.Validation;

/// <summary>
///     ხელფასის ბრძანების ფორმა: სახე 1-დან 5-მდე, თარიღი შევსებულია; დანიშვნას თანამშრომელი, ხელფასის სახე, დადებითი
///     დარიცხული და ერთი სამუშაო კვირის დღე მაინც სჭირდება, მოხსნას დანიშვნის ბრძანება, სწავლის საფასურის დაკავებას (AppMimosiGe#14)
///     თანამშრომელი, მოსწავლის კონტრაქტი და პროცენტი 0-დან 100-მდე, დაუბეგრავ მინიმუმს (AppMimosiGe#17) თანამშრომელი და დადებითი
///     თანხა, მის გაუქმებას თანამშრომელი. ბაზით შესამოწმებელ წესებს SalaryOrderWriter ამოწმებს
/// </summary>
public sealed class SalaryOrderRequestValidator : AbstractValidator<SalaryOrderRequest>
{
    public SalaryOrderRequestValidator()
    {
        RuleFor(x => x.OrderType)
            .Must(type => Enum.IsDefined((ESalaryOrderType)type))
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

            RuleFor(x => x.WorkingWeekDayIds).Cascade(CascadeMode.Stop).NotEmpty()
                .WithErrorCode(SalaryOrderErrors.WorkingWeekDaysAreRequired.Code)
                .WithMessage(SalaryOrderErrors.WorkingWeekDaysAreRequired.Description)
                .Must(ids => ids!.All(id => id is >= 1 and <= 7) && ids!.Distinct().Count() == ids!.Count)
                .WithErrorCode(SalaryOrderErrors.WorkingWeekDaysAreInvalid.Code)
                .WithMessage(SalaryOrderErrors.WorkingWeekDaysAreInvalid.Description);
        });

        When(x => x.OrderType == (int)ESalaryOrderType.Removal,
            () => RuleFor(x => x.AssignmentOrderId).NotNull()
                .WithErrorCode(SalaryOrderErrors.AssignmentIsRequired.Code)
                .WithMessage(SalaryOrderErrors.AssignmentIsRequired.Description));

        When(x => x.OrderType == (int)ESalaryOrderType.TuitionDeduction, () =>
        {
            RuleFor(x => x.TeacherContractId).NotNull().WithErrorCode(SalaryOrderErrors.EmployeeIsRequired.Code)
                .WithMessage(SalaryOrderErrors.EmployeeIsRequired.Description);

            RuleFor(x => x.StudentContractId).NotNull().WithErrorCode(SalaryOrderErrors.StudentIsRequired.Code)
                .WithMessage(SalaryOrderErrors.StudentIsRequired.Description);

            RuleFor(x => x.FundingPercent)
                .Must(percent => percent is >= 0m and <= 100m && decimal.Round(percent.Value, 2) == percent.Value)
                .WithErrorCode(SalaryOrderErrors.FundingPercentIsInvalid.Code)
                .WithMessage(SalaryOrderErrors.FundingPercentIsInvalid.Description);
        });

        When(
            x => x.OrderType is (int)ESalaryOrderType.TaxFreeMinimum
                or (int)ESalaryOrderType.TaxFreeMinimumCancellation,
            () => RuleFor(x => x.TeacherContractId).NotNull().WithErrorCode(SalaryOrderErrors.EmployeeIsRequired.Code)
                .WithMessage(SalaryOrderErrors.EmployeeIsRequired.Description));

        When(x => x.OrderType == (int)ESalaryOrderType.TaxFreeMinimum,
            () => RuleFor(x => x.TaxFreeAmount)
                .Must(amount => amount is > 0m && decimal.Round(amount.Value, 2) == amount.Value)
                .WithErrorCode(SalaryOrderErrors.TaxFreeAmountIsInvalid.Code)
                .WithMessage(SalaryOrderErrors.TaxFreeAmountIsInvalid.Description));
    }
}
