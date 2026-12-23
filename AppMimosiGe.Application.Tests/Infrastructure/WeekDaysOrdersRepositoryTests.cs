using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AppMimosiGe.Application.GroupOrders.Models;
using AppMimosiGe.Application.WeekDaysOrders.Models;
using AppMimosiGe.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using MimosiGeCore.Domain.Models;
using MimosiGeDbPart.Db;
using Xunit;

namespace AppMimosiGe.Application.Tests.Infrastructure;

//ბრძანება 1 (26.4) ორი დღით. უწყისები: 1 (გადარიცხვა 04.12.2026) და 2 (გადარიცხვა 10.12.2026), ორივე ხელფასის ბრძანებებით;
//უწყისი 3 (გადარიცხვა 04.11.2026) ბრძანების გარეშეა. მხოლოდ სინთეზური მონაცემი
public sealed class WeekDaysOrdersRepositoryTests : IDisposable
{
    private readonly MimosiGeDbContext _context;
    private readonly WeekDaysOrdersRepository _repository;

    public WeekDaysOrdersRepositoryTests()
    {
        DbContextOptions<MimosiGeDbContext> options = new DbContextOptionsBuilder<MimosiGeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        _context = new MimosiGeDbContext(options, true);
        Seed();
        _context.ChangeTracker.Clear();
        _repository = new WeekDaysOrdersRepository(_context);
    }

    public void Dispose()
    {
        _context.Dispose();
    }

    private static DateTime Day(int year, int month, int day) => new(year, month, day, 0, 0, 0, DateTimeKind.Unspecified);

    private static WeekDaysOrder Order(int id, int number, DateTime effectiveDate) =>
        new()
        {
            Id = id,
            NumberYear = 26,
            Number = number,
            IssueDate = Day(2026, 9, 1),
            EffectiveDate = effectiveDate,
            OrganizationName = "ორგანიზაცია",
            SignerTitle = "დირექტორი",
            SignerName = "ხელმომწერი",
            CreatedByUserName = "admin",
            Days = [new WeekDaysOrderDay { WeekDayId = 6 }, new WeekDaysOrderDay { WeekDayId = 7, IsOwn = true }]
        };

    private static SalaryOrder SalaryOrder(int id, int contractId) =>
        new()
        {
            Id = id,
            OrderType = ESalaryOrderType.Assignment,
            NumberYear = 26,
            Number = id,
            IssueDate = Day(2026, 9, 1),
            OrderDate = Day(2026, 9, 1),
            TeacherContractId = contractId,
            OrganizationName = "ორგანიზაცია",
            SignerTitle = "დირექტორი",
            SignerName = "ხელმომწერი",
            CreatedByUserName = "admin"
        };

    //carcass SaveChangesAsync needs a domain events dispatcher the design-time constructor does not set,
    //so test data is saved synchronously
    private void Seed()
    {
        _context.Humans.Add(new Human { HumId = 1, LastName = "Alpha", FirstName = "Ann", PersonalId = "01000000001" });
        _context.RsCountries.Add(new RsCountry { Id = 1, Code = "268", CountryName = "Georgia" });
        _context.TeacherContracts.AddRange(Enumerable.Range(1, 3).Select(id => new TeacherContract
        {
            Id = id,
            ContractNumber = $"T{id}",
            ContractDate = Day(2026, 9, 1),
            TeacherHumanId = 1,
            RsCountryId = 1,
            NextMonth = id == 3
        }));
        _context.SalaryOrders.AddRange(SalaryOrder(1, 1), SalaryOrder(2, 2), SalaryOrder(3, 3));
        _context.SalaryHeaders.AddRange(
            new SalaryHeader { ShId = 1, ShChargeDate = Day(2026, 12, 5), ShTransferDate = Day(2026, 12, 4) },
            new SalaryHeader { ShId = 2, ShChargeDate = Day(2027, 1, 5), ShTransferDate = Day(2026, 12, 10) },
            new SalaryHeader { ShId = 3, ShChargeDate = Day(2026, 11, 5), ShTransferDate = Day(2026, 11, 4) });
        _context.SalaryHeaderOrders.AddRange(new SalaryHeaderOrder { ShId = 1, SalaryOrderId = 1 },
            new SalaryHeaderOrder { ShId = 1, SalaryOrderId = 2 }, new SalaryHeaderOrder { ShId = 1, SalaryOrderId = 3 },
            new SalaryHeaderOrder { ShId = 2, SalaryOrderId = 1 });
        _context.WeekDaysOrders.Add(Order(1, 4, Day(2026, 9, 1)));
        _context.WeekDaysOrderNumbers.Add(new WeekDaysOrderNumber { NumberYear = 26, LastNumber = 4 });
        _context.SaveChanges();
    }

    //სინქრონულად, რადგან SaveChangesAsync-ს domain events dispatcher სჭირდება
    private void Save()
    {
        _context.SaveChanges();
        _context.ChangeTracker.Clear();
    }

    [Fact]
    public async Task GetOrders_ReturnsTheOrdersWithTheirDaysUntracked()
    {
        // Act
        List<WeekDaysOrder> orders = await _repository.GetOrders();

        // Assert
        WeekDaysOrder order = Assert.Single(orders);
        Assert.Equal([(6, false), (7, true)], order.Days.OrderBy(d => d.WeekDayId).Select(d => (d.WeekDayId, d.IsOwn)));
        Assert.Empty(_context.ChangeTracker.Entries());
    }

    [Fact]
    public async Task GetOrderForChange_ReturnsTheTrackedOrderWithItsDays()
    {
        // Act
        WeekDaysOrder? order = await _repository.GetOrderForChange(1);

        // Assert
        Assert.Equal(2, order!.Days.Count);
        Assert.Equal(EntityState.Unchanged, _context.Entry(order).State);
        Assert.Null(await _repository.GetOrderForChange(9));
    }

    //დღეს გადასარიცხი უწყისი ჯერ გაცემული არ არის; ერთნაირი სტრიქონები ერთხელ ბრუნდება
    [Fact]
    public async Task GetPaidSalaries_ReturnsTheDistinctPaidHeadersThatUsedOrders()
    {
        // Act
        List<PaidSalary> salaries = await _repository.GetPaidSalaries(Day(2026, 12, 10));

        // Assert
        Assert.Equal([
            new PaidSalary(Day(2026, 12, 5), Day(2026, 12, 4), false),
            new PaidSalary(Day(2026, 12, 5), Day(2026, 12, 4), true)
        ], salaries.OrderBy(s => s.NextMonth));
    }

    [Fact]
    public async Task NextNumber_ContinuesTheCounterOfTheYear()
    {
        // Act
        OrderNumber first = await _repository.NextNumber(26);
        OrderNumber second = await _repository.NextNumber(26);
        OrderNumber otherYear = await _repository.NextNumber(27);

        // Assert
        Assert.Equal([new OrderNumber(26, 5), new OrderNumber(26, 6), new OrderNumber(27, 1)],
            [first, second, otherYear]);
        Save();
        Assert.Equal([(26, 6), (27, 1)],
            _context.WeekDaysOrderNumbers.AsNoTracking().OrderBy(n => n.NumberYear).AsEnumerable()
                .Select(n => (n.NumberYear, n.LastNumber)));
    }

    [Fact]
    public async Task AddOrder_AddsTheOrderWithItsDays()
    {
        // Act
        _repository.AddOrder(Order(2, 5, Day(2027, 1, 1)));
        Save();

        // Assert
        Assert.Equal(2, (await _repository.GetOrderForChange(2))!.Days.Count);
    }

    [Fact]
    public async Task RemoveOrder_RemovesTheOrderAndItsDays()
    {
        // Act
        _repository.RemoveOrder((await _repository.GetOrderForChange(1))!);
        Save();

        // Assert
        Assert.Empty(_context.WeekDaysOrders);
        Assert.Empty(_context.WeekDaysOrderDays);
    }
}
