using System;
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
        DateTime? orderDate = null) =>
        new()
        {
            OrderType = (int)ESalaryOrderType.Assignment,
            OrderDate = orderDate ?? OrderDate,
            TeacherContractId = employee,
            SalaryPartTypeId = salaryType,
            GrossAmount = grossAmount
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
    [InlineData(3)]
    public void UnknownOrderType_IsAnError(int orderType)
    {
        string[] codes = ErrorCodes(new SalaryOrderRequest { OrderType = orderType, OrderDate = OrderDate });

        Assert.Equal([SalaryOrderErrors.OrderTypeIsInvalid.Code], codes);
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
        string[] codes = ErrorCodes(Assignment(null, null, null));

        Assert.Equal(
        [
            SalaryOrderErrors.EmployeeIsRequired.Code, SalaryOrderErrors.SalaryTypeIsRequired.Code,
            SalaryOrderErrors.GrossAmountMustBePositive.Code
        ], codes);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AssignmentWithoutAPositiveGross_IsAnError(int grossAmount)
    {
        Assert.Equal([SalaryOrderErrors.GrossAmountMustBePositive.Code], ErrorCodes(Assignment(grossAmount: grossAmount)));
    }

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
