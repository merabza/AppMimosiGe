using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AppMimosiGe.Application.GroupOrders.Models;
using AppMimosiGe.Application.SalaryOrders.Models;
using AppMimosiGe.Infrastructure.Repositories;
using AppMimosiGeShared.Contracts.V1.Responses;
using Microsoft.EntityFrameworkCore;
using MimosiGeCore.Domain.Models;
using MimosiGeDbPart.Db;
using Xunit;

namespace AppMimosiGe.Application.Tests.Infrastructure;

//კონტრაქტები: 1 (Alpha Ann T1, საპენსიო), 2 (Beta Bob T2, ინდ. მეწარმე, დასრულება 30.06.2027). ბრძანებები: 7 (26.7,
//დანიშვნა, 1-ს, ტიპი 8, სამუშაო დღეები ორშაბათი და შაბათი), 9 (26.9, 7-ის მოხსნა 01.01.2027-დან), 12 (26.10, დანიშვნა, 2-ს, ტიპი 3), 15 (25.30, დანიშვნა,
//2-ს, ტიპი 8). უწყისები: 1 (გადარიცხვა 04.12.2026, დათვლილია 12-ით), 2 (გადარიცხვა 05.01.2027, დათვლილია 7-ით, მისი
//მდგენელი 30). მთვლელი: 26 → 10. მხოლოდ სინთეზური ადამიანები
public sealed class SalaryOrdersRepositoryTests : IDisposable
{
    private static readonly DateTime Today = Day(2026, 12, 10);

    private readonly MimosiGeDbContext _context;
    private readonly SalaryOrdersRepository _repository;

    public SalaryOrdersRepositoryTests()
    {
        DbContextOptions<MimosiGeDbContext> options = new DbContextOptionsBuilder<MimosiGeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        _context = new MimosiGeDbContext(options, true);
        Seed();
        _context.ChangeTracker.Clear();
        _repository = new SalaryOrdersRepository(_context);
    }

    public void Dispose()
    {
        _context.Dispose();
    }

    private static DateTime Day(int year, int month, int day) => new(year, month, day, 0, 0, 0, DateTimeKind.Unspecified);

    //carcass SaveChangesAsync needs a domain events dispatcher the design-time constructor does not set,
    //so test data is saved synchronously
    private void Seed()
    {
        _context.Humans.AddRange(new Human { HumId = 1, LastName = "Alpha", FirstName = "Ann", PersonalId = "01000000001" },
            new Human { HumId = 2, LastName = "Beta", FirstName = "Bob", PersonalId = "01000000002" });
        _context.RsCountries.Add(new RsCountry { Id = 1, Code = "268", CountryName = "Georgia" });
        _context.TeacherContracts.AddRange(
            new TeacherContract
            {
                Id = 1,
                ContractNumber = "T1",
                ContractDate = Day(2026, 9, 1),
                TeacherHumanId = 1,
                RsCountryId = 1,
                PensionScheme = true
            }, new TeacherContract
            {
                Id = 2,
                ContractNumber = "T2",
                ContractDate = Day(2026, 9, 2),
                TeacherHumanId = 2,
                RsCountryId = 1,
                IndEnt = true,
                ContractEndDate = Day(2027, 6, 30)
            });
        _context.SalaryPartTypes.AddRange(new SalaryPartType { SptId = 1, SptName = "Lessons", SptCountPlaceId = 1 },
            new SalaryPartType { SptId = 3, SptName = "Bonus", SptCountPlaceId = 1 },
            new SalaryPartType { SptId = 4, SptName = "Deduction", SptCountPlaceId = 2 },
            new SalaryPartType { SptId = 6, SptName = "Other" },
            new SalaryPartType { SptId = 8, SptName = "Director", SptCountPlaceId = 1 });
        _context.SalaryOrders.AddRange(Assignment(7, 26, 7, 1, 8, Day(2026, 12, 1), 1250m),
            new SalaryOrder
            {
                Id = 9,
                OrderType = ESalaryOrderType.Removal,
                NumberYear = 26,
                Number = 9,
                IssueDate = Day(2026, 12, 20),
                OrderDate = Day(2027, 1, 1),
                TeacherContractId = 1,
                AssignmentOrderId = 7,
                OrganizationName = "ორგანიზაცია",
                SignerTitle = "დირექტორი",
                SignerName = "ხელმომწერი",
                CreatedByUserName = "accountant"
            }, Assignment(12, 26, 10, 2, 3, Day(2026, 11, 1), 500m), Assignment(15, 25, 30, 2, 8, Day(2026, 9, 2), 100m));
        _context.SalaryOrderWeekDays.AddRange(new SalaryOrderWeekDay { SalaryOrderId = 7, WeekDayId = 6 },
            new SalaryOrderWeekDay { SalaryOrderId = 7, WeekDayId = 1 },
            new SalaryOrderWeekDay { SalaryOrderId = 12, WeekDayId = 3 });
        _context.SalaryOrderNumbers.Add(new SalaryOrderNumber { NumberYear = 26, LastNumber = 10 });
        _context.SalaryHeaders.AddRange(
            new SalaryHeader
            {
                ShId = 1,
                ShSalaryMonth = Day(2026, 11, 1),
                ShChargeDate = Day(2026, 12, 5),
                ShTransferDate = Day(2026, 12, 4)
            }, new SalaryHeader
            {
                ShId = 2,
                ShSalaryMonth = Day(2026, 12, 1),
                ShChargeDate = Day(2027, 1, 5),
                ShTransferDate = Day(2027, 1, 5)
            });
        _context.SalaryHeaderOrders.AddRange(new SalaryHeaderOrder { ShId = 1, SalaryOrderId = 12 },
            new SalaryHeaderOrder { ShId = 2, SalaryOrderId = 7 });
        _context.SalaryParts.Add(new SalaryPart
        {
            SpId = 30,
            ShId = 2,
            TeacherContractId = 1,
            SalaryPartTypeId = 8,
            SpAmount = 1000m,
            SalaryOrderId = 7
        });
        _context.SaveChanges();
    }

    private void AddAndSave(params object[] entities)
    {
        _context.AddRange(entities);
        _context.SaveChanges();
        _context.ChangeTracker.Clear();
    }

    //მთვლელი ინახება და ბაზიდან იკითხება
    private int SaveAndGetLastNumber(int numberYear)
    {
        _context.SaveChanges();
        return _context.SalaryOrderNumbers.AsNoTracking().Single(n => n.NumberYear == numberYear).LastNumber;
    }

    private static SalaryOrder Assignment(int id, int numberYear, int number, int contractId, int typeId,
        DateTime orderDate, decimal grossAmount)
    {
        return new SalaryOrder
        {
            Id = id,
            OrderType = ESalaryOrderType.Assignment,
            NumberYear = numberYear,
            Number = number,
            IssueDate = orderDate,
            OrderDate = orderDate,
            TeacherContractId = contractId,
            SalaryPartTypeId = typeId,
            GrossAmount = grossAmount,
            Pension2 = grossAmount / 50m,
            IncomeTax = grossAmount / 5m,
            NetAmount = grossAmount * 0.784m,
            OrganizationName = "ორგანიზაცია",
            SignerTitle = "დირექტორი",
            SignerName = "ხელმომწერი",
            CreatedByUserName = "accountant"
        };
    }

    //ნომრით კლებადობით (26.10 > 26.9: რიცხვებით); მოხსნა დანიშვნის ხელფასის სახესა და თანხებს აჩვენებს
    [Fact]
    public async Task GetOrders_AreOrderedByNumberDescendingWithTheirLinks()
    {
        // Act
        List<SalaryOrderRowResponse> rows = await _repository.GetOrders(Today);

        // Assert
        Assert.Equal([12, 9, 7, 15], rows.Select(r => r.Id));
        Assert.Equal(new SalaryOrderRowResponse(9, 2, "26.9", Day(2026, 12, 20), Day(2027, 1, 1), 1,
            "Alpha Ann / T1", "Director", 1250m, 980m, 7, "26.7", null, null, null, false), rows[1]);
        Assert.Equal(new SalaryOrderRowResponse(7, 1, "26.7", Day(2026, 12, 1), Day(2026, 12, 1), 1,
            "Alpha Ann / T1", "Director", 1250m, 980m, null, null, 9, "26.9", Day(2027, 1, 1), false), rows[2]);
        Assert.Equal(("25.30", "Bonus"), (rows[3].Number, rows[0].SalaryPartTypeName));
    }

    //D230: ჩაკეტილია, თუ ბრძანებით დათვლილი უწყისის გადარიცხვის თარიღი დღევანდელზე ადრეა (იმავე დღეს ჯერ არა)
    [Theory]
    [InlineData(2026, 12, 10, false)]
    [InlineData(2027, 1, 5, false)]
    [InlineData(2027, 1, 6, true)]
    public async Task GetOrders_LockByTheTransferDateOfTheirStatements(int year, int month, int day, bool locked)
    {
        // Act
        List<SalaryOrderRowResponse> rows = await _repository.GetOrders(Day(year, month, day));

        // Assert
        Assert.Equal(locked, rows.Single(r => r.Id == 7).IsLocked);
        Assert.True(rows.Single(r => r.Id == 12).IsLocked);
        Assert.False(rows.Single(r => r.Id == 9).IsLocked);
    }

    [Fact]
    public async Task GetOrder_ReturnsTheOrderWithItsRemovalAndLock()
    {
        // Act
        SalaryOrderResponse? order = await _repository.GetOrder(7, Day(2027, 1, 6));

        // Assert
        Assert.Equal([1, 6], order!.WorkingWeekDayIds);
        Assert.Equal(new SalaryOrderResponse(7, 1, "26.7", Day(2026, 12, 1), Day(2026, 12, 1), 1, null, 8, 1250m, 25m,
            250m, 980m, order.WorkingWeekDayIds, 9, true), order);
    }

    [Fact]
    public async Task GetOrder_Unknown_IsNull()
    {
        Assert.Null(await _repository.GetOrder(99, Today));
    }

    [Fact]
    public async Task GetPrint_Assignment_HasItsOwnFields()
    {
        // Act
        SalaryOrderPrintResponse? print = await _repository.GetPrint(7);

        // Assert
        Assert.Equal([1, 6], print!.WorkingWeekDayIds);
        Assert.Equal(new SalaryOrderPrintResponse(7, 1, "26.7", Day(2026, 12, 1), Day(2026, 12, 1), "ორგანიზაცია",
            "დირექტორი", "ხელმომწერი", "Ann Alpha", "T1", "Director", 1250m, 25m, 250m, 980m,
            print.WorkingWeekDayIds, null, null, null), print);
    }

    [Fact]
    public async Task GetPrint_Removal_HasTheAssignmentSalaryAndNumber()
    {
        // Act
        SalaryOrderPrintResponse? print = await _repository.GetPrint(9);

        // Assert
        Assert.Empty(print!.WorkingWeekDayIds);
        Assert.Equal(new SalaryOrderPrintResponse(9, 2, "26.9", Day(2026, 12, 20), Day(2027, 1, 1), "ორგანიზაცია",
            "დირექტორი", "ხელმომწერი", "Ann Alpha", "T1", "Director", 1250m, 25m, 250m, 980m,
            print.WorkingWeekDayIds, "26.7", Day(2026, 12, 1), Day(2026, 12, 1)), print);
    }

    [Fact]
    public async Task GetPrint_Unknown_IsNull()
    {
        Assert.Null(await _repository.GetPrint(99));
    }

    [Fact]
    public async Task GetEmployees_AreOrderedByNameWithTheirContractData()
    {
        // Act
        List<SalaryOrderEmployeeResponse> employees = await _repository.GetEmployees();

        // Assert
        Assert.Equal([
            new SalaryOrderEmployeeResponse(1, "Alpha Ann / T1", true, false, Day(2026, 9, 1), null),
            new SalaryOrderEmployeeResponse(2, "Beta Bob / T2", false, true, Day(2026, 9, 2), Day(2027, 6, 30))
        ], employees);
    }

    [Fact]
    public async Task GetEmployee_ReturnsOneOrNull()
    {
        Assert.Equal(new SalaryOrderEmployeeResponse(2, "Beta Bob / T2", false, true, Day(2026, 9, 2), Day(2027, 6, 30)),
            await _repository.GetEmployee(2));
        Assert.Null(await _repository.GetEmployee(99));
    }

    //დანამატის ტიპები, ჩატარებული გაკვეთილების ხელფასის (1) გარდა; გამოქვითვა და ადგილის გარეშე ტიპი არა
    [Fact]
    public async Task GetSalaryTypes_AreTheAdditionTypesExceptLessons()
    {
        // Act
        List<LookupItemResponse> types = await _repository.GetSalaryTypes();

        // Assert
        Assert.Equal([new LookupItemResponse(3, "Bonus"), new LookupItemResponse(8, "Director")], types);
    }

    [Theory]
    [InlineData(8, true)]
    [InlineData(3, true)]
    [InlineData(1, false)]
    [InlineData(4, false)]
    [InlineData(6, false)]
    [InlineData(99, false)]
    public async Task IsSalaryType_IsTrueForTheAdditionTypesExceptLessons(int typeId, bool expected)
    {
        Assert.Equal(expected, await _repository.IsSalaryType(typeId));
    }

    [Fact]
    public async Task GetAssignments_AreTheAssignmentsByNumberWithTheirRemoval()
    {
        // Act
        List<SalaryOrderAssignmentLookupResponse> assignments = await _repository.GetAssignments();

        // Assert
        Assert.Equal([12, 7, 15], assignments.Select(a => a.Id));
        Assert.Equal(new SalaryOrderAssignmentLookupResponse(7, "26.7", Day(2026, 12, 1), 1, "Alpha Ann / T1", "Director",
            1250m, 9), assignments[1]);
        Assert.Null(assignments[0].RemovalOrderId);
    }

    [Fact]
    public async Task GetOrderForChange_IsTrackedWithItsRemovalPartsAndWeekDays()
    {
        // Act
        SalaryOrder? order = await _repository.GetOrderForChange(7);

        // Assert
        Assert.NotNull(order);
        Assert.Equal(9, order.RemovalOrder?.Id);
        Assert.Equal([30], order.SalaryParts.Select(p => p.SpId));
        Assert.Equal([1, 6], order.SalaryOrderWeekDays.Select(d => d.WeekDayId).Order());
        Assert.Equal(EntityState.Unchanged, _context.Entry(order).State);
        Assert.Null(await _repository.GetOrderForChange(99));
    }

    [Fact]
    public async Task GetPaidHeaderOfOrder_IsTheEarliestStatementPaidBeforeToday()
    {
        // Arrange: order 12 is also counted in the later statement 2
        AddAndSave(new SalaryHeaderOrder { ShId = 2, SalaryOrderId = 12 });

        // Act
        SalaryHeaderDates? paid = await _repository.GetPaidHeaderOfOrder(12, Day(2027, 2, 1));

        // Assert
        Assert.Equal(new SalaryHeaderDates(Day(2026, 12, 5), Day(2026, 12, 4)), paid);
        Assert.Null(await _repository.GetPaidHeaderOfOrder(7, Today));
        Assert.Null(await _repository.GetPaidHeaderOfOrder(9, Day(2027, 2, 1)));
    }

    [Fact]
    public async Task NextNumber_ExistingYear_ContinuesItsCounter()
    {
        // Act
        OrderNumber number = await _repository.NextNumber(26);

        // Assert
        Assert.Equal(new OrderNumber(26, 11), number);
        Assert.Equal(11, SaveAndGetLastNumber(26));
    }

    [Fact]
    public async Task NextNumber_NewYear_StartsAtOneAndTwoCallsFollowEachOther()
    {
        // Act
        OrderNumber first = await _repository.NextNumber(27);
        OrderNumber second = await _repository.NextNumber(27);

        // Assert
        Assert.Equal((new OrderNumber(27, 1), new OrderNumber(27, 2)), (first, second));
        Assert.Equal(2, SaveAndGetLastNumber(27));
    }

    [Fact]
    public void AddOrder_RemoveOrderAndRemovePart_ChangeTheContext()
    {
        // Arrange
        SalaryOrder added = Assignment(20, 26, 11, 1, 3, Day(2026, 12, 15), 50m);
        SalaryOrder removed = _context.SalaryOrders.Single(o => o.Id == 15);
        SalaryPart part = _context.SalaryParts.Single(p => p.SpId == 30);

        // Act
        _repository.AddOrder(added);
        _repository.RemoveOrder(removed);
        _repository.RemovePart(part);

        // Assert
        Assert.Equal(EntityState.Added, _context.Entry(added).State);
        Assert.Equal(EntityState.Deleted, _context.Entry(removed).State);
        Assert.Equal(EntityState.Deleted, _context.Entry(part).State);
    }
}
