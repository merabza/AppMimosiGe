using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.GroupOrders;
using AppMimosiGe.Application.GroupOrders.Models;
using AppMimosiGe.Application.Salary.Models;
using AppMimosiGe.Application.SalaryDayOrders;
using AppMimosiGe.Application.SalaryDayOrders.CreateSalaryDayOrder;
using AppMimosiGe.Application.SalaryDayOrders.DeleteSalaryDayOrder;
using AppMimosiGe.Application.SalaryDayOrders.GetSalaryDates;
using AppMimosiGe.Application.SalaryDayOrders.GetSalaryDayOrder;
using AppMimosiGe.Application.SalaryDayOrders.GetSalaryDayOrderPrint;
using AppMimosiGe.Application.SalaryDayOrders.GetSalaryDayOrders;
using AppMimosiGe.Application.SalaryDayOrders.Models;
using AppMimosiGe.Application.SalaryDayOrders.UpdateSalaryDayOrder;
using AppMimosiGe.Application.SalaryOrders;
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

namespace AppMimosiGe.Application.Tests.SalaryDayOrders;

//დღეს 10.12.2026-ია; შენახულია ბრძანება 7 (26.7): 5 რიცხვი 01.09.2026-იდან, ოფიციალურად არასამუშაო შაბათი და კვირა
public sealed class SalaryDayOrderHandlersTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 14, 30, 0, TimeSpan.Zero);

    private readonly Mock<ICurrentUser> _currentUser = new();
    private readonly Mock<ISalaryDayOrdersRepository> _repository = new();
    private readonly Mock<ISalaryOrdersRepository> _salaryOrdersRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    //მოსწავლე, რომლის საფასურიც ხელფასიდან კავდება (AppMimosiGe#14)
    private readonly StudentContract _studentContract = new()
    {
        ScId = 10, ContractNumber = "S10", DesiredMonthlyPaymentDay = 3
    };
    private SalaryDayOrder? _addedOrder;

    public SalaryDayOrderHandlersTests()
    {
        _currentUser.Setup(u => u.Name).Returns("accountant");
        _salaryOrdersRepository.Setup(r => r.NextNumber(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int numberYear, CancellationToken _) => new OrderNumber(numberYear, 8));
        _repository.Setup(r => r.GetOrders(It.IsAny<CancellationToken>())).ReturnsAsync([
            new SalaryDayOrderData(7, new OrderNumber(26, 7), Day(2026, 8, 30), Day(2026, 9, 1), 5,
                ESalaryMonthKind.Previous, [6, 7], [])
        ]);
        _repository.Setup(r => r.GetPaidHeaders(It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _repository.Setup(r => r.GetOfficialHolidays(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _repository.Setup(r => r.GetTuitionStudentContractsForChange(Day(2026, 12, 10), It.IsAny<CancellationToken>()))
            .ReturnsAsync([_studentContract]);
        _repository.Setup(r => r.AddOrder(It.IsAny<SalaryDayOrder>()))
            .Callback((SalaryDayOrder o) => _addedOrder = o);
    }

    private static DateTime Day(int year, int month, int day) => new(year, month, day, 0, 0, 0, DateTimeKind.Unspecified);

    private static TimeProvider TimeProviderNow()
    {
        var timeProvider = new Mock<TimeProvider>();
        timeProvider.Setup(t => t.GetUtcNow()).Returns(Now);
        timeProvider.Setup(t => t.LocalTimeZone).Returns(TimeZoneInfo.Utc);
        return timeProvider.Object;
    }

    private static SalaryDayOrderRequest Request(DateTime? orderDate = null, int[]? official = null,
        int[]? own = null) =>
        new()
        {
            OrderDate = orderDate ?? Day(2027, 1, 1).AddHours(5),
            SalaryDay = 10,
            MonthKind = 1,
            OfficialNonWorkingWeekDayIds = official,
            OwnNonWorkingWeekDayIds = own
        };

    private static void AssertError(Result result, Error error)
    {
        Assert.True(result.IsFailure);
        Assert.Equal(error.Code, result.Error.Code);
    }

    private static (int, bool, bool)[] WeekDays(SalaryDayOrder order) =>
        [.. order.SalaryDayOrderWeekDays.OrderBy(d => d.WeekDayId).Select(d => (d.WeekDayId, d.IsOfficial, d.IsOwn))];

    private SalaryDayOrder WithOrderForChange()
    {
        var order = new SalaryDayOrder
        {
            Id = 7,
            NumberYear = 26,
            Number = 7,
            IssueDate = Day(2026, 8, 30),
            OrderDate = Day(2026, 9, 1),
            SalaryDay = 5,
            MonthKind = ESalaryMonthKind.Previous,
            OrganizationName = "ორგანიზაცია",
            SignerTitle = "დირექტორი",
            SignerName = "ხელმომწერი",
            CreatedByUserName = "admin",
            SalaryDayOrderWeekDays =
            [
                new SalaryDayOrderWeekDay { WeekDayId = 6, IsOfficial = true },
                new SalaryDayOrderWeekDay { WeekDayId = 7, IsOfficial = true }
            ]
        };
        _repository.Setup(r => r.GetOrderForChange(7, It.IsAny<CancellationToken>())).ReturnsAsync(order);
        return order;
    }

    //სექტემბრის უწყისი გაცემულია: ბრძანება 7 ჩაკეტილია
    private void WithPaidHeader()
    {
        _repository.Setup(r => r.GetPaidHeaders(Day(2026, 12, 10), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new PaidSalaryHeader(Day(2026, 9, 1), Day(2026, 10, 5), Day(2026, 10, 5))]);
    }

    private void VerifySaved(Times times)
    {
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), times);
    }

    private Task<Result<int>> Create(SalaryDayOrderRequest request) =>
        new CreateSalaryDayOrderCommandHandler(_repository.Object, _salaryOrdersRepository.Object, _unitOfWork.Object,
            _currentUser.Object, TimeProviderNow(), new GroupOrdersSettings()).Handle(
            new CreateSalaryDayOrderCommand(request), CancellationToken.None);

    private Task<Result> Update(SalaryDayOrderRequest request) =>
        new UpdateSalaryDayOrderCommandHandler(_repository.Object, _unitOfWork.Object, _currentUser.Object,
            TimeProviderNow()).Handle(new UpdateSalaryDayOrderCommand(7, request), CancellationToken.None);

    private Task<Result> Delete() =>
        new DeleteSalaryDayOrderCommandHandler(_repository.Object, _unitOfWork.Object, TimeProviderNow()).Handle(
            new DeleteSalaryDayOrderCommand(7), CancellationToken.None);

    private Task<Result<SalaryDatesResponse>> Dates(DateTime? month) =>
        new GetSalaryDatesQueryHandler(_repository.Object).Handle(new GetSalaryDatesQuery(month),
            CancellationToken.None);

    [Fact]
    public async Task Create_StoresTheOrderWithTheSharedNumber()
    {
        // Arrange
        _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask)
            .Callback(() => _addedOrder!.Id = 12);

        // Act
        Result<int> result = await Create(Request(official: [7, 6], own: [7]));

        // Assert
        Assert.Equal(12, result.Value);
        Assert.Equal((26, 8, Day(2026, 12, 10), Day(2027, 1, 1), 10, ESalaryMonthKind.Previous),
            (_addedOrder!.NumberYear, _addedOrder.Number, _addedOrder.IssueDate, _addedOrder.OrderDate,
                _addedOrder.SalaryDay, _addedOrder.MonthKind));
        Assert.Equal([(6, true, false), (7, true, true)], WeekDays(_addedOrder));
        var settings = new GroupOrdersSettings();
        Assert.Equal((settings.OrganizationName, settings.SignerTitle, settings.SignerName, "accountant", Now.DateTime),
            (_addedOrder.OrganizationName, _addedOrder.SignerTitle, _addedOrder.SignerName,
                _addedOrder.CreatedByUserName, _addedOrder.CreatedAt));
    }

    //AppMimosiGe#14: გადახდის რიცხვი ბოლო ბრძანებისაა
    [Fact]
    public async Task Create_LatestOrder_SetsThePaymentDayOfTheTuitionStudents()
    {
        await Create(Request());

        Assert.Equal(10, _studentContract.DesiredMonthlyPaymentDay);
    }

    [Fact]
    public async Task Create_OrderBeforeTheLatestOne_KeepsThePaymentDayOfTheLatestOne()
    {
        await Create(Request(Day(2026, 8, 1)));

        Assert.Equal(5, _studentContract.DesiredMonthlyPaymentDay);
    }

    [Fact]
    public async Task Update_SetsThePaymentDayOfTheTuitionStudents()
    {
        // Arrange
        WithOrderForChange();

        // Act
        await Update(Request(Day(2026, 9, 1)));

        // Assert
        Assert.Equal(10, _studentContract.DesiredMonthlyPaymentDay);
    }

    [Fact]
    public async Task Delete_ReturnsThePaymentDayOfThePreviousOrder()
    {
        // Arrange
        WithOrderForChange();
        _repository.Setup(r => r.GetOrders(It.IsAny<CancellationToken>())).ReturnsAsync([
            new SalaryDayOrderData(7, new OrderNumber(26, 7), Now.Date, Day(2027, 1, 1), 5,
                ESalaryMonthKind.Previous, [], []),
            new SalaryDayOrderData(6, new OrderNumber(26, 6), Now.Date, Day(2026, 9, 1), 15,
                ESalaryMonthKind.Previous, [], [])
        ]);

        // Act
        await Delete();

        // Assert
        Assert.Equal(15, _studentContract.DesiredMonthlyPaymentDay);
    }

    [Fact]
    public async Task Delete_LastOrder_KeepsThePaymentDay()
    {
        // Arrange
        WithOrderForChange();

        // Act
        await Delete();

        // Assert
        Assert.Equal(3, _studentContract.DesiredMonthlyPaymentDay);
    }

    [Fact]
    public async Task Create_WithoutWeekDays_StoresNone()
    {
        await Create(Request());

        Assert.Empty(_addedOrder!.SalaryDayOrderWeekDays);
    }

    [Fact]
    public async Task Create_TakenEffectiveDate_ReturnsConflictAndTakesNoNumber()
    {
        // Act
        Result<int> result = await Create(Request(Day(2026, 9, 1)));

        // Assert
        AssertError(result, SalaryDayOrderErrors.EffectiveDateIsTaken);
        _salaryOrdersRepository.Verify(r => r.NextNumber(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        VerifySaved(Times.Never());
    }

    //დაკავებული თარიღი ერთ-ერთ ბრძანებას აქვს და არა ყველას
    [Fact]
    public async Task Create_EffectiveDateTakenByOneOfTheOrders_ReturnsConflict()
    {
        // Arrange
        _repository.Setup(r => r.GetOrders(It.IsAny<CancellationToken>())).ReturnsAsync([
            new SalaryDayOrderData(7, new OrderNumber(26, 7), Now.Date, Day(2026, 9, 1), 5,
                ESalaryMonthKind.Previous, [], []),
            new SalaryDayOrderData(8, new OrderNumber(26, 8), Now.Date, Day(2027, 1, 1), 5,
                ESalaryMonthKind.Previous, [], [])
        ]);

        // Act + Assert
        AssertError(await Create(Request()), SalaryDayOrderErrors.EffectiveDateIsTaken);
        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Create_ConcurrentSave_ReturnsConflict()
    {
        // Arrange
        _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DbUpdateConcurrencyException());

        // Act + Assert
        AssertError(await Create(Request()), SalaryOrderErrors.OrderSavedConcurrently);
    }

    [Fact]
    public async Task Update_ChangesTheFieldsAndKeepsTheNumber()
    {
        // Arrange
        SalaryDayOrder order = WithOrderForChange();

        // Act: თავისივე თარიღი დაკავებული არ არის
        Result result = await Update(Request(Day(2026, 9, 1), [5, 6], [6]));

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal((26, 7, Day(2026, 8, 30), 10), (order.NumberYear, order.Number, order.IssueDate, order.SalaryDay));
        Assert.Equal([(5, true, false), (6, true, true)], WeekDays(order));
        Assert.Equal(("accountant", (DateTime?)Now.DateTime), (order.ChangedByUserName, order.ChangedAt));
        VerifySaved(Times.Once());
    }

    [Fact]
    public async Task Update_PaidPeriod_ReturnsConflict()
    {
        // Arrange
        SalaryDayOrder order = WithOrderForChange();
        WithPaidHeader();

        // Act + Assert
        AssertError(await Update(Request()), SalaryDayOrderErrors.SalaryDayOrderIsLocked(Now.Date, Now.Date));
        Assert.Equal(5, order.SalaryDay);
        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Update_TakenEffectiveDate_ReturnsConflict()
    {
        // Arrange
        WithOrderForChange();
        _repository.Setup(r => r.GetOrders(It.IsAny<CancellationToken>())).ReturnsAsync([
            new SalaryDayOrderData(8, new OrderNumber(26, 8), Now.Date, Day(2027, 1, 1), 5,
                ESalaryMonthKind.Previous, [], [])
        ]);

        // Act + Assert
        AssertError(await Update(Request()), SalaryDayOrderErrors.EffectiveDateIsTaken);
        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task UpdateAndDelete_MissingOrder_ReturnNotFound()
    {
        AssertError(await Update(Request()), SalaryDayOrderErrors.SalaryDayOrderNotFound);
        AssertError(await Delete(), SalaryDayOrderErrors.SalaryDayOrderNotFound);
        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Delete_UnpaidPeriod_RemovesTheOrder()
    {
        // Arrange
        SalaryDayOrder order = WithOrderForChange();

        // Act
        Result result = await Delete();

        // Assert
        Assert.True(result.IsSuccess);
        _repository.Verify(r => r.RemoveOrder(order));
        VerifySaved(Times.Once());
    }

    [Fact]
    public async Task Delete_PaidPeriod_ReturnsConflict()
    {
        // Arrange
        WithOrderForChange();
        WithPaidHeader();

        // Act + Assert
        AssertError(await Delete(), SalaryDayOrderErrors.SalaryDayOrderIsLocked(Now.Date, Now.Date));
        _repository.Verify(r => r.RemoveOrder(It.IsAny<SalaryDayOrder>()), Times.Never);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetOrdersAndGetOrder_ReturnTheOrderWithItsLock(bool paid)
    {
        // Arrange
        if (paid)
        {
            WithPaidHeader();
        }

        // Act
        Result<List<SalaryDayOrderResponse>> list =
            await new GetSalaryDayOrdersQueryHandler(_repository.Object, TimeProviderNow()).Handle(
                new GetSalaryDayOrdersQuery(), CancellationToken.None);
        Result<SalaryDayOrderResponse> one =
            await new GetSalaryDayOrderQueryHandler(_repository.Object, TimeProviderNow()).Handle(
                new GetSalaryDayOrderQuery(7), CancellationToken.None);

        // Assert
        SalaryDayOrderResponse row = Assert.Single(list.Value);
        Assert.Equal(("26.7", 5, 1, paid), (row.Number, row.SalaryDay, row.MonthKind, row.IsLocked));
        Assert.Equal([6, 7], row.OfficialNonWorkingWeekDayIds);
        Assert.Equal((7, paid), (one.Value.Id, one.Value.IsLocked));
    }

    [Fact]
    public async Task GetOrderAndPrint_Missing_ReturnNotFound()
    {
        AssertError(await new GetSalaryDayOrderQueryHandler(_repository.Object, TimeProviderNow()).Handle(
            new GetSalaryDayOrderQuery(99), CancellationToken.None), SalaryDayOrderErrors.SalaryDayOrderNotFound);
        AssertError(await new GetSalaryDayOrderPrintQueryHandler(_repository.Object).Handle(
            new GetSalaryDayOrderPrintQuery(99), CancellationToken.None), SalaryDayOrderErrors.SalaryDayOrderNotFound);
    }

    [Fact]
    public async Task GetPrint_ReturnsTheRepositoryData()
    {
        // Arrange
        var print = new SalaryDayOrderPrintResponse(7, "26.7", Now.Date, Now.Date, "o", "t", "s", 5, 1, [6, 7], []);
        _repository.Setup(r => r.GetPrint(7, It.IsAny<CancellationToken>())).ReturnsAsync(print);

        // Act + Assert
        Assert.Same(print, (await new GetSalaryDayOrderPrintQueryHandler(_repository.Object).Handle(
            new GetSalaryDayOrderPrintQuery(7), CancellationToken.None)).Value);
    }

    //issue-ის მაგალითი: ნოემბრის ხელფასი 5 დეკემბერს (შაბათი) ერიცხება და 4-ში გადაირიცხება
    [Fact]
    public async Task GetDates_November2026_AreTheIssuesExample()
    {
        Assert.Equal(new SalaryDatesResponse(Day(2026, 12, 5), Day(2026, 12, 4), "26.7"),
            (await Dates(Day(2026, 11, 1))).Value);
    }

    [Fact]
    public async Task GetDates_OfficialHoliday_IsSkipped()
    {
        // Arrange
        _repository.Setup(r => r.GetOfficialHolidays(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new HolidayData(Day(2026, 12, 4), false, null)]);

        // Act + Assert
        Assert.Equal(Day(2026, 12, 3), (await Dates(Day(2026, 11, 1))).Value.TransferDate);
    }

    [Fact]
    public async Task GetDates_NoOrderInForce_ReturnsNoDates()
    {
        Assert.Equal(new SalaryDatesResponse(null, null, null), (await Dates(Day(2026, 7, 1))).Value);
    }

    [Fact]
    public async Task GetDates_WithoutMonth_ReturnsTheError()
    {
        AssertError(await Dates(null), SalaryErrors.SalaryMonthIsRequired);
    }
}
