using System;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.GroupOrders;
using AppMimosiGe.Application.GroupOrders.Models;
using AppMimosiGe.Application.SalaryOrders;
using AppMimosiGe.Application.SalaryOrders.CreateSalaryOrder;
using AppMimosiGe.Application.SalaryOrders.DeleteSalaryOrder;
using AppMimosiGe.Application.SalaryOrders.Models;
using AppMimosiGe.Application.SalaryOrders.UpdateSalaryOrder;
using AppMimosiGeShared.Contracts.Errors;
using AppMimosiGeShared.Contracts.V1.Requests;
using AppMimosiGeShared.Contracts.V1.Responses;
using BackendCarcass.Application.Identity;
using MimosiGeCore.Domain.Models;
using Moq;
using SystemTools.Domain.Abstractions;
using SystemTools.SharedKernel;
using Xunit;

namespace AppMimosiGe.Application.Tests.SalaryOrders;

//AppMimosiGe#14. დღეს 10.12.2026-ია, მოსწავლის კონტრაქტის სასწავლო წელი 01.09.2026 – 31.08.2027, დარიცხვის რიცხვი 5
public sealed class TuitionOrderHandlersTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 14, 30, 0, TimeSpan.Zero);
    private readonly Mock<ICurrentUser> _currentUser = new();
    private readonly Mock<ISalaryOrdersRepository> _repository = new();

    private readonly StudentContract _studentContract = new()
    {
        ScId = 10,
        ContractNumber = "S10",
        StudentHumanId = 5,
        DesiredMonthlyPaymentDay = 20,
        DirtyNextPayDate = false,
        AcademicYear = new AcademicYear
        {
            AcademicYearName = "2026/27", StartDate = Day(2026, 9, 1), FinishDate = Day(2027, 9, 1)
        }
    };

    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private SalaryOrder? _addedOrder;

    public TuitionOrderHandlersTests()
    {
        _currentUser.Setup(u => u.Name).Returns("accountant");
        WithEmployee(false, null);
        _repository.Setup(r => r.GetStudentContractForChange(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_studentContract);
        WithStudentOrders();
        _repository.Setup(r => r.GetSalaryDay(It.IsAny<CancellationToken>())).ReturnsAsync(5);
        _repository.Setup(r => r.GetTuitionPaymentsForChange(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _repository.Setup(r => r.NextNumber(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int numberYear, CancellationToken _) => new OrderNumber(numberYear, 4));
        _repository.Setup(r => r.AddOrder(It.IsAny<SalaryOrder>())).Callback((SalaryOrder o) => _addedOrder = o);
    }

    private static DateTime Day(int year, int month, int day) => new(year, month, day, 0, 0, 0, DateTimeKind.Unspecified);

    private static TimeProvider TimeProviderNow()
    {
        var timeProvider = new Mock<TimeProvider>();
        timeProvider.Setup(t => t.GetUtcNow()).Returns(Now);
        timeProvider.Setup(t => t.LocalTimeZone).Returns(TimeZoneInfo.Utc);
        return timeProvider.Object;
    }

    private static SalaryOrderRequest Request(DateTime? orderDate = null, DateTime? endDate = null,
        decimal percent = 50m, int student = 10) =>
        new()
        {
            OrderType = (int)ESalaryOrderType.TuitionDeduction,
            OrderDate = orderDate ?? Day(2026, 12, 1),
            TeacherContractId = 1,
            StudentContractId = student,
            FundingPercent = percent,
            EndDate = endDate
        };

    private void WithEmployee(bool indEnt, DateTime? contractEndDate)
    {
        _repository.Setup(r => r.GetEmployee(1, It.IsAny<CancellationToken>())).ReturnsAsync(
            new SalaryOrderEmployeeResponse(1, "Alpha Ann / T1", true, indEnt, Day(2026, 9, 15), contractEndDate));
    }

    private void WithStudentOrders(params StudentTuitionOrder[] orders)
    {
        _repository.Setup(r => r.GetTuitionOrdersOfStudent(5, It.IsAny<CancellationToken>())).ReturnsAsync([.. orders]);
    }

    //შენახული ბრძანება 7, ემთხვევა Request()-ს; paid: მისით დათვლილი ხელფასი უკვე გაცემულია
    private SalaryOrder WithSavedOrder(bool paid = false, DateTime? endDate = null)
    {
        var order = new SalaryOrder
        {
            Id = 7,
            OrderType = ESalaryOrderType.TuitionDeduction,
            NumberYear = 26,
            Number = 7,
            IssueDate = Day(2026, 12, 1),
            OrderDate = Day(2026, 12, 1),
            TeacherContractId = 1,
            StudentContractId = 10,
            FundingPercent = 50m,
            EndDate = endDate,
            OrganizationName = "ორგანიზაცია",
            SignerTitle = "დირექტორი",
            SignerName = "ხელმომწერი",
            CreatedByUserName = "admin"
        };
        _repository.Setup(r => r.GetOrderForChange(7, It.IsAny<CancellationToken>())).ReturnsAsync(order);
        if (paid)
        {
            _repository.Setup(r => r.GetPaidHeaderOfOrder(7, Day(2026, 12, 10), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new SalaryHeaderDates(Day(2026, 12, 5), Day(2026, 12, 4)));
        }

        return order;
    }

    private Task<Result<int>> Create(SalaryOrderRequest request) =>
        new CreateSalaryOrderCommandHandler(_repository.Object, _unitOfWork.Object, _currentUser.Object,
            TimeProviderNow(), new GroupOrdersSettings()).Handle(new CreateSalaryOrderCommand(request),
            CancellationToken.None);

    private Task<Result> Update(SalaryOrderRequest request) =>
        new UpdateSalaryOrderCommandHandler(_repository.Object, _unitOfWork.Object, _currentUser.Object,
            TimeProviderNow()).Handle(new UpdateSalaryOrderCommand(7, request), CancellationToken.None);

    private Task<Result> Delete() =>
        new DeleteSalaryOrderCommandHandler(_repository.Object, _unitOfWork.Object, TimeProviderNow()).Handle(
            new DeleteSalaryOrderCommand(7), CancellationToken.None);

    private void VerifySaved(Times times)
    {
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), times);
    }

    private async Task AssertNotCreated(SalaryOrderRequest request, Error error)
    {
        Result<int> result = await Create(request);

        Assert.True(result.IsFailure);
        Assert.Equal(error.Code, result.Error.Code);
        Assert.Null(_addedOrder);
        Assert.Equal(20, _studentContract.DesiredMonthlyPaymentDay);
        VerifySaved(Times.Never());
    }

    private async Task AssertNotUpdated(SalaryOrderRequest request, Error error)
    {
        Result result = await Update(request);

        Assert.True(result.IsFailure);
        Assert.Equal(error.Code, result.Error.Code);
        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Create_StoresTheOrderAndSetsThePaymentDayOfTheStudent()
    {
        // Act
        Result<int> result = await Create(Request(endDate: Day(2027, 6, 30)));

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal((ESalaryOrderType.TuitionDeduction, Day(2026, 12, 1), 1, (int?)10, (decimal?)50m,
                (DateTime?)Day(2027, 6, 30)),
            (_addedOrder!.OrderType, _addedOrder.OrderDate, _addedOrder.TeacherContractId,
                _addedOrder.StudentContractId, _addedOrder.FundingPercent, _addedOrder.EndDate));
        Assert.Null(_addedOrder.GrossAmount);
        Assert.Equal(5, _studentContract.DesiredMonthlyPaymentDay);
        VerifySaved(Times.Once());
    }

    [Fact]
    public async Task Create_ForAnIndividualEntrepreneur_IsAllowed()
    {
        // Arrange
        WithEmployee(true, null);

        // Act + Assert
        Assert.True((await Create(Request())).IsSuccess);
    }

    [Fact]
    public async Task Create_WithoutASalaryDayOrder_IsAnError()
    {
        // Arrange
        _repository.Setup(r => r.GetSalaryDay(It.IsAny<CancellationToken>())).ReturnsAsync((int?)null);

        // Act + Assert
        await AssertNotCreated(Request(), SalaryOrderErrors.SalaryDayOrderIsRequired);
    }

    [Fact]
    public async Task Create_UnknownStudent_IsAnError()
    {
        await AssertNotCreated(Request(student: 99), SalaryOrderErrors.StudentNotFound);
    }

    [Fact]
    public async Task Create_OutsideTheEmployeeContract_IsAnError()
    {
        await AssertNotCreated(Request(Day(2026, 9, 14)), SalaryOrderErrors.TuitionDateBeforeEmployeeContract);
        WithEmployee(false, Day(2026, 11, 30));
        await AssertNotCreated(Request(), SalaryOrderErrors.TuitionDateAfterEmployeeContract);
    }

    //სასწავლო წლის ბოლო დღე 31 აგვისტოა
    [Fact]
    public async Task Create_OutsideTheAcademicYear_IsAnError()
    {
        Error error = SalaryOrderErrors.TuitionDatesOutsideAcademicYear(Now.Date, Now.Date);

        await AssertNotCreated(Request(Day(2027, 9, 1)), error);
        await AssertNotCreated(Request(endDate: Day(2027, 9, 1)), error);
        Assert.True((await Create(Request(endDate: Day(2027, 8, 31)))).IsSuccess);
    }

    [Fact]
    public async Task Create_WithAWrongEndDate_IsAnError()
    {
        await AssertNotCreated(Request(endDate: Day(2026, 11, 30)), SalaryOrderErrors.EndDateBeforeOrderDate);
        await AssertNotCreated(Request(endDate: Day(2026, 12, 10)), SalaryOrderErrors.EndDateMustBeInFuture);
        Assert.True((await Create(Request(endDate: Day(2026, 12, 11)))).IsSuccess);
    }

    //სხვა ბრძანება 31 იანვრამდე მოქმედებს
    [Fact]
    public async Task Create_OverlappingOrderOfTheStudent_IsAConflict()
    {
        // Arrange
        WithStudentOrders(new StudentTuitionOrder(3, "26.3", "Beta Bob / T2", Day(2026, 10, 1), Day(2027, 1, 31)));

        // Act + Assert
        await AssertNotCreated(Request(Day(2027, 1, 31)), SalaryOrderErrors.StudentHasTuitionOrder("", ""));
        Assert.True((await Create(Request(Day(2027, 2, 1)))).IsSuccess);
    }

    //სხვა ბრძანება 1 მარტს იწყება
    [Fact]
    public async Task Create_EndingBeforeTheNextOrderOfTheStudent_IsAllowed()
    {
        // Arrange
        WithStudentOrders(new StudentTuitionOrder(3, "26.3", "Beta Bob / T2", Day(2027, 3, 1), Day(2027, 8, 31)));

        // Act + Assert
        await AssertNotCreated(Request(endDate: Day(2027, 3, 1)), SalaryOrderErrors.StudentHasTuitionOrder("", ""));
        Assert.True((await Create(Request(endDate: Day(2027, 2, 28)))).IsSuccess);
    }

    //თანამშრომლის კონტრაქტის და სასწავლო წლის პირველი და ბოლო დღეებიც დასაშვებია
    [Theory]
    [InlineData(2026, 9, 1)]
    [InlineData(2027, 8, 31)]
    public async Task Create_OnTheBoundaryDays_IsAllowed(int year, int month, int day)
    {
        // Arrange
        DateTime orderDate = Day(year, month, day);
        _repository.Setup(r => r.GetEmployee(1, It.IsAny<CancellationToken>())).ReturnsAsync(
            new SalaryOrderEmployeeResponse(1, "Alpha Ann / T1", true, false, orderDate, orderDate));

        // Act + Assert
        Assert.True((await Create(Request(orderDate))).IsSuccess);
    }

    [Fact]
    public async Task Create_ForOneDay_IsAllowed()
    {
        Assert.True((await Create(Request(Day(2026, 12, 20), Day(2026, 12, 20)))).IsSuccess);
    }

    //საკუთარი თავი გადაფარვა არ არის; უცვლელი მოსწავლის გადახდის რიცხვი აღარ იცვლება
    [Fact]
    public async Task Update_ChangesTheFields()
    {
        // Arrange
        SalaryOrder order = WithSavedOrder();
        WithStudentOrders(new StudentTuitionOrder(7, "26.7", "Alpha Ann / T1", Day(2026, 12, 1), Day(2027, 8, 31)));

        // Act
        Result result = await Update(Request(Day(2026, 12, 5), percent: 70m));

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal((Day(2026, 12, 5), (decimal?)70m), (order.OrderDate, order.FundingPercent));
        Assert.Equal(20, _studentContract.DesiredMonthlyPaymentDay);
    }

    [Fact]
    public async Task Update_PaidOrder_ChangesOnlyTheEndDate()
    {
        // Arrange
        SalaryOrder order = WithSavedOrder(true);

        // Act + Assert
        await AssertNotUpdated(Request(endDate: Day(2027, 1, 31), percent: 70m),
            SalaryOrderErrors.OrderIsLocked(Now.Date, Now.Date));
        Assert.True((await Update(Request(endDate: Day(2027, 1, 31)))).IsSuccess);
        Assert.Equal(Day(2027, 1, 31), order.EndDate);
    }

    [Theory]
    [InlineData(2, 1, 10)]
    [InlineData(1, 2, 10)]
    [InlineData(1, 1, 11)]
    public async Task Update_PaidOrder_RefusesAnotherDateEmployeeOrStudent(int day, int employee, int student)
    {
        // Arrange
        WithSavedOrder(true);
        var request = new SalaryOrderRequest
        {
            OrderType = (int)ESalaryOrderType.TuitionDeduction,
            OrderDate = Day(2026, 12, day),
            TeacherContractId = employee,
            StudentContractId = student,
            FundingPercent = 50m
        };

        // Act + Assert
        await AssertNotUpdated(request, SalaryOrderErrors.OrderIsLocked(Now.Date, Now.Date));
    }

    [Fact]
    public async Task Update_PastEndDate_StaysOnlyIfUnchanged()
    {
        // Arrange
        WithSavedOrder(endDate: Day(2026, 12, 5));

        // Act + Assert
        await AssertNotUpdated(Request(endDate: Day(2026, 12, 6)), SalaryOrderErrors.EndDateMustBeInFuture);
        Assert.True((await Update(Request(endDate: Day(2026, 12, 5), percent: 60m))).IsSuccess);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Delete_RemovesItsPaymentsUnlessChecked(bool isChecked)
    {
        // Arrange
        SalaryOrder order = WithSavedOrder();
        var payment = new Payment { Id = 70, StudentContract = _studentContract, Checked = isChecked };
        _repository.Setup(r => r.GetTuitionPaymentsForChange(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync([payment]);

        // Act
        Result result = await Delete();

        // Assert
        Assert.Equal(!isChecked, result.IsSuccess);
        Times times = isChecked ? Times.Never() : Times.Once();
        _repository.Verify(r => r.RemovePayment(payment), times);
        _repository.Verify(r => r.RemoveOrder(order), times);
        Assert.Equal(!isChecked, _studentContract.DirtyNextPayDate);
        VerifySaved(times);
    }
}
