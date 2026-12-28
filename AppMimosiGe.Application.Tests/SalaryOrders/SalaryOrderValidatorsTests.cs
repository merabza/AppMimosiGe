using System;
using System.Globalization;
using System.Linq;
using AppMimosiGe.Application.SalaryOrders.CreateSalaryOrder;
using AppMimosiGe.Application.SalaryOrders.UpdateSalaryOrder;
using AppMimosiGe.Application.SalaryOrders.Validation;
using AppMimosiGeShared.Contracts.Errors;
using AppMimosiGeShared.Contracts.V1.Requests;
using BackendCarcassShared.Contracts.Errors;
using FluentValidation.Results;
using MimosiGeCore.Domain.Models;
using Xunit;

namespace AppMimosiGe.Application.Tests.SalaryOrders;

public sealed class SalaryOrderValidatorsTests
{
    private static readonly DateTime OrderDate = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Unspecified);

    private static SalaryOrderRequest Assignment(int? employee = 1, int? salaryType = 8, decimal? grossAmount = 1250m,
        DateTime? orderDate = null, int[]? weekDayIds = null) =>
        new()
        {
            OrderType = (int)ESalaryOrderType.Assignment,
            OrderDate = orderDate ?? OrderDate,
            TeacherContractId = employee,
            SalaryPartTypeId = salaryType,
            GrossAmount = grossAmount,
            WorkingWeekDayIds = weekDayIds ?? [1, 2, 3, 4, 5]
        };

    private static SalaryOrderRequest Removal(int? assignmentId = 7) =>
        new() { OrderType = (int)ESalaryOrderType.Removal, OrderDate = OrderDate, AssignmentOrderId = assignmentId };

    private static string[] ErrorCodes(SalaryOrderRequest request)
    {
        ValidationResult result = new SalaryOrderRequestValidator().Validate(request);
        return [.. result.Errors.Select(e => e.ErrorCode)];
    }

    [Fact]
    public void ValidAssignment_HasNoErrors()
    {
        Assert.Empty(ErrorCodes(Assignment()));
    }

    //მოხსნას თანამშრომელი, ხელფასის სახე და თანხა არ სჭირდება
    [Fact]
    public void ValidRemoval_HasNoErrors()
    {
        Assert.Empty(ErrorCodes(Removal()));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void UnknownOrderType_IsAnError(int orderType)
    {
        string[] codes = ErrorCodes(new SalaryOrderRequest { OrderType = orderType, OrderDate = OrderDate });

        Assert.Equal([SalaryOrderErrors.OrderTypeIsInvalid.Code], codes);
    }

    //AppMimosiGe#17
    [Theory]
    [InlineData("6000", true)]
    [InlineData("0.01", true)]
    [InlineData("0", false)]
    [InlineData("-1", false)]
    [InlineData("10.001", false)]
    [InlineData(null, false)]
    public void TaxFreeMinimum_NeedsAPositiveAmountInTetri(string? amount, bool valid)
    {
        string[] codes = ErrorCodes(new SalaryOrderRequest
        {
            OrderType = (int)ESalaryOrderType.TaxFreeMinimum,
            OrderDate = OrderDate,
            TeacherContractId = 1,
            TaxFreeAmount = amount is null ? null : decimal.Parse(amount, CultureInfo.InvariantCulture)
        });

        Assert.Equal(valid ? [] : [SalaryOrderErrors.TaxFreeAmountIsInvalid.Code], codes);
    }

    [Theory]
    [InlineData(ESalaryOrderType.TaxFreeMinimum)]
    [InlineData(ESalaryOrderType.TaxFreeMinimumCancellation)]
    public void TaxFreeOrders_NeedAnEmployee(ESalaryOrderType orderType)
    {
        string[] codes = ErrorCodes(new SalaryOrderRequest
        {
            OrderType = (int)orderType, OrderDate = OrderDate, TaxFreeAmount = 6000m
        });

        Assert.Equal([SalaryOrderErrors.EmployeeIsRequired.Code], codes);
    }

    [Fact]
    public void TaxFreeMinimumCancellation_NeedsNoAmount()
    {
        Assert.Empty(ErrorCodes(new SalaryOrderRequest
        {
            OrderType = (int)ESalaryOrderType.TaxFreeMinimumCancellation, OrderDate = OrderDate, TeacherContractId = 1
        }));
    }

    [Fact]
    public void MissingOrderDate_IsAnError()
    {
        string[] codes = ErrorCodes(new SalaryOrderRequest
        {
            OrderType = (int)ESalaryOrderType.Removal, AssignmentOrderId = 7
        });

        Assert.Equal([SalaryOrderErrors.OrderDateIsRequired.Code], codes);
    }

    [Fact]
    public void AssignmentWithoutItsFields_HasAnErrorForEach()
    {
        string[] codes = ErrorCodes(Assignment(null, null, null, weekDayIds: []));

        Assert.Equal(
        [
            SalaryOrderErrors.EmployeeIsRequired.Code, SalaryOrderErrors.SalaryTypeIsRequired.Code,
            SalaryOrderErrors.GrossAmountMustBePositive.Code, SalaryOrderErrors.WorkingWeekDaysAreRequired.Code
        ], codes);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AssignmentWithoutAPositiveGross_IsAnError(int grossAmount)
    {
        Assert.Equal([SalaryOrderErrors.GrossAmountMustBePositive.Code], ErrorCodes(Assignment(grossAmount: grossAmount)));
    }

    //AppMimosiGe#16: სამუშაო კვირის დღეები სავალდებულოა
    [Fact]
    public void AssignmentWithNullWeekDays_IsAnError()
    {
        string[] codes = ErrorCodes(new SalaryOrderRequest
        {
            OrderType = (int)ESalaryOrderType.Assignment,
            OrderDate = OrderDate,
            TeacherContractId = 1,
            SalaryPartTypeId = 8,
            GrossAmount = 1250m
        });

        Assert.Equal([SalaryOrderErrors.WorkingWeekDaysAreRequired.Code], codes);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(7, 1, 2, 3, 4, 5, 6)]
    public void AssignmentWithDifferentWeekDays_HasNoErrors(params int[] weekDayIds)
    {
        Assert.Empty(ErrorCodes(Assignment(weekDayIds: weekDayIds)));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 8)]
    [InlineData(1, 2, 1)]
    public void AssignmentWithUnknownOrRepeatedWeekDays_IsAnError(params int[] weekDayIds)
    {
        Assert.Equal([SalaryOrderErrors.WorkingWeekDaysAreInvalid.Code],
            ErrorCodes(Assignment(weekDayIds: weekDayIds)));
    }

    //AppMimosiGe#14
    [Theory]
    [InlineData("0")]
    [InlineData("33.33")]
    [InlineData("100")]
    public void TuitionDeduction_HasNoErrors(string percent)
    {
        Assert.Empty(ErrorCodes(Tuition(decimal.Parse(percent, CultureInfo.InvariantCulture))));
    }

    [Theory]
    [InlineData("-0.01")]
    [InlineData("100.01")]
    [InlineData("50.005")]
    [InlineData(null)]
    public void TuitionDeductionWithAWrongPercent_IsAnError(string? percent)
    {
        decimal? value = percent is null ? null : decimal.Parse(percent, CultureInfo.InvariantCulture);

        Assert.Equal([SalaryOrderErrors.FundingPercentIsInvalid.Code], ErrorCodes(Tuition(value)));
    }

    [Fact]
    public void TuitionDeductionWithoutTheEmployeeAndTheStudent_IsAnError()
    {
        string[] codes = ErrorCodes(new SalaryOrderRequest
        {
            OrderType = (int)ESalaryOrderType.TuitionDeduction, OrderDate = OrderDate, FundingPercent = 50m
        });

        Assert.Equal([SalaryOrderErrors.EmployeeIsRequired.Code, SalaryOrderErrors.StudentIsRequired.Code], codes);
    }

    private static SalaryOrderRequest Tuition(decimal? percent) =>
        new()
        {
            OrderType = (int)ESalaryOrderType.TuitionDeduction,
            OrderDate = OrderDate,
            TeacherContractId = 1,
            StudentContractId = 10,
            FundingPercent = percent
        };

    [Fact]
    public void RemovalWithoutTheAssignment_IsAnError()
    {
        Assert.Equal([SalaryOrderErrors.AssignmentIsRequired.Code], ErrorCodes(Removal(null)));
    }

    [Fact]
    public void CreateCommand_WithoutRequest_IsAnError()
    {
        ValidationResult result = new CreateSalaryOrderCommandValidator().Validate(new CreateSalaryOrderCommand(null));

        Assert.Equal([CrudApiErrors.UploadedInformationCouldNotBeDecrypted.Code],
            result.Errors.Select(e => e.ErrorCode));
    }

    [Fact]
    public void CreateCommand_ChecksTheRequest()
    {
        ValidationResult result =
            new CreateSalaryOrderCommandValidator().Validate(new CreateSalaryOrderCommand(Removal(null)));

        Assert.Equal([SalaryOrderErrors.AssignmentIsRequired.Code], result.Errors.Select(e => e.ErrorCode));
    }

    [Fact]
    public void UpdateCommand_WithoutRequest_IsAnError()
    {
        ValidationResult result =
            new UpdateSalaryOrderCommandValidator().Validate(new UpdateSalaryOrderCommand(7, null));

        Assert.Equal([CrudApiErrors.UploadedInformationCouldNotBeDecrypted.Code],
            result.Errors.Select(e => e.ErrorCode));
    }

    [Fact]
    public void UpdateCommand_ChecksTheRequest()
    {
        ValidationResult result =
            new UpdateSalaryOrderCommandValidator().Validate(new UpdateSalaryOrderCommand(7, Assignment(null)));

        Assert.Equal([SalaryOrderErrors.EmployeeIsRequired.Code], result.Errors.Select(e => e.ErrorCode));
    }
}
