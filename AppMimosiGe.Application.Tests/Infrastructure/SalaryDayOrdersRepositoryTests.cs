using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AppMimosiGe.Application.GroupOrders.Models;
using AppMimosiGe.Application.Salary.Models;
using AppMimosiGe.Application.SalaryDayOrders.Models;
using AppMimosiGe.Infrastructure.Repositories;
using AppMimosiGeShared.Contracts.V1.Responses;
using Microsoft.EntityFrameworkCore;
using MimosiGeCore.Domain.Models;
using MimosiGeDbPart.Db;
using Xunit;

namespace AppMimosiGe.Application.Tests.Infrastructure;

//ბრძანებები: 1 (26.9: 5 რიცხვი, ოფიციალურად შაბათი და კვირა, ჩვენი კვირა), 2 (26.10: 10 რიცხვი, მხოლოდ ჩვენი
//სამშაბათი და პარასკევი)
public sealed class SalaryDayOrdersRepositoryTests : IDisposable
{
    private readonly MimosiGeDbContext _context;
    private readonly SalaryDayOrdersRepository _repository;

    public SalaryDayOrdersRepositoryTests()
    {
        DbContextOptions<MimosiGeDbContext> options = new DbContextOptionsBuilder<MimosiGeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        _context = new MimosiGeDbContext(options, true);
        SalaryDayOrder first = Order(1, 9, Day(2026, 9, 1), 5);
        first.SalaryDayOrderWeekDays =
        [
            new SalaryDayOrderWeekDay { WeekDayId = 7, IsOfficial = true, IsOwn = true },
            new SalaryDayOrderWeekDay { WeekDayId = 6, IsOfficial = true }
        ];
        SalaryDayOrder second = Order(2, 10, Day(2026, 12, 1), 10);
        second.SalaryDayOrderWeekDays =
        [
            new SalaryDayOrderWeekDay { WeekDayId = 5, IsOwn = true },
            new SalaryDayOrderWeekDay { WeekDayId = 2, IsOwn = true }
        ];
        _context.SalaryDayOrders.AddRange(first, second);
        _context.SalaryHeaders.AddRange(Header(1, Day(2026, 10, 1), Day(2026, 11, 5), Day(2026, 11, 5)),
            Header(2, Day(2026, 11, 1), Day(2026, 12, 5), Day(2026, 12, 4)));
        _context.Holidays.AddRange(
            new Holiday { Id = 1, HolidayDate = Day(2020, 1, 1), HolidayName = "A", IsYearly = true, IsOfficial = true },
            new Holiday { Id = 2, HolidayDate = Day(2026, 12, 24), HolidayName = "B", IsOwn = true });
        //carcass SaveChangesAsync needs a domain events dispatcher the design-time constructor does not set,
        //so test data is saved synchronously
        _context.SaveChanges();
        _context.ChangeTracker.Clear();
        _repository = new SalaryDayOrdersRepository(_context);
    }

    public void Dispose()
    {
        _context.Dispose();
    }

    private static DateTime Day(int year, int month, int day) => new(year, month, day, 0, 0, 0, DateTimeKind.Unspecified);

    private static SalaryDayOrder Order(int id, int number, DateTime orderDate, int salaryDay) =>
        new()
        {
            Id = id,
            NumberYear = 26,
            Number = number,
            IssueDate = Day(2026, 8, 30),
            OrderDate = orderDate,
            SalaryDay = salaryDay,
            MonthKind = ESalaryMonthKind.Previous,
            OrganizationName = "ორგანიზაცია",
            SignerTitle = "დირექტორი",
            SignerName = "ხელმომწერი",
            CreatedByUserName = "accountant"
        };

    private static SalaryHeader Header(int id, DateTime month, DateTime charge, DateTime transfer) =>
        new() { ShId = id, ShSalaryMonth = month, ShChargeDate = charge, ShTransferDate = transfer };

    [Fact]
    public async Task GetOrders_AreOrderedByNumberDescendingWithTheirWeekDays()
    {
        // Act
        List<SalaryDayOrderData> orders = await _repository.GetOrders();

        // Assert
        Assert.Equal([new OrderNumber(26, 10), new OrderNumber(26, 9)], orders.Select(o => o.Number));
        Assert.Empty(orders[0].OfficialNonWorkingWeekDayIds);
        Assert.Equal([2, 5], orders[0].OwnNonWorkingWeekDayIds);
        Assert.Equal((1, Day(2026, 9, 1), 5, ESalaryMonthKind.Previous),
            (orders[1].Id, orders[1].OrderDate, orders[1].SalaryDay, orders[1].MonthKind));
        Assert.Equal([6, 7], orders[1].OfficialNonWorkingWeekDayIds);
        Assert.Equal([7], orders[1].OwnNonWorkingWeekDayIds);
    }

    [Fact]
    public async Task GetPaidHeaders_AreThoseTransferredBeforeToday()
    {
        PaidSalaryHeader header = Assert.Single(await _repository.GetPaidHeaders(Day(2026, 12, 4)));

        Assert.Equal(new PaidSalaryHeader(Day(2026, 10, 1), Day(2026, 11, 5), Day(2026, 11, 5)), header);
    }

    [Fact]
    public async Task GetPrint_ReturnsTheStoredOrganizationAndSigner()
    {
        // Act
        SalaryDayOrderPrintResponse? print = await _repository.GetPrint(1);

        // Assert
        Assert.NotNull(print);
        Assert.Equal(("26.9", "ორგანიზაცია", "დირექტორი", "ხელმომწერი", 5, 1),
            (print.Number, print.OrganizationName, print.SignerTitle, print.SignerName, print.SalaryDay,
                print.MonthKind));
        Assert.Equal([6, 7], print.OfficialNonWorkingWeekDayIds);
        Assert.Null(await _repository.GetPrint(99));
    }

    [Fact]
    public async Task GetOfficialHolidays_LeavesOutTheCentersOwnOnes()
    {
        Assert.Equal([new HolidayData(Day(2020, 1, 1), true, null)], await _repository.GetOfficialHolidays());
    }

    [Fact]
    public async Task GetOrderForChange_IsTrackedWithItsWeekDays()
    {
        // Act
        SalaryDayOrder? order = await _repository.GetOrderForChange(1);

        // Assert
        Assert.Equal(2, order!.SalaryDayOrderWeekDays.Count);
        Assert.Equal(EntityState.Unchanged, _context.Entry(order).State);
        Assert.Null(await _repository.GetOrderForChange(99));
    }

    [Fact]
    public void AddAndRemove_ChangeTheContext()
    {
        // Arrange
        SalaryDayOrder added = Order(3, 11, Day(2027, 1, 1), 5);
        SalaryDayOrder removed = _context.SalaryDayOrders.Single(o => o.Id == 2);

        // Act
        _repository.AddOrder(added);
        _repository.RemoveOrder(removed);

        // Assert
        Assert.Equal(EntityState.Added, _context.Entry(added).State);
        Assert.Equal(EntityState.Deleted, _context.Entry(removed).State);
    }
}
