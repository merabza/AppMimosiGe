using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.GroupOrders;
using AppMimosiGe.Application.GroupOrders.Models;
using AppMimosiGe.Application.SalaryOrders;
using AppMimosiGe.Application.SalaryOrders.CreateSalaryOrder;
using AppMimosiGe.Application.SalaryOrders.DeleteSalaryOrder;
using AppMimosiGe.Application.SalaryOrders.GetSalaryOrder;
using AppMimosiGe.Application.SalaryOrders.GetSalaryOrderFormLookups;
using AppMimosiGe.Application.SalaryOrders.GetSalaryOrderPrint;
using AppMimosiGe.Application.SalaryOrders.GetSalaryOrders;
using AppMimosiGe.Application.SalaryOrders.Models;
using AppMimosiGe.Application.SalaryOrders.UpdateSalaryOrder;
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

namespace AppMimosiGe.Application.Tests.SalaryOrders;

//თანამშრომელი 1 საპენსიოში ჩართულია, კონტრაქტი 01.09.2026-იდანაა; დღეს 10.12.2026-ია
public sealed class SalaryOrderHandlersTests
{
    private const int Employee = 1;
    private const int SalaryType = 8;

    private static readonly DateTimeOffset Now = new(2026, 12, 10, 14, 30, 0, TimeSpan.Zero);

    private readonly Mock<ICurrentUser> _currentUser = new();
    private readonly Mock<ISalaryOrdersRepository> _repository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private SalaryOrder? _addedOrder;

    public SalaryOrderHandlersTests()
    {
        _currentUser.Setup(u => u.Name).Returns("accountant");
        WithEmployee(new SalaryOrderEmployeeResponse(Employee, "Alpha Ann / T1", true, false, Day(2026, 9, 1), null));
        _repository.Setup(r => r.IsSalaryType(SalaryType, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _repository.Setup(r => r.NextNumber(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int numberYear, CancellationToken _) => new OrderNumber(numberYear, 4));
        _repository.Setup(r => r.AddOrder(It.IsAny<SalaryOrder>())).Callback((SalaryOrder o) => _addedOrder = o);
    }

    private static DateTime Day(int year, int month, int day) => new(year, month, day, 0, 0, 0, DateTimeKind.Unspecified);

    private static TimeProvider TimeProviderAt(DateTimeOffset now)
    {
        var timeProvider = new Mock<TimeProvider>();
        timeProvider.Setup(t => t.GetUtcNow()).Returns(now);
        timeProvider.Setup(t => t.LocalTimeZone).Returns(TimeZoneInfo.Utc);
        return timeProvider.Object;
    }

    private static SalaryOrderRequest AssignmentRequest(DateTime? orderDate = null, decimal grossAmount = 1250m,
        int employee = Employee, int salaryType = SalaryType, int[]? weekDayIds = null) =>
        new()
        {
            OrderType = (int)ESalaryOrderType.Assignment,
            OrderDate = orderDate ?? Day(2026, 12, 1),
            TeacherContractId = employee,
            SalaryPartTypeId = salaryType,
            GrossAmount = grossAmount,
            WorkingWeekDayIds = weekDayIds ?? [1, 2, 3, 4, 5]
        };

    private static SalaryOrderRequest RemovalRequest(int assignmentId = 7, DateTime? orderDate = null) =>
        new()
        {
            OrderType = (int)ESalaryOrderType.Removal,
            OrderDate = orderDate ?? Day(2027, 1, 1),
            AssignmentOrderId = assignmentId
        };

    private static SalaryOrder Order(int id, ESalaryOrderType orderType, DateTime orderDate) =>
        new()
        {
            Id = id,
            OrderType = orderType,
            NumberYear = 26,
            Number = id,
            IssueDate = Day(2026, 12, 1),
            OrderDate = orderDate,
            TeacherContractId = Employee,
            OrganizationName = "ორგანიზაცია",
            SignerTitle = "დირექტორი",
            SignerName = "ხელმომწერი",
            CreatedByUserName = "admin"
        };

    private static SalaryOrder Assignment(int id = 7) => Order(id, ESalaryOrderType.Assignment, Day(2026, 12, 1));

    private static void AssertError(Result result, Error error)
    {
        Assert.True(result.IsFailure);
        Assert.Equal(error.Code, result.Error.Code);
    }

    private void WithEmployee(SalaryOrderEmployeeResponse employee)
    {
        _repository.Setup(r => r.GetEmployee(employee.Id, It.IsAny<CancellationToken>())).ReturnsAsync(employee);
    }

    private SalaryOrder WithOrder(SalaryOrder order)
    {
        _repository.Setup(r => r.GetOrderForChange(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync(order);
        return order;
    }

    private void WithPaidHeader(int orderId)
    {
        _repository.Setup(r => r.GetPaidHeaderOfOrder(orderId, Day(2026, 12, 10), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SalaryHeaderDates(Day(2026, 12, 5), Day(2026, 12, 4)));
    }

    private void VerifySaved(Times times)
    {
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), times);
    }

    private void VerifyNothingAdded()
    {
        _repository.Verify(r => r.AddOrder(It.IsAny<SalaryOrder>()), Times.Never);
        _repository.Verify(r => r.NextNumber(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        VerifySaved(Times.Never());
    }

    private Task<Result<int>> Create(SalaryOrderRequest request)
    {
        return new CreateSalaryOrderCommandHandler(_repository.Object, _unitOfWork.Object, _currentUser.Object,
            TimeProviderAt(Now), new GroupOrdersSettings()).Handle(new CreateSalaryOrderCommand(request),
            CancellationToken.None);
    }

    private Task<Result> Update(int orderId, SalaryOrderRequest request)
    {
        return new UpdateSalaryOrderCommandHandler(_repository.Object, _unitOfWork.Object, _currentUser.Object,
            TimeProviderAt(Now)).Handle(new UpdateSalaryOrderCommand(orderId, request), CancellationToken.None);
    }

    private Task<Result> Delete(int orderId)
    {
        return new DeleteSalaryOrderCommandHandler(_repository.Object, _unitOfWork.Object, TimeProviderAt(Now))
            .Handle(new DeleteSalaryOrderCommand(orderId), CancellationToken.None);
    }

    // --- შექმნა ---

    //D226: ნომრის წელი გამოცემის წელია, ორგანიზაცია და ხელმომწერი კონფიგურაციიდან; D225: N = 1000
    [Fact]
    public async Task Create_Assignment_IsIssuedWithTheComputedAmounts()
    {
        // Act
        Result<int> result = await Create(AssignmentRequest());

        // Assert
        Assert.True(result.IsSuccess);
        SalaryOrder order = Assert.IsType<SalaryOrder>(_addedOrder);
        Assert.Equal((ESalaryOrderType.Assignment, 26, 4, Day(2026, 12, 10), Day(2026, 12, 1)),
            (order.OrderType, order.NumberYear, order.Number, order.IssueDate, order.OrderDate));
        Assert.Equal((Employee, (int?)SalaryType, (int?)null),
            (order.TeacherContractId, order.SalaryPartTypeId, order.AssignmentOrderId));
        Assert.Equal(((decimal?)1250m, (decimal?)25m, (decimal?)245m, (decimal?)980m),
            (order.GrossAmount, order.Pension2, order.IncomeTax, order.NetAmount));
        Assert.Equal([1, 2, 3, 4, 5], order.SalaryOrderWeekDays.Select(d => d.WeekDayId));
        var settings = new GroupOrdersSettings();
        Assert.Equal((settings.OrganizationName, settings.SignerTitle, settings.SignerName),
            (order.OrganizationName, order.SignerTitle, order.SignerName));
        Assert.Equal(("accountant", Now.DateTime), (order.CreatedByUserName, order.CreatedAt));
        _repository.Verify(r => r.NextNumber(26, It.IsAny<CancellationToken>()), Times.Once);
        VerifySaved(Times.Once());
    }

    [Fact]
    public async Task Create_AssignmentWithoutPensionScheme_HasNoPension()
    {
        // Arrange
        WithEmployee(new SalaryOrderEmployeeResponse(Employee, "Alpha Ann / T1", false, false, Day(2026, 9, 1), null));

        // Act
        await Create(AssignmentRequest());

        // Assert
        SalaryOrder order = Assert.IsType<SalaryOrder>(_addedOrder);
        Assert.Equal(((decimal?)1250m, (decimal?)0m, (decimal?)250m, (decimal?)1000m),
            (order.GrossAmount, order.Pension2, order.IncomeTax, order.NetAmount));
    }

    [Fact]
    public async Task Create_AssignmentOfAnUnknownEmployee_IsAnError()
    {
        // Act
        Result<int> result = await Create(AssignmentRequest(employee: 99));

        // Assert
        AssertError(result, SalaryOrderErrors.EmployeeNotFound);
        VerifyNothingAdded();
    }

    [Fact]
    public async Task Create_AssignmentOfAnIndividualEntrepreneur_IsAnError()
    {
        // Arrange
        WithEmployee(new SalaryOrderEmployeeResponse(Employee, "Alpha Ann / T1", true, true, Day(2026, 9, 1), null));

        // Act
        Result<int> result = await Create(AssignmentRequest());

        // Assert
        AssertError(result, SalaryOrderErrors.EmployeeIsIndividualEntrepreneur);
        VerifyNothingAdded();
    }

    [Fact]
    public async Task Create_AssignmentBeforeTheContract_IsAnError()
    {
        // Act
        Result<int> result = await Create(AssignmentRequest(Day(2026, 8, 31)));

        // Assert
        AssertError(result, SalaryOrderErrors.OrderDateBeforeContract);
        VerifyNothingAdded();
    }

    [Fact]
    public async Task Create_AssignmentOnTheFirstDayOfTheContract_IsAllowed()
    {
        // Act
        Result<int> result = await Create(AssignmentRequest(Day(2026, 9, 1)));

        // Assert
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Create_AssignmentAfterTheContractEnd_IsAnError()
    {
        // Arrange
        WithEmployee(new SalaryOrderEmployeeResponse(Employee, "Alpha Ann / T1", true, false, Day(2026, 9, 1),
            Day(2026, 11, 30)));

        // Act
        Result<int> result = await Create(AssignmentRequest());

        // Assert
        AssertError(result, SalaryOrderErrors.OrderDateAfterContractEnd);
        VerifyNothingAdded();
    }

    [Fact]
    public async Task Create_AssignmentOnTheContractEnd_IsAllowed()
    {
        // Arrange
        WithEmployee(new SalaryOrderEmployeeResponse(Employee, "Alpha Ann / T1", true, false, Day(2026, 9, 1),
            Day(2026, 12, 1)));

        // Act
        Result<int> result = await Create(AssignmentRequest());

        // Assert
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Create_AssignmentWithAnInvalidSalaryType_IsAnError()
    {
        // Act
        Result<int> result = await Create(AssignmentRequest(salaryType: 1));

        // Assert
        AssertError(result, SalaryOrderErrors.SalaryTypeIsInvalid);
        VerifyNothingAdded();
    }

    //D225: N = 987.2 → უწყისი 988-ს გადაიხდიდა, ამიტომ ფორმამ 1235 უნდა გამოგზავნოს
    [Fact]
    public async Task Create_AssignmentOffTheGrid_NamesTheRoundedAmount()
    {
        // Act
        Result<int> result = await Create(AssignmentRequest(grossAmount: 1234m));

        // Assert
        AssertError(result, SalaryOrderErrors.GrossAmountIsNotRounded(0m));
        Assert.Contains("1235.00", result.Error.Description, StringComparison.Ordinal);
        VerifyNothingAdded();
    }

    [Fact]
    public async Task Create_Removal_TakesTheEmployeeFromTheAssignment()
    {
        // Arrange
        SalaryOrder assignment = WithOrder(Assignment());

        // Act
        Result<int> result = await Create(RemovalRequest());

        // Assert
        Assert.True(result.IsSuccess);
        SalaryOrder order = Assert.IsType<SalaryOrder>(_addedOrder);
        Assert.Equal((ESalaryOrderType.Removal, Day(2027, 1, 1), (int?)7, Employee),
            (order.OrderType, order.OrderDate, order.AssignmentOrderId, order.TeacherContractId));
        Assert.Same(assignment, order.AssignmentOrder);
        Assert.Equal(((int?)null, (decimal?)null, (decimal?)null, (decimal?)null, (decimal?)null),
            (order.SalaryPartTypeId, order.GrossAmount, order.Pension2, order.IncomeTax, order.NetAmount));
        Assert.Empty(order.SalaryOrderWeekDays);
        VerifySaved(Times.Once());
    }

    [Fact]
    public async Task Create_RemovalOfAnUnknownOrder_IsAnError()
    {
        // Act
        Result<int> result = await Create(RemovalRequest(99));

        // Assert
        AssertError(result, SalaryOrderErrors.AssignmentNotFound);
        VerifyNothingAdded();
    }

    [Fact]
    public async Task Create_RemovalOfARemoval_IsAnError()
    {
        // Arrange
        WithOrder(Order(8, ESalaryOrderType.Removal, Day(2026, 12, 20)));

        // Act
        Result<int> result = await Create(RemovalRequest(8));

        // Assert
        AssertError(result, SalaryOrderErrors.AssignmentNotFound);
        VerifyNothingAdded();
    }

    [Fact]
    public async Task Create_SecondRemovalOfAnAssignment_IsAConflict()
    {
        // Arrange
        SalaryOrder assignment = WithOrder(Assignment());
        assignment.RemovalOrder = Order(9, ESalaryOrderType.Removal, Day(2026, 12, 20));

        // Act
        Result<int> result = await Create(RemovalRequest());

        // Assert
        AssertError(result, SalaryOrderErrors.AssignmentAlreadyRemoved);
        VerifyNothingAdded();
    }

    [Fact]
    public async Task Create_RemovalOnTheAssignmentDate_IsAnError()
    {
        // Arrange
        WithOrder(Assignment());

        // Act
        Result<int> result = await Create(RemovalRequest(orderDate: Day(2026, 12, 1)));

        // Assert
        AssertError(result, SalaryOrderErrors.RemovalDateMustBeAfterAssignmentDate);
        VerifyNothingAdded();
    }

    [Fact]
    public async Task Create_NumberTakenConcurrently_ReturnsConflict()
    {
        // Arrange
        _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DbUpdateConcurrencyException("LastNumber changed"));

        // Act
        Result<int> result = await Create(AssignmentRequest());

        // Assert
        AssertError(result, SalaryOrderErrors.OrderSavedConcurrently);
    }

    // --- შეცვლა ---

    [Fact]
    public async Task Update_UnknownOrder_IsNotFound()
    {
        // Act
        Result result = await Update(99, AssignmentRequest());

        // Assert
        AssertError(result, SalaryOrderErrors.SalaryOrderNotFound);
        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Update_AnotherOrderType_IsAnError()
    {
        // Arrange
        WithOrder(Assignment());

        // Act
        Result result = await Update(7, RemovalRequest(5));

        // Assert
        AssertError(result, SalaryOrderErrors.OrderTypeCannotChange);
        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Update_RemovedAssignment_IsAConflict()
    {
        // Arrange
        SalaryOrder assignment = WithOrder(Assignment());
        assignment.RemovalOrder = Order(9, ESalaryOrderType.Removal, Day(2026, 12, 20));

        // Act
        Result result = await Update(7, AssignmentRequest());

        // Assert
        AssertError(result, SalaryOrderErrors.AssignmentHasRemoval);
        VerifySaved(Times.Never());
    }

    //D230: ბრძანებით დათვლილი უწყისი 04.12.2026-ს გაიცა, დღეს 10.12.2026-ია
    [Fact]
    public async Task Update_OrderOfAPaidStatement_IsLocked()
    {
        // Arrange
        SalaryOrder order = WithOrder(Assignment());
        order.GrossAmount = 1000m;
        WithPaidHeader(7);

        // Act
        Result result = await Update(7, AssignmentRequest());

        // Assert
        AssertError(result, SalaryOrderErrors.OrderIsLocked(Day(2026, 12, 5), Day(2026, 12, 4)));
        Assert.Contains("05.12.2026", result.Error.Description, StringComparison.Ordinal);
        Assert.Contains("04.12.2026", result.Error.Description, StringComparison.Ordinal);
        Assert.Equal(1000m, order.GrossAmount);
        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Update_Assignment_WritesTheFieldsAndKeepsTheNumber()
    {
        // Arrange
        SalaryOrder order = WithOrder(Assignment());

        // Act
        Result result = await Update(7, AssignmentRequest(Day(2026, 12, 2), 2500m));

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal((Day(2026, 12, 2), (decimal?)2500m, (decimal?)1960m), (order.OrderDate, order.GrossAmount,
            order.NetAmount));
        Assert.Equal((26, 7), (order.NumberYear, order.Number));
        Assert.Equal(("accountant", (DateTime?)Now.DateTime), (order.ChangedByUserName, order.ChangedAt));
        _repository.Verify(r => r.GetPaidHeaderOfOrder(7, Day(2026, 12, 10), It.IsAny<CancellationToken>()),
            Times.Once);
        _repository.Verify(r => r.NextNumber(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        VerifySaved(Times.Once());
    }

    //AppMimosiGe#16: დარჩენილი დღის ჩანაწერი იგივეა, ორშაბათი იშლება, შაბათი ემატება
    [Fact]
    public async Task Update_Assignment_ChangesOnlyTheDifferentWeekDays()
    {
        // Arrange
        SalaryOrder order = WithOrder(Assignment());
        var tuesday = new SalaryOrderWeekDay { SalaryOrderId = 7, WeekDayId = 2 };
        order.SalaryOrderWeekDays.Add(new SalaryOrderWeekDay { SalaryOrderId = 7, WeekDayId = 1 });
        order.SalaryOrderWeekDays.Add(tuesday);

        // Act
        Result result = await Update(7, AssignmentRequest(weekDayIds: [2, 6]));

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal([2, 6], order.SalaryOrderWeekDays.Select(d => d.WeekDayId));
        Assert.Same(tuesday, order.SalaryOrderWeekDays.First());
    }

    //შეცვლისას დანიშვნის მოხსნა თავად ეს ბრძანებაა
    [Fact]
    public async Task Update_Removal_KeepsItsOwnAssignment()
    {
        // Arrange
        SalaryOrder assignment = WithOrder(Assignment());
        SalaryOrder removal = WithOrder(Order(9, ESalaryOrderType.Removal, Day(2027, 1, 1)));
        assignment.RemovalOrder = removal;
        removal.AssignmentOrderId = 7;

        // Act
        Result result = await Update(9, RemovalRequest(orderDate: Day(2027, 2, 1)));

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(Day(2027, 2, 1), removal.OrderDate);
        VerifySaved(Times.Once());
    }

    // --- წაშლა ---

    [Fact]
    public async Task Delete_UnknownOrder_IsNotFound()
    {
        // Act
        Result result = await Delete(99);

        // Assert
        AssertError(result, SalaryOrderErrors.SalaryOrderNotFound);
        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Delete_RemovedAssignment_IsAConflict()
    {
        // Arrange
        SalaryOrder assignment = WithOrder(Assignment());
        assignment.RemovalOrder = Order(9, ESalaryOrderType.Removal, Day(2026, 12, 20));

        // Act
        Result result = await Delete(7);

        // Assert
        AssertError(result, SalaryOrderErrors.AssignmentHasRemoval);
        _repository.Verify(r => r.RemoveOrder(It.IsAny<SalaryOrder>()), Times.Never);
    }

    [Fact]
    public async Task Delete_OrderOfAPaidStatement_IsLocked()
    {
        // Arrange
        WithOrder(Assignment());
        WithPaidHeader(7);

        // Act
        Result result = await Delete(7);

        // Assert
        AssertError(result, SalaryOrderErrors.OrderIsLocked(Day(2026, 12, 5), Day(2026, 12, 4)));
        _repository.Verify(r => r.RemoveOrder(It.IsAny<SalaryOrder>()), Times.Never);
        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Delete_RemovesTheOrderWithItsParts()
    {
        // Arrange
        SalaryOrder order = WithOrder(Assignment());
        var parts = new List<SalaryPart>
        {
            new() { SpId = 1, ShId = 5, TeacherContractId = Employee, SalaryOrderId = 7 },
            new() { SpId = 2, ShId = 6, TeacherContractId = Employee, SalaryOrderId = 7 }
        };
        order.SalaryParts = parts;

        // Act
        Result result = await Delete(7);

        // Assert
        Assert.True(result.IsSuccess);
        _repository.Verify(r => r.RemovePart(parts[0]), Times.Once);
        _repository.Verify(r => r.RemovePart(parts[1]), Times.Once);
        _repository.Verify(r => r.RemoveOrder(order), Times.Once);
        VerifySaved(Times.Once());
    }

    // --- მოთხოვნები ---

    [Fact]
    public async Task GetOrders_PassesToday()
    {
        // Arrange
        List<SalaryOrderRowResponse> rows = [];
        _repository.Setup(r => r.GetOrders(Day(2026, 12, 10), It.IsAny<CancellationToken>())).ReturnsAsync(rows);

        // Act
        Result<List<SalaryOrderRowResponse>> result =
            await new GetSalaryOrdersQueryHandler(_repository.Object, TimeProviderAt(Now)).Handle(
                new GetSalaryOrdersQuery(), CancellationToken.None);

        // Assert
        Assert.Same(rows, result.Value);
    }

    [Fact]
    public async Task GetOrder_Found_ReturnsIt()
    {
        // Arrange
        var order = new SalaryOrderResponse(7, 1, "26.7", Day(2026, 12, 1), Day(2026, 12, 1), Employee, null,
            SalaryType, 1250m, 25m, 245m, 980m, [1, 2], null, false);
        _repository.Setup(r => r.GetOrder(7, Day(2026, 12, 10), It.IsAny<CancellationToken>())).ReturnsAsync(order);

        // Act
        Result<SalaryOrderResponse> result =
            await new GetSalaryOrderQueryHandler(_repository.Object, TimeProviderAt(Now)).Handle(
                new GetSalaryOrderQuery(7), CancellationToken.None);

        // Assert
        Assert.Same(order, result.Value);
    }

    [Fact]
    public async Task GetOrder_Missing_IsNotFound()
    {
        // Act
        Result<SalaryOrderResponse> result =
            await new GetSalaryOrderQueryHandler(_repository.Object, TimeProviderAt(Now)).Handle(
                new GetSalaryOrderQuery(7), CancellationToken.None);

        // Assert
        AssertError(result, SalaryOrderErrors.SalaryOrderNotFound);
    }

    [Fact]
    public async Task GetFormLookups_CombinesEmployeesSalaryTypesAndAssignments()
    {
        // Arrange
        List<SalaryOrderEmployeeResponse> employees = [];
        List<LookupItemResponse> types = [];
        List<SalaryOrderAssignmentLookupResponse> assignments = [];
        List<SalaryOrderStudentResponse> students = [];
        _repository.Setup(r => r.GetStudents(It.IsAny<CancellationToken>())).ReturnsAsync(students);
        _repository.Setup(r => r.GetEmployees(It.IsAny<CancellationToken>())).ReturnsAsync(employees);
        _repository.Setup(r => r.GetSalaryTypes(It.IsAny<CancellationToken>())).ReturnsAsync(types);
        _repository.Setup(r => r.GetAssignments(It.IsAny<CancellationToken>())).ReturnsAsync(assignments);

        // Act
        Result<SalaryOrderFormLookupsResponse> result =
            await new GetSalaryOrderFormLookupsQueryHandler(_repository.Object).Handle(
                new GetSalaryOrderFormLookupsQuery(), CancellationToken.None);

        // Assert
        Assert.Same(employees, result.Value.Employees);
        Assert.Same(types, result.Value.SalaryTypes);
        Assert.Same(assignments, result.Value.Assignments);
        Assert.Same(students, result.Value.Students);
    }

    [Fact]
    public async Task GetPrint_Found_ReturnsIt()
    {
        // Arrange
        var print = new SalaryOrderPrintResponse(7, 1, "26.7", Day(2026, 12, 1), Day(2026, 12, 1), "ორგანიზაცია",
            "დირექტორი", "ხელმომწერი", "Ann Alpha", "T1", "ხელფასი", 1250m, 25m, 245m, 980m, [1, 2], null, null, null);
        _repository.Setup(r => r.GetPrint(7, It.IsAny<CancellationToken>())).ReturnsAsync(print);

        // Act
        Result<SalaryOrderPrintResponse> result =
            await new GetSalaryOrderPrintQueryHandler(_repository.Object).Handle(new GetSalaryOrderPrintQuery(7),
                CancellationToken.None);

        // Assert
        Assert.Same(print, result.Value);
    }

    [Fact]
    public async Task GetPrint_Missing_IsNotFound()
    {
        // Act
        Result<SalaryOrderPrintResponse> result =
            await new GetSalaryOrderPrintQueryHandler(_repository.Object).Handle(new GetSalaryOrderPrintQuery(7),
                CancellationToken.None);

        // Assert
        AssertError(result, SalaryOrderErrors.SalaryOrderNotFound);
    }
}
