using System;
using System.Collections.Generic;
using System.Linq;
using AppMimosiGe.Application.WeekDaysOrders.CreateWeekDaysOrder;
using AppMimosiGe.Application.WeekDaysOrders.UpdateWeekDaysOrder;
using AppMimosiGe.Application.WeekDaysOrders.Validation;
using AppMimosiGeShared.Contracts.Errors;
using AppMimosiGeShared.Contracts.V1.Requests;
using BackendCarcassShared.Contracts.Errors;
using Xunit;

namespace AppMimosiGe.Application.Tests.WeekDaysOrders;

public sealed class WeekDaysOrderValidatorsTests
{
    private static readonly DateTime Date = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Unspecified);

    private static List<WeekDaysOrderDayRequest> Days(IEnumerable<int> weekDayIds, params int[] ownRest)
    {
        return [.. weekDayIds.Select(id => new WeekDaysOrderDayRequest(id, false, ownRest.Contains(id)))];
    }

    private static string[] ErrorCodes(DateTime? effectiveDate, IReadOnlyList<WeekDaysOrderDayRequest>? days)
    {
        var request = new WeekDaysOrderRequest { EffectiveDate = effectiveDate, Days = days };
        return [.. new WeekDaysOrderRequestValidator().Validate(request).Errors.Select(e => e.ErrorCode)];
    }

    [Fact]
    public void ValidRequest_HasNoErrors()
    {
        Assert.Empty(ErrorCodes(Date, Days([7, 6, 5, 4, 3, 2, 1], 6, 7)));
    }

    [Fact]
    public void MissingEffectiveDate_IsAnError()
    {
        Assert.Equal([WeekDaysOrderErrors.EffectiveDateIsRequired.Code], ErrorCodes(null, Days(Enumerable.Range(1, 7))));
    }

    [Theory]
    [InlineData(1, 2, 3, 4, 5, 6)]
    [InlineData(1, 2, 3, 4, 5, 6, 6)]
    [InlineData(0, 1, 2, 3, 4, 5, 6)]
    [InlineData(1, 2, 3, 4, 5, 6, 7, 7)]
    public void NotEveryWeekDayOnce_IsAnError(params int[] weekDayIds)
    {
        Assert.Equal([WeekDaysOrderErrors.WeekDaysAreInvalid.Code], ErrorCodes(Date, Days(weekDayIds)));
    }

    [Fact]
    public void MissingDays_IsAnError()
    {
        Assert.Equal([WeekDaysOrderErrors.WeekDaysAreInvalid.Code], ErrorCodes(Date, null));
        Assert.Equal([WeekDaysOrderErrors.WeekDaysAreInvalid.Code], ErrorCodes(Date, [null!]));
    }

    [Fact]
    public void MissingDayAmongTheOthers_IsAnError()
    {
        Assert.Equal([WeekDaysOrderErrors.WeekDaysAreInvalid.Code],
            ErrorCodes(Date, [.. Days(Enumerable.Range(1, 6)), null!]));
    }

    [Fact]
    public void EveryDayIsRest_IsAnError()
    {
        Assert.Equal([WeekDaysOrderErrors.NoWorkingWeekDay.Code],
            ErrorCodes(Date, Days(Enumerable.Range(1, 7), 1, 2, 3, 4, 5, 6, 7)));
    }

    [Fact]
    public void CommandsWithoutARequest_AreInvalid()
    {
        string code = CrudApiErrors.UploadedInformationCouldNotBeDecrypted.Code;

        Assert.Equal(code,
            Assert.Single(new CreateWeekDaysOrderCommandValidator().Validate(new CreateWeekDaysOrderCommand(null)).Errors)
                .ErrorCode);
        Assert.Equal(code,
            Assert.Single(new UpdateWeekDaysOrderCommandValidator().Validate(new UpdateWeekDaysOrderCommand(5, null))
                .Errors).ErrorCode);
    }

    [Fact]
    public void Commands_CheckTheRequest()
    {
        var request = new WeekDaysOrderRequest { Days = Days(Enumerable.Range(1, 7)) };

        Assert.False(new CreateWeekDaysOrderCommandValidator().Validate(new CreateWeekDaysOrderCommand(request)).IsValid);
        Assert.False(new UpdateWeekDaysOrderCommandValidator().Validate(new UpdateWeekDaysOrderCommand(5, request))
            .IsValid);
    }
}
