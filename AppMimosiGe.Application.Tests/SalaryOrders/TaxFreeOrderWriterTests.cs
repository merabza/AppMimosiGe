using System;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.SalaryOrders;
using AppMimosiGe.Application.SalaryOrders.Models;
using AppMimosiGeShared.Contracts.Errors;
using AppMimosiGeShared.Contracts.V1.Requests;
using AppMimosiGeShared.Contracts.V1.Responses;
using MimosiGeCore.Domain.Models;
using Moq;
using SystemTools.SharedKernel;
using Xunit;

namespace AppMimosiGe.Application.Tests.SalaryOrders;

//AppMimosiGe#17. კონტრაქტი 1: 15.09.2026 – 31.08.2027
public sealed class TaxFreeOrderWriterTests
{
    private const ESalaryOrderType Minimum = ESalaryOrderType.TaxFreeMinimum;
    private const ESalaryOrderType Cancellation = ESalaryOrderType.TaxFreeMinimumCancellation;
    private readonly Mock<ISalaryOrdersRepository> _repository = new();

    public TaxFreeOrderWriterTests()
    {
        WithEmployee(false);
        WithOrders();
    }

    private static DateTime Day(int year, int month, int day) => new(year, month, day, 0, 0, 0, DateTimeKind.Unspecified);

    private static SalaryOrder Order(ESalaryOrderType orderType, int id = 0) =>
        new()
        {
            Id = id,
            OrderType = orderType,
            OrganizationName = "ორგანიზაცია",
            SignerTitle = "დირექტორი",
            SignerName = "ხელმომწერი",
            CreatedByUserName = "accountant"
        };

    private void WithEmployee(bool indEnt)
    {
        _repository.Setup(r => r.GetEmployee(1, It.IsAny<CancellationToken>())).ReturnsAsync(
            new SalaryOrderEmployeeResponse(1, "Alpha Ann / T1", true, indEnt, Day(2026, 9, 15), Day(2027, 8, 31)));
    }

    private void WithOrders(params EmployeeTaxFreeOrder[] orders)
    {
        _repository.Setup(r => r.GetTaxFreeOrdersOfEmployee(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync([.. orders]);
    }

    private Task<Error?> Write(SalaryOrder order, DateTime orderDate, int employee = 1) =>
        SalaryOrderWriter.Write(_repository.Object, order,
            new SalaryOrderRequest
            {
                OrderType = (int)order.OrderType,
                OrderDate = orderDate.AddHours(5),
                TeacherContractId = employee,
                TaxFreeAmount = 6000m
            }, Day(2026, 12, 28), CancellationToken.None);

    [Fact]
    public async Task Minimum_IsWritten()
    {
        // Arrange
        SalaryOrder order = Order(Minimum);

        // Act
        Error? error = await Write(order, Day(2027, 1, 1));

        // Assert
        Assert.Null(error);
        Assert.Equal((Day(2027, 1, 1), 1, 6000m), (order.OrderDate, order.TeacherContractId, order.TaxFreeAmount));
    }

    [Fact]
    public async Task Cancellation_IsWrittenWithoutAnAmount()
    {
        // Arrange
        WithOrders(new EmployeeTaxFreeOrder(5, "27.5", Minimum, Day(2027, 1, 1)));
        SalaryOrder order = Order(Cancellation);

        // Act
        Error? error = await Write(order, Day(2027, 6, 1));

        // Assert
        Assert.Null(error);
        Assert.Equal((Day(2027, 6, 1), 1, null), (order.OrderDate, order.TeacherContractId, order.TaxFreeAmount));
    }

    //მინიმუმი არ ყოფილა, გვიან ამოქმედდა, ან უკვე გაუქმებულია
    [Fact]
    public async Task Cancellation_NeedsAMinimumInForce()
    {
        Error? none = await Write(Order(Cancellation), Day(2027, 6, 1));
        WithOrders(new EmployeeTaxFreeOrder(5, "27.5", Minimum, Day(2027, 7, 1)));
        Error? later = await Write(Order(Cancellation), Day(2027, 6, 1));
        WithOrders(new EmployeeTaxFreeOrder(6, "27.6", Cancellation, Day(2027, 3, 1)),
            new EmployeeTaxFreeOrder(5, "27.5", Minimum, Day(2027, 1, 1)));
        Error? cancelled = await Write(Order(Cancellation), Day(2027, 6, 1));

        string code = SalaryOrderErrors.TaxFreeMinimumNotFound.Code;
        Assert.Equal((code, code, code), (none?.Code, later?.Code, cancelled?.Code));
    }

    [Fact]
    public async Task OrderOfTheSameDate_IsRefusedUnlessItIsTheSameOrder()
    {
        // Arrange
        WithOrders(new EmployeeTaxFreeOrder(5, "27.5", Minimum, Day(2027, 1, 1)));

        // Act
        Error? other = await Write(Order(Minimum), Day(2027, 1, 1));
        Error? same = await Write(Order(Minimum, 5), Day(2027, 1, 1));

        // Assert
        Assert.Equal(SalaryOrderErrors.TaxFreeOrderOfSameDate("27.5"), other);
        Assert.Null(same);
    }

    [Fact]
    public async Task Employee_MustExistAndNotBeAnIndividualEntrepreneur()
    {
        Error? missing = await Write(Order(Minimum), Day(2027, 1, 1), 2);
        WithEmployee(true);
        Error? entrepreneur = await Write(Order(Minimum), Day(2027, 1, 1));

        Assert.Equal(SalaryOrderErrors.EmployeeNotFound, missing);
        Assert.Equal(SalaryOrderErrors.TaxFreeEmployeeIsIndividualEntrepreneur, entrepreneur);
    }

    [Fact]
    public async Task OrderDate_MustBeInTheContractPeriod()
    {
        Assert.Equal(SalaryOrderErrors.TuitionDateBeforeEmployeeContract,
            await Write(Order(Minimum), Day(2026, 9, 14)));
        Assert.Equal(SalaryOrderErrors.TuitionDateAfterEmployeeContract, await Write(Order(Minimum), Day(2027, 9, 1)));
    }
}
