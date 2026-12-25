using System;
using System.Linq;
using AppMimosiGe.Application.Salary.Models;
using Xunit;

namespace AppMimosiGe.Application.Tests.Salary;

//D224: სამუშაო დღე მონიშნული კვირის დღეა უქმე დღეების გარდა. აქ, თუ სხვა არ წერია, ორშაბათი–შაბათია. 2026 წლის
//დეკემბრის 1 სამშაბათია, კვირები 6, 13, 20 და 27 რიცხვებია
public sealed class WorkingDaysTests
{
    private static readonly int[] MondayToSaturday = [1, 2, 3, 4, 5, 6];

    private static DateTime Day(int year, int month, int day, int hour = 0) =>
        new(year, month, day, hour, 0, 0, DateTimeKind.Unspecified);

    [Fact]
    public void IsWorkingDay_Sunday_IsFalse()
    {
        Assert.False(WorkingDays.IsWorkingDay(Day(2026, 12, 6), [], MondayToSaturday));
    }

    [Fact]
    public void IsWorkingDay_Saturday_IsTrue()
    {
        Assert.True(WorkingDays.IsWorkingDay(Day(2026, 12, 5), [], MondayToSaturday));
    }

    [Fact]
    public void IsWorkingDay_Holiday_IsFalse()
    {
        Assert.False(WorkingDays.IsWorkingDay(Day(2026, 12, 31),
            [new HolidayData(Day(2026, 12, 31), false, null)], MondayToSaturday));
    }

    [Fact]
    public void IsHoliday_MovingHoliday_IsOnlyItsDate()
    {
        HolidayData[] holidays = [new HolidayData(Day(2027, 4, 30), false, null)];

        Assert.True(WorkingDays.IsHoliday(Day(2027, 4, 30), holidays));
        Assert.False(WorkingDays.IsHoliday(Day(2028, 4, 30), holidays));
        Assert.False(WorkingDays.IsHoliday(Day(2027, 5, 1), holidays));
    }

    [Fact]
    public void IsHoliday_YearlyHoliday_RepeatsFromItsDateOn()
    {
        HolidayData[] holidays = [new HolidayData(Day(2020, 1, 7), true, null)];

        Assert.True(WorkingDays.IsHoliday(Day(2020, 1, 7), holidays));
        Assert.True(WorkingDays.IsHoliday(Day(2031, 1, 7), holidays));
        Assert.False(WorkingDays.IsHoliday(Day(2019, 1, 7), holidays));
        Assert.False(WorkingDays.IsHoliday(Day(2026, 1, 8), holidays));
        Assert.False(WorkingDays.IsHoliday(Day(2026, 2, 7), holidays));
    }

    [Fact]
    public void IsHoliday_YearlyHolidayWithValidTo_StopsAfterIt()
    {
        HolidayData[] holidays = [new HolidayData(Day(2020, 5, 17), true, Day(2026, 5, 17))];

        Assert.True(WorkingDays.IsHoliday(Day(2026, 5, 17), holidays));
        Assert.False(WorkingDays.IsHoliday(Day(2027, 5, 17), holidays));
    }

    [Fact]
    public void IsHoliday_YearlyFebruary29_IsOnlyInLeapYears()
    {
        HolidayData[] holidays = [new HolidayData(Day(2024, 2, 29), true, null)];

        Assert.True(WorkingDays.IsHoliday(Day(2028, 2, 29), holidays));
        Assert.False(WorkingDays.IsHoliday(Day(2027, 2, 28), holidays));
        Assert.False(WorkingDays.IsHoliday(Day(2027, 3, 1), holidays));
    }

    [Fact]
    public void IsHoliday_IgnoresTheTimeOfDay()
    {
        HolidayData[] holidays = [new HolidayData(Day(2026, 12, 31, 9), false, Day(2026, 12, 1, 9))];

        Assert.True(WorkingDays.IsHoliday(Day(2026, 12, 31, 18), holidays));
    }

    [Fact]
    public void Count_WholeDecember2026_SkipsTheFourSundays()
    {
        Assert.Equal(27, WorkingDays.Count(Day(2026, 12, 1), Day(2026, 12, 31), [], MondayToSaturday));
    }

    [Fact]
    public void Count_HolidayOnAWorkingDay_IsSkipped()
    {
        Assert.Equal(26,
            WorkingDays.Count(Day(2026, 12, 1), Day(2026, 12, 31),
                [new HolidayData(Day(2026, 12, 31), false, null)], MondayToSaturday));
    }

    [Fact]
    public void Count_HolidayOnASunday_TakesNoExtraDay()
    {
        Assert.Equal(27,
            WorkingDays.Count(Day(2026, 12, 1), Day(2026, 12, 31),
                [new HolidayData(Day(2026, 12, 27), false, null)], MondayToSaturday));
    }

    [Fact]
    public void Count_IncludesBothEnds()
    {
        Assert.Equal(1, WorkingDays.Count(Day(2026, 12, 15, 10), Day(2026, 12, 15), [], MondayToSaturday));
    }

    //AppMimosiGe#16: სამუშაო დღეებს თანამშრომლის ბრძანება ადგენს; 7 დეკემბერი ორშაბათია, 13 კვირა
    [Theory]
    [InlineData(1, 7)]
    [InlineData(2, 8)]
    [InlineData(3, 9)]
    [InlineData(4, 10)]
    [InlineData(5, 11)]
    [InlineData(6, 12)]
    [InlineData(7, 13)]
    public void IsWorkingDay_OneWeekDay_IsTrueOnlyOnThatDay(int weekDayId, int workingDay)
    {
        Assert.Equal([workingDay],
            Enumerable.Range(7, 7).Where(day => WorkingDays.IsWorkingDay(Day(2026, 12, day, 9), [], [weekDayId])));
    }

    [Fact]
    public void DefaultWeekDayIds_AreMondayToFriday()
    {
        Assert.Equal([1, 2, 3, 4, 5], WorkingDays.DefaultWeekDayIds);
    }

    //შაბათები 5, 12, 19, 26 და კვირები 6, 13, 20, 27
    [Fact]
    public void Count_MondayToFridayInDecember2026_SkipsTheWeekends()
    {
        Assert.Equal(23, WorkingDays.Count(Day(2026, 12, 1), Day(2026, 12, 31), [], WorkingDays.DefaultWeekDayIds));
    }

    [Fact]
    public void Count_EveryWeekDay_CountsTheWholeMonth()
    {
        Assert.Equal(31, WorkingDays.Count(Day(2026, 12, 1), Day(2026, 12, 31), [], [1, 2, 3, 4, 5, 6, 7]));
    }

    [Fact]
    public void Count_EmptyPeriod_IsZero()
    {
        Assert.Equal(0, WorkingDays.Count(Day(2026, 12, 16), Day(2026, 12, 15), [], MondayToSaturday));
    }
}
