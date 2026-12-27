using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AppMimosiGe.Application.SalaryDayOrders.CreateSalaryDayOrder;
using AppMimosiGe.Application.SalaryDayOrders.UpdateSalaryDayOrder;
using AppMimosiGeShared.Contracts.Errors;
using AppMimosiGeShared.Contracts.V1.Requests;
using BackendCarcassShared.Contracts.Errors;
using FluentValidation.Results;
using Xunit;

namespace AppMimosiGe.Application.Tests.SalaryDayOrders;

public sealed class SalaryDayOrderValidatorsTests
{
    private static readonly DateTime First = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Unspecified);

    private static SalaryDayOrderRequest Request(int salaryDay = 5, int monthKind = 1,
        IReadOnlyList<int>? official = null, IReadOnlyList<int>? own = null) =>
        new()
        {
            OrderDate = First,
            SalaryDay = salaryDay,
            MonthKind = monthKind,
            OfficialNonWorkingWeekDayIds = official,
            OwnNonWorkingWeekDayIds = own
        };

    //შექმნისა და შეცვლის ვალიდატორები ერთსა და იმავე წესებს ამოწმებს
    private static async Task AssertCodes(SalaryDayOrderRequest? request, params string[] expected)
    {
        ValidationResult create = await new CreateSalaryDayOrderCommandValidator().ValidateAsync(
            new CreateSalaryDayOrderCommand(request));
        ValidationResult update = await new UpdateSalaryDayOrderCommandValidator().ValidateAsync(
            new UpdateSalaryDayOrderCommand(1, request));
        Assert.Equal(expected, create.Errors.Select(e => e.ErrorCode));
        Assert.Equal(expected, update.Errors.Select(e => e.ErrorCode));
    }

    [Fact]
    public async Task ValidRequests_HaveNoErrors()
    {
        await AssertCodes(Request());
        await AssertCodes(Request(1, official: [6, 7], own: []));
        await AssertCodes(Request(31, official: [1, 2, 3, 4, 5, 6], own: [1, 2, 3, 4, 5, 6, 7]));
    }

    [Fact]
    public async Task NoRequest_ReturnsTheDecryptionError()
    {
        await AssertCodes(null, CrudApiErrors.UploadedInformationCouldNotBeDecrypted.Code);
    }

    [Fact]
    public async Task NoOrderDate_ReturnsTheError()
    {
        await AssertCodes(new SalaryDayOrderRequest { SalaryDay = 5, MonthKind = 1 },
            SalaryDayOrderErrors.EffectiveDateIsRequired.Code);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(32)]
    public async Task SalaryDayOutsideTheMonth_ReturnsTheError(int salaryDay)
    {
        await AssertCodes(Request(salaryDay), SalaryDayOrderErrors.SalaryDayIsInvalid.Code);
    }

    //issue: მიმდინარე თვით დარიცხვის ბრძანება არ ინახება, რიცხვის მიუხედავად
    [Theory]
    [InlineData(5)]
    [InlineData(20)]
    public async Task CurrentMonth_ReturnsTheError(int salaryDay)
    {
        await AssertCodes(Request(salaryDay, 2), SalaryDayOrderErrors.CurrentMonthIsNotSupported.Code);
        Assert.Equal("მიმდინარე თვით დარიცხვა არ შეიძლება",
            SalaryDayOrderErrors.CurrentMonthIsNotSupported.Description);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public async Task UnknownMonthKind_ReturnsTheError(int monthKind)
    {
        await AssertCodes(Request(monthKind: monthKind), SalaryDayOrderErrors.MonthKindIsInvalid.Code);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(8)]
    [InlineData(6, 6)]
    public async Task InvalidWeekDays_ReturnTheError(params int[] ids)
    {
        await AssertCodes(Request(official: ids), SalaryDayOrderErrors.NonWorkingWeekDaysAreInvalid.Code);
        await AssertCodes(Request(own: ids), SalaryDayOrderErrors.NonWorkingWeekDaysAreInvalid.Code);
    }

    [Fact]
    public async Task EveryDayOfficiallyNonWorking_ReturnsTheError()
    {
        await AssertCodes(Request(official: [1, 2, 3, 4, 5, 6, 7]),
            SalaryDayOrderErrors.OfficialWorkingWeekDayIsRequired.Code);
    }
}
