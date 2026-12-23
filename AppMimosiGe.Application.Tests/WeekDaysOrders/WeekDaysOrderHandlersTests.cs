using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.GroupOrders;
using AppMimosiGe.Application.GroupOrders.Models;
using AppMimosiGe.Application.WeekDaysOrders;
using AppMimosiGe.Application.WeekDaysOrders.CreateWeekDaysOrder;
using AppMimosiGe.Application.WeekDaysOrders.DeleteWeekDaysOrder;
using AppMimosiGe.Application.WeekDaysOrders.GetWeekDaysOrder;
using AppMimosiGe.Application.WeekDaysOrders.GetWeekDaysOrderPrint;
using AppMimosiGe.Application.WeekDaysOrders.GetWeekDaysOrders;
using AppMimosiGe.Application.WeekDaysOrders.Models;
using AppMimosiGe.Application.WeekDaysOrders.UpdateWeekDaysOrder;
using AppMimosiGeShared.Contracts.Errors;
using AppMimosiGeShared.Contracts.V1.Requests;
using AppMimosiGeShared.Contracts.V1.Responses;
using BackendCarcass.Application.Identity;
using Microsoft.EntityFrameworkCore;
using MimosiGeCore.Domain.Models;
using Moq;
using SystemTools.Domain.Abstractions;
using SystemTools.SharedKernel;
using Xunit;

namespace AppMimosiGe.Application.Tests.WeekDaysOrders;

//ბრძანებები: 1 (26.1, 01.09.2026-იდან) და 2 (26.2, 01.12.2026-იდან), ორივე 01.09.2026-ს გამოცემული; გაცემულია ნოემბრის
//ხელფასი (გადარიცხვა 04.12.2026), ამიტომ 1 ჩაკეტილია, 2 არა. დღეს 10.12.2026-ია
public sealed class WeekDaysOrderHandlersTests
{
    private readonly Mock<ICurrentUser> _currentUser = new();
    private readonly List<WeekDaysOrder> _orders = [Order(1, Day(2026, 9, 1)), Order(2, Day(2026, 12, 1))];
    private readonly Mock<IWeekDaysOrdersRepository> _repository = new();
    private readonly TimeProvider _timeProvider =
        TimeProviderAt(new DateTimeOffset(2026, 12, 10, 14, 30, 0, TimeSpan.Zero));
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private WeekDaysOrder? _addedOrder;

    public WeekDaysOrderHandlersTests()
    {
        _currentUser.Setup(u => u.Name).Returns("accountant");
        _repository.Setup(r => r.GetOrders(It.IsAny<CancellationToken>())).ReturnsAsync(_orders);
        _repository.Setup(r => r.GetOrderForChange(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int id, CancellationToken _) => _orders.Find(o => o.Id == id));
        _repository.Setup(r => r.GetPaidSalaries(Day(2026, 12, 10), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new PaidSalary(Day(2026, 12, 5), Day(2026, 12, 4), false)]);
        _repository.Setup(r => r.NextNumber(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int numberYear, CancellationToken _) => new OrderNumber(numberYear, 3));
        _repository.Setup(r => r.AddOrder(It.IsAny<WeekDaysOrder>())).Callback((WeekDaysOrder o) => _addedOrder = o);
    }

    private static DateTime Day(int year, int month, int day) => new(year, month, day, 0, 0, 0, DateTimeKind.Unspecified);

    private static TimeProvider TimeProviderAt(DateTimeOffset now)
    {
        var timeProvider = new Mock<TimeProvider>();
        timeProvider.Setup(t => t.GetUtcNow()).Returns(now);
        timeProvider.Setup(t => t.LocalTimeZone).Returns(TimeZoneInfo.Utc);
        return timeProvider.Object;
    }

    private static WeekDaysOrder Order(int id, DateTime effectiveDate) =>
        new()
        {
            Id = id,
            NumberYear = 26,
            Number = id,
            IssueDate = Day(2026, 9, 1),
            EffectiveDate = effectiveDate,
            OrganizationName = "ორგანიზაცია",
            SignerTitle = "დირექტორი",
            SignerName = "ხელმომწერი",
            CreatedByUserName = "admin",
            Days =
            [
                .. Enumerable.Range(1, 7).Reverse().Select(x =>
                    new WeekDaysOrderDay { WeekDaysOrderId = id, WeekDayId = x, IsOfficial = x == 7, IsOwn = x > 5 })
            ]
        };

    //ახალი დღეები: ოფიციალურად შაბათი და კვირა ისვენებს, ცენტრში მხოლოდ ორშაბათი
    private static WeekDaysOrderRequest Request(DateTime effectiveDate) =>
        new()
        {
            EffectiveDate = effectiveDate.AddHours(9),
            Days = [.. Enumerable.Range(1, 7).Select(x => new WeekDaysOrderDayRequest(x, x > 5, x == 1))]
        };

    private static void AssertNewDays(WeekDaysOrder order)
    {
        Assert.Equal(Enumerable.Range(1, 7).Select(x => (x, x > 5, x == 1)),
            order.Days.OrderBy(d => d.WeekDayId).Select(d => (d.WeekDayId, d.IsOfficial, d.IsOwn)));
    }

    private void AssertNotSaved(Result result, Error error)
    {
        Assert.True(result.IsFailure);
        Assert.Equal(error.Code, result.Error.Code);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private Task<Result<int>> Create(DateTime effectiveDate)
    {
        var settings = new GroupOrdersSettings
        {
            OrganizationName = "ახალი ორგანიზაცია", SignerTitle = "ახალი თანამდებობა", SignerName = "ახალი ხელმომწერი"
        };
        return new CreateWeekDaysOrderCommandHandler(_repository.Object, _unitOfWork.Object, _currentUser.Object,
            _timeProvider, settings).Handle(new CreateWeekDaysOrderCommand(Request(effectiveDate)),
            CancellationToken.None);
    }

    private Task<Result> Update(int id, DateTime effectiveDate)
    {
        return new UpdateWeekDaysOrderCommandHandler(_repository.Object, _unitOfWork.Object, _currentUser.Object,
            _timeProvider).Handle(new UpdateWeekDaysOrderCommand(id, Request(effectiveDate)), CancellationToken.None);
    }

    private Task<Result> Delete(int id)
    {
        return new DeleteWeekDaysOrderCommandHandler(_repository.Object, _unitOfWork.Object, _timeProvider).Handle(
            new DeleteWeekDaysOrderCommand(id), CancellationToken.None);
    }

    [Fact]
    public async Task GetList_ReturnsTheLatestFirstWithSortedDaysAndLocks()
    {
        // Act
        Result<List<WeekDaysOrderResponse>> result =
            await new GetWeekDaysOrdersQueryHandler(_repository.Object, _timeProvider).Handle(
                new GetWeekDaysOrdersQuery(), CancellationToken.None);

        // Assert
        Assert.Equal([(2, "26.2", false), (1, "26.1", true)], result.Value.Select(r => (r.Id, r.Number, r.IsLocked)));
        Assert.Equal(Day(2026, 12, 1), result.Value[0].EffectiveDate);
        Assert.Equal(Day(2026, 9, 1), result.Value[0].IssueDate);
        Assert.Equal(Enumerable.Range(1, 7).Select(x => new WeekDaysOrderDayResponse(x, x == 7, x > 5)),
            result.Value[0].Days);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(2, false)]
    public async Task GetOne_ReturnsTheOrderWithItsLock(int id, bool isLocked)
    {
        // Act
        Result<WeekDaysOrderResponse> result =
            await new GetWeekDaysOrderQueryHandler(_repository.Object, _timeProvider).Handle(
                new GetWeekDaysOrderQuery(id), CancellationToken.None);

        // Assert
        Assert.Equal(id, result.Value.Id);
        Assert.Equal(isLocked, result.Value.IsLocked);
    }

    [Fact]
    public async Task GetOneAndPrint_UnknownOrder_AreNotFound()
    {
        AssertNotSaved(await new GetWeekDaysOrderQueryHandler(_repository.Object, _timeProvider).Handle(
            new GetWeekDaysOrderQuery(9), CancellationToken.None), WeekDaysOrderErrors.WeekDaysOrderNotFound);
        AssertNotSaved(await new GetWeekDaysOrderPrintQueryHandler(_repository.Object).Handle(
            new GetWeekDaysOrderPrintQuery(9), CancellationToken.None), WeekDaysOrderErrors.WeekDaysOrderNotFound);
    }

    [Fact]
    public async Task GetPrint_ReturnsTheTextsOfTheOrder()
    {
        // Act
        Result<WeekDaysOrderPrintResponse> result = await new GetWeekDaysOrderPrintQueryHandler(_repository.Object)
            .Handle(new GetWeekDaysOrderPrintQuery(2), CancellationToken.None);

        // Assert
        WeekDaysOrderPrintResponse print = result.Value;
        Assert.Equal((2, "26.2", Day(2026, 9, 1), Day(2026, 12, 1)),
            (print.Id, print.Number, print.IssueDate, print.EffectiveDate));
        Assert.Equal(("ორგანიზაცია", "დირექტორი", "ხელმომწერი"),
            (print.OrganizationName, print.SignerTitle, print.SignerName));
        Assert.Equal(Enumerable.Range(1, 7), print.Days.Select(d => d.WeekDayId));
    }

    //უკან დათარიღებული ბრძანებაც იქმნება: გაცემული ხელფასი აღარ გადაითვლება
    [Theory]
    [InlineData(2027, 1, 1)]
    [InlineData(2026, 11, 15)]
    public async Task Create_SavesTheOrderWithItsNumberAndTexts(int year, int month, int day)
    {
        // Act
        Result<int> result = await Create(Day(year, month, day));

        // Assert
        Assert.True(result.IsSuccess);
        WeekDaysOrder order = _addedOrder!;
        Assert.Equal((26, 3), (order.NumberYear, order.Number));
        Assert.Equal((Day(2026, 12, 10), Day(year, month, day)), (order.IssueDate, order.EffectiveDate));
        Assert.Equal(("ახალი ორგანიზაცია", "ახალი თანამდებობა", "ახალი ხელმომწერი"),
            (order.OrganizationName, order.SignerTitle, order.SignerName));
        Assert.Equal("accountant", order.CreatedByUserName);
        Assert.Equal(new DateTime(2026, 12, 10, 14, 30, 0, DateTimeKind.Unspecified), order.CreatedAt);
        AssertNewDays(order);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Create_UsedEffectiveDate_IsAConflict()
    {
        AssertNotSaved(await Create(Day(2026, 12, 1)), WeekDaysOrderErrors.EffectiveDateIsUsed);
        Assert.Null(_addedOrder);
    }

    [Fact]
    public async Task Create_NumberTakenConcurrently_IsAConflict()
    {
        // Arrange
        _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DbUpdateConcurrencyException());

        // Act
        Result<int> result = await Create(Day(2027, 1, 1));

        // Assert
        Assert.Equal(WeekDaysOrderErrors.WeekDaysOrderSavedConcurrently.Code, result.Error.Code);
    }

    //თარიღის უცვლელად შენახვაც შეიძლება; დღეების არსებული ჩანაწერები ადგილზე იცვლება
    [Theory]
    [InlineData(1)]
    [InlineData(15)]
    public async Task Update_ChangesTheDateAndTheDays(int day)
    {
        // Arrange
        List<WeekDaysOrderDay> days = [.. _orders[1].Days];

        // Act
        Result result = await Update(2, Day(2026, 12, day));

        // Assert
        Assert.True(result.IsSuccess);
        WeekDaysOrder order = _orders[1];
        Assert.Equal(Day(2026, 12, day), order.EffectiveDate);
        AssertNewDays(order);
        Assert.Equal(days, order.Days);
        Assert.Equal(2, order.Number);
        Assert.Equal(Day(2026, 9, 1), order.IssueDate);
        Assert.Equal("accountant", order.ChangedByUserName);
        Assert.Equal(new DateTime(2026, 12, 10, 14, 30, 0, DateTimeKind.Unspecified), order.ChangedAt);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Update_LockedUsedOrUnknown_IsRejected()
    {
        Error paid = WeekDaysOrderErrors.SalaryIsPaid(Day(2026, 12, 5), Day(2026, 12, 4));

        AssertNotSaved(await Update(1, Day(2027, 1, 1)), paid);
        //ახალი თარიღით ბრძანება გაცემულ ნოემბერს მოიცავდა
        AssertNotSaved(await Update(2, Day(2026, 11, 20)), paid);
        AssertNotSaved(await Update(2, Day(2026, 9, 1)), WeekDaysOrderErrors.EffectiveDateIsUsed);
        AssertNotSaved(await Update(9, Day(2027, 1, 1)), WeekDaysOrderErrors.WeekDaysOrderNotFound);
        Assert.Equal(Day(2026, 12, 1), _orders[1].EffectiveDate);
    }

    [Fact]
    public async Task Delete_RemovesTheOrder()
    {
        // Act
        Result result = await Delete(2);

        // Assert
        Assert.True(result.IsSuccess);
        _repository.Verify(r => r.RemoveOrder(_orders[1]), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Delete_LockedOrUnknown_IsRejected()
    {
        AssertNotSaved(await Delete(1), WeekDaysOrderErrors.SalaryIsPaid(Day(2026, 12, 5), Day(2026, 12, 4)));
        AssertNotSaved(await Delete(9), WeekDaysOrderErrors.WeekDaysOrderNotFound);
        _repository.Verify(r => r.RemoveOrder(It.IsAny<WeekDaysOrder>()), Times.Never);
    }
}
