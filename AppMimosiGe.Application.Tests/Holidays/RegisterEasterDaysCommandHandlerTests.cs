using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.Holidays;
using AppMimosiGe.Application.Holidays.RegisterEasterDays;
using AppMimosiGe.Application.Salary.Models;
using AppMimosiGeShared.Contracts.V1.Responses;
using MimosiGeCore.Domain.Models;
using Moq;
using SystemTools.Domain.Abstractions;
using SystemTools.SharedKernel;
using Xunit;

namespace AppMimosiGe.Application.Tests.Holidays;

//2026 წლის აღდგომა 12 აპრილია
public sealed class RegisterEasterDaysCommandHandlerTests
{
    private readonly List<Holiday> _added = [];
    private readonly Mock<IHolidaysRepository> _repository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    public RegisterEasterDaysCommandHandlerTests()
    {
        WithHolidays();
        _repository.Setup(r => r.AddHoliday(It.IsAny<Holiday>())).Callback((Holiday h) => _added.Add(h));
    }

    private static DateTime Day(int year, int month, int day) => new(year, month, day, 0, 0, 0, DateTimeKind.Unspecified);

    private static TimeProvider TimeProviderAt(DateTimeOffset now)
    {
        var timeProvider = new Mock<TimeProvider>();
        timeProvider.Setup(t => t.GetUtcNow()).Returns(now);
        timeProvider.Setup(t => t.LocalTimeZone).Returns(TimeZoneInfo.Utc);
        return timeProvider.Object;
    }

    private void WithHolidays(params HolidayData[] holidays)
    {
        _repository.Setup(r => r.GetHolidays(It.IsAny<CancellationToken>())).ReturnsAsync([.. holidays]);
    }

    private async Task<EasterDaysResponse> Handle()
    {
        Result<EasterDaysResponse> result = await new RegisterEasterDaysCommandHandler(_repository.Object,
                _unitOfWork.Object, TimeProviderAt(new DateTimeOffset(2026, 12, 10, 14, 30, 0, TimeSpan.Zero)))
            .Handle(new RegisterEasterDaysCommand(), CancellationToken.None);
        Assert.True(result.IsSuccess);
        return result.Value;
    }

    [Fact]
    public async Task Handle_NothingRecorded_AddsTheFourOfficialDays()
    {
        // Act
        EasterDaysResponse response = await Handle();

        // Assert
        Assert.Equal(2026, response.Year);
        Assert.Equal([
            new EasterDayResponse(Day(2026, 4, 10), "დიდი პარასკევი", true),
            new EasterDayResponse(Day(2026, 4, 11), "დიდი შაბათი", true),
            new EasterDayResponse(Day(2026, 4, 12), "აღდგომა", true),
            new EasterDayResponse(Day(2026, 4, 13), "მიცვალებულთა მოხსენიების დღე", true)
        ], response.Days);
        Assert.Equal(response.Days.Select(d => (d.Date, d.Name)), _added.Select(h => (h.HolidayDate, h.HolidayName)));
        Assert.All(_added, h =>
        {
            Assert.True(h.IsOfficial);
            Assert.False(h.IsOwn);
            Assert.False(h.IsYearly);
            Assert.Null(h.ValidTo);
        });
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    //დაფიქსირებული თარიღი, ერთჯერადიც და ყოველწლიურიც, მეორედ არ ემატება
    [Fact]
    public async Task Handle_SomeDatesRecorded_AddsOnlyTheMissingOnes()
    {
        // Arrange
        WithHolidays(new HolidayData(Day(2026, 4, 12), false, null), new HolidayData(Day(2020, 4, 13), true, null),
            new HolidayData(Day(2025, 4, 10), false, null));

        // Act
        EasterDaysResponse response = await Handle();

        // Assert
        Assert.Equal([true, true, false, false], response.Days.Select(d => d.IsAdded));
        Assert.Equal([Day(2026, 4, 10), Day(2026, 4, 11)], _added.Select(h => h.HolidayDate));
    }
}
