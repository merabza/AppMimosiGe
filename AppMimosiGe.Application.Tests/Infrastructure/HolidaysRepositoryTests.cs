using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AppMimosiGe.Application.Salary.Models;
using AppMimosiGe.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using MimosiGeCore.Domain.Models;
using MimosiGeDbPart.Db;
using Xunit;

namespace AppMimosiGe.Application.Tests.Infrastructure;

public sealed class HolidaysRepositoryTests : IDisposable
{
    private readonly MimosiGeDbContext _context;
    private readonly HolidaysRepository _repository;

    public HolidaysRepositoryTests()
    {
        DbContextOptions<MimosiGeDbContext> options = new DbContextOptionsBuilder<MimosiGeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        _context = new MimosiGeDbContext(options, true);
        _repository = new HolidaysRepository(_context);
    }

    public void Dispose()
    {
        _context.Dispose();
    }

    private static DateTime Day(int year, int month, int day) => new(year, month, day, 0, 0, 0, DateTimeKind.Unspecified);

    //სინქრონულად, რადგან SaveChangesAsync-ს domain events dispatcher სჭირდება
    private void Save()
    {
        _context.SaveChanges();
        _context.ChangeTracker.Clear();
    }

    //ხელფასისგან განსხვავებით, აქ მხოლოდ ოფიციალური დღეც ბრუნდება
    [Fact]
    public async Task AddedHolidays_AreAllReturned()
    {
        // Arrange
        _repository.AddHoliday(new Holiday
        {
            HolidayName = "აღდგომა", HolidayDate = Day(2026, 4, 12), IsOfficial = true, IsOwn = false
        });
        _repository.AddHoliday(new Holiday
        {
            HolidayName = "შობა", HolidayDate = Day(2020, 1, 7), IsYearly = true, ValidTo = Day(2030, 1, 7)
        });
        Save();

        // Act
        List<HolidayData> holidays = await _repository.GetHolidays();

        // Assert
        Assert.Equal([
            new HolidayData(Day(2020, 1, 7), true, Day(2030, 1, 7)), new HolidayData(Day(2026, 4, 12), false, null)
        ], holidays.OrderBy(h => h.HolidayDate));
    }
}
