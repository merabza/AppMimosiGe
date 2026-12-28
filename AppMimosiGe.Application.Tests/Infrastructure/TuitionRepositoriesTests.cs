using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AppMimosiGe.Application.Salary.Models;
using AppMimosiGe.Application.SalaryOrders.Models;
using AppMimosiGe.Infrastructure.Repositories;
using AppMimosiGeShared.Contracts.V1.Responses;
using Microsoft.EntityFrameworkCore;
using MimosiGeCore.Domain.Models;
using MimosiGeDbPart.Db;
using Xunit;

namespace AppMimosiGe.Application.Tests.Infrastructure;

//AppMimosiGe#14. მოსწავლე 2-ის კონტრაქტები 10 (2025/26) და 11 (2026/27), მოსწავლე 3-ის 12 (2026/27). ბრძანებები: 1
//(კონტრაქტი 11, 01.12.2026-იდან წლის ბოლომდე) და 2 (კონტრაქტი 12, 01.10.2026 – 31.12.2026). უწყისი 1: 05.12.2026
public sealed class TuitionRepositoriesTests : IDisposable
{
    private readonly MimosiGeDbContext _context;
    private readonly SalaryOrdersRepository _orders;
    private readonly SalaryRepository _salary;

    public TuitionRepositoriesTests()
    {
        DbContextOptions<MimosiGeDbContext> options = new DbContextOptionsBuilder<MimosiGeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        _context = new MimosiGeDbContext(options, true);
        Seed();
        //carcass SaveChangesAsync needs a domain events dispatcher the design-time constructor does not set,
        //so test data is saved synchronously
        _context.SaveChanges();
        _context.ChangeTracker.Clear();
        _orders = new SalaryOrdersRepository(_context);
        _salary = new SalaryRepository(_context);
    }

    public void Dispose()
    {
        _context.Dispose();
    }

    private static DateTime Day(int year, int month, int day) => new(year, month, day, 0, 0, 0, DateTimeKind.Unspecified);

    private void Seed()
    {
        _context.Humans.AddRange(new Human { HumId = 1, LastName = "Alpha", FirstName = "Ann", PersonalId = "01000000001" },
            new Human { HumId = 2, LastName = "Gamma", FirstName = "Gia", PersonalId = "01000000002" },
            new Human { HumId = 3, LastName = "Delta", FirstName = "Dea", PersonalId = "01000000003" });
        _context.RsCountries.Add(new RsCountry { Id = 1, Code = "268", CountryName = "Georgia" });
        _context.TeacherContracts.Add(new TeacherContract
        {
            Id = 1,
            ContractNumber = "T1",
            ContractDate = Day(2025, 9, 1),
            TeacherHumanId = 1,
            RsCountryId = 1
        });
        _context.AcademicYears.AddRange(Year(1, "2025/26", 2025), Year(2, "2026/27", 2026));
        _context.StudentContracts.AddRange(Contract(10, 2, 1), Contract(11, 2, 2), Contract(12, 3, 2));
        _context.SalaryOrders.AddRange(Order(1, 11, Day(2026, 12, 1), null),
            Order(2, 12, Day(2026, 10, 1), Day(2026, 12, 31)));
        _context.SalaryHeaders.Add(new SalaryHeader
        {
            ShId = 1,
            ShSalaryMonth = Day(2026, 11, 1),
            ShChargeDate = Day(2026, 12, 5),
            ShTransferDate = Day(2026, 12, 4)
        });
        _context.SalaryHeaderOrders.Add(new SalaryHeaderOrder { ShId = 1, SalaryOrderId = 1 });
        _context.Payments.AddRange(Payment(1, 11, Day(2026, 12, 5), 7, 1), Payment(2, 12, Day(2026, 12, 5), 7, null),
            Payment(3, 12, Day(2026, 12, 5), 1, null), Payment(4, 12, Day(2026, 12, 6), 7, null),
            Payment(5, 11, Day(2027, 1, 5), 7, null), Payment(6, 12, Day(2026, 11, 20), 7, 1));
    }

    private void AddAndSave(params object[] entities)
    {
        _context.AddRange(entities);
        _context.SaveChanges();
        _context.ChangeTracker.Clear();
    }

    private static AcademicYear Year(int id, string name, int year) =>
        new() { AyId = id, AcademicYearName = name, StartDate = Day(year, 9, 1), FinishDate = Day(year + 1, 9, 1) };

    private static StudentContract Contract(int id, int humanId, int yearId) =>
        new()
        {
            ScId = id,
            ContractNumber = $"S{id}",
            StudentHumanId = humanId,
            PayerHumanId = humanId,
            AcademicYearId = yearId
        };

    private static Payment Payment(int id, int contractId, DateTime payDate, int bankAccountId, int? headerId) =>
        new()
        {
            Id = id,
            StudentContractId = contractId,
            PayDate = payDate,
            Amount = 10m,
            BankAccountId = bankAccountId,
            SalaryHeaderId = headerId
        };

    private static SalaryOrder Order(int id, int studentContractId, DateTime orderDate, DateTime? endDate) =>
        new()
        {
            Id = id,
            OrderType = ESalaryOrderType.TuitionDeduction,
            NumberYear = 26,
            Number = id,
            IssueDate = orderDate,
            OrderDate = orderDate,
            TeacherContractId = 1,
            StudentContractId = studentContractId,
            FundingPercent = 50m,
            EndDate = endDate,
            OrganizationName = "ორგანიზაცია",
            SignerTitle = "დირექტორი",
            SignerName = "ხელმომწერი",
            CreatedByUserName = "accountant"
        };

    //ბრძანება პირველი და ბოლო დღის ჩათვლით მოქმედებს; დასრულების თარიღის გარეშე სასწავლო წლის ბოლო დღემდე
    [Theory]
    [InlineData(2026, 9, 30, new int[0])]
    [InlineData(2026, 10, 1, new[] { 2 })]
    [InlineData(2026, 12, 31, new[] { 1, 2 })]
    [InlineData(2027, 1, 1, new[] { 1 })]
    [InlineData(2027, 8, 31, new[] { 1 })]
    [InlineData(2027, 9, 1, new int[0])]
    public async Task GetTuitionOrders_AreThoseActiveOnTheChargeDate(int year, int month, int day, int[] expected)
    {
        List<TuitionOrderData> orders = await _salary.GetTuitionOrders(Day(year, month, day));

        Assert.Equal(expected, orders.Select(o => o.OrderId));
    }

    [Fact]
    public async Task GetTuitionOrders_ReturnsTheStudent()
    {
        TuitionOrderData order = Assert.Single(await _salary.GetTuitionOrders(Day(2027, 1, 5)));

        Assert.Equal(new TuitionOrderData(1, "26.1", 1, 11, 2, "Gamma Gia / S11", 50m), order);
    }

    //უწყისის ყველა გადახდა (6 სხვა თარიღითაც) და იმავე დღის ხელით შეყვანილი „ხელფასიდან“ (2)
    [Fact]
    public async Task GetSalaryPaymentsForChange_AreThoseOfTheStatementAndTheManualOnesOfTheDay()
    {
        // Act
        List<Payment> payments = await _salary.GetSalaryPaymentsForChange(1, Day(2026, 12, 5), [11, 12]);

        // Assert
        Assert.Equal([1, 2, 6], payments.Select(p => p.Id));
        Assert.Equal("Gamma", payments[0].StudentContract.StudentHuman.LastName);
        Assert.Equal(EntityState.Unchanged, _context.Entry(payments[0]).State);
    }

    [Fact]
    public async Task GetLaterSalaryPaymentIds_AreAfterTheChargeDate()
    {
        Assert.Equal([4, 5], (await _salary.GetLaterSalaryPaymentIds(Day(2026, 12, 5), [11, 12])).Order());
        Assert.Equal([5], await _salary.GetLaterSalaryPaymentIds(Day(2026, 12, 5), [11]));
    }

    [Fact]
    public async Task GetTuitionPaymentsForChange_AreThePaymentsOfTheOrderStudentInItsStatements()
    {
        Assert.Equal([1], (await _orders.GetTuitionPaymentsForChange(1)).Select(p => p.Id));
        Assert.Empty(await _orders.GetTuitionPaymentsForChange(2));
    }

    //უწყისი 1-ის გადარიცხვა 04.12.2026-ია, უწყისი 2-ის 05.01.2027: ერთი გაცემული უწყისიც საკმარისია
    [Theory]
    [InlineData(4, false)]
    [InlineData(5, true)]
    public async Task Order_IsLockedAfterTheTransferDateOfAnyStatement(int day, bool locked)
    {
        // Arrange
        AddAndSave(new SalaryHeader
        {
            ShId = 2,
            ShSalaryMonth = Day(2026, 12, 1),
            ShChargeDate = Day(2027, 1, 5),
            ShTransferDate = Day(2027, 1, 5)
        }, new SalaryHeaderOrder { ShId = 2, SalaryOrderId = 1 });

        // Act + Assert
        Assert.Equal(locked, (await _orders.GetOrder(1, Day(2026, 12, day)))!.IsLocked);
        Assert.Equal(locked, await _orders.GetPaidHeaderOfOrder(1, Day(2026, 12, day)) is not null);
    }

    //უწყისს ორივე ბრძანება უკავშირდება: თითოეული მხოლოდ თავისი მოსწავლის გადახდებს აბრუნებს
    [Fact]
    public async Task GetTuitionPaymentsForChange_StatementOfTwoOrders_ReturnsOnlyTheOwnPayments()
    {
        // Arrange
        AddAndSave(new SalaryHeaderOrder { ShId = 1, SalaryOrderId = 2 });

        // Act + Assert
        Assert.Equal([1], (await _orders.GetTuitionPaymentsForChange(1)).Select(p => p.Id));
        Assert.Equal([6], (await _orders.GetTuitionPaymentsForChange(2)).Select(p => p.Id));
    }

    [Fact]
    public async Task GetStudentContractForChange_IsTrackedWithItsAcademicYear()
    {
        // Act
        StudentContract? contract = await _orders.GetStudentContractForChange(11);

        // Assert
        Assert.Equal((11, "2026/27"), (contract!.ScId, contract.AcademicYear.AcademicYearName));
        Assert.Equal(EntityState.Unchanged, _context.Entry(contract).State);
        Assert.Null(await _orders.GetStudentContractForChange(99));
    }

    [Fact]
    public async Task GetStudentContractsForChange_AreTheRequestedTrackedOnes()
    {
        List<StudentContract> contracts = await _salary.GetStudentContractsForChange([10, 12]);

        Assert.Equal([10, 12], contracts.Select(c => c.ScId).Order());
        Assert.All(contracts, c => Assert.Equal(EntityState.Unchanged, _context.Entry(c).State));
    }

    [Fact]
    public void Payments_AreAddedAndRemoved()
    {
        // Arrange
        Payment added = Payment(50, 11, Day(2027, 1, 5), 7, 1);
        Payment first = _context.Payments.Single(p => p.Id == 1);
        Payment second = _context.Payments.Single(p => p.Id == 2);

        // Act
        _salary.AddPayment(added);
        _salary.RemovePayment(first);
        _orders.RemovePayment(second);

        // Assert
        Assert.Equal((EntityState.Added, EntityState.Deleted, EntityState.Deleted),
            (_context.Entry(added).State, _context.Entry(first).State, _context.Entry(second).State));
    }

    [Fact]
    public async Task PaymentOfAStatement_IsMarkedAsFromSalary()
    {
        var repository = new PaymentsRepository(_context);

        Assert.True((await repository.GetOne(1))!.FromSalary);
        Assert.False((await repository.GetOne(2))!.FromSalary);
    }

    [Fact]
    public async Task GetTuitionOrdersOfStudent_HaveTheirLastDay()
    {
        Assert.Equal([new StudentTuitionOrder(1, "26.1", "Alpha Ann / T1", Day(2026, 12, 1), Day(2027, 8, 31))],
            await _orders.GetTuitionOrdersOfStudent(2));
        Assert.Equal([new StudentTuitionOrder(2, "26.2", "Alpha Ann / T1", Day(2026, 10, 1), Day(2026, 12, 31))],
            await _orders.GetTuitionOrdersOfStudent(3));
    }

    [Fact]
    public async Task GetTuitionOrdersOfStudent_AreOrderedByDate()
    {
        // Arrange
        AddAndSave(Order(3, 10, Day(2026, 1, 1), Day(2026, 5, 31)));

        // Act + Assert
        Assert.Equal([3, 1], (await _orders.GetTuitionOrdersOfStudent(2)).Select(o => o.OrderId));
    }

    [Fact]
    public async Task OrderRowAndPrint_HaveTheTuitionFields()
    {
        // Arrange
        var expected = new SalaryOrderTuitionResponse(12, "Delta Dea", "S12", 2, "2026/27", 50m, Day(2026, 12, 31));

        // Act
        List<SalaryOrderRowResponse> rows = await _orders.GetOrders(Day(2026, 12, 1));
        SalaryOrderResponse? order = await _orders.GetOrder(2, Day(2026, 12, 1));
        SalaryOrderPrintResponse? print = await _orders.GetPrint(2);

        // Assert
        Assert.Equal(expected, rows.Single(r => r.Id == 2).Tuition);
        Assert.Equal(expected, order!.Tuition);
        Assert.Equal(expected with { StudentName = "Dea Delta" }, print!.Tuition);
        Assert.Empty(await _orders.GetAssignments());
    }

    [Fact]
    public async Task GetStudents_AreOrderedByName()
    {
        Assert.Equal([
            new SalaryOrderStudentResponse(12, "Delta Dea / S12", 2, "2026/27"),
            new SalaryOrderStudentResponse(10, "Gamma Gia / S10", 1, "2025/26"),
            new SalaryOrderStudentResponse(11, "Gamma Gia / S11", 2, "2026/27")
        ], await _orders.GetStudents());
    }

    [Fact]
    public async Task GetSalaryDay_IsOfTheLatestOrder()
    {
        // Arrange
        Assert.Null(await _orders.GetSalaryDay());
        AddAndSave(DayOrder(1, Day(2027, 1, 1), 10), DayOrder(2, Day(2026, 9, 1), 5));

        // Act + Assert
        Assert.Equal(10, await _orders.GetSalaryDay());
    }

    [Fact]
    public async Task GetTuitionStudentContractsForChange_AreThoseOfTheUnfinishedOrders()
    {
        var repository = new SalaryDayOrdersRepository(_context);

        Assert.Equal([11, 12],
            (await repository.GetTuitionStudentContractsForChange(Day(2026, 12, 31))).Select(c => c.ScId).Order());
        Assert.Equal([11],
            (await repository.GetTuitionStudentContractsForChange(Day(2027, 1, 1))).Select(c => c.ScId));
        Assert.Empty(await repository.GetTuitionStudentContractsForChange(Day(2027, 9, 1)));
    }

    [Fact]
    public async Task StudentContractWithAnOrder_IsInUse()
    {
        // Arrange: კონტრაქტ 13-ს მხოლოდ ბრძანება ეხება, გადახდა არ აქვს
        AddAndSave(Contract(13, 3, 2), Order(3, 13, Day(2027, 1, 1), null));
        var repository = new StudentContractsRepository(_context);

        // Act + Assert
        Assert.True(await repository.IsInUse(13));
        Assert.False(await repository.IsInUse(10));
    }

    private static SalaryDayOrder DayOrder(int id, DateTime orderDate, int salaryDay) =>
        new()
        {
            Id = id,
            NumberYear = 26,
            Number = 20 + id,
            IssueDate = orderDate,
            OrderDate = orderDate,
            SalaryDay = salaryDay,
            MonthKind = ESalaryMonthKind.Previous,
            OrganizationName = "ორგანიზაცია",
            SignerTitle = "დირექტორი",
            SignerName = "ხელმომწერი",
            CreatedByUserName = "accountant"
        };
}
