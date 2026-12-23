using System;
using AppMimosiGe.Application.Salary.Models;
using Xunit;

namespace AppMimosiGe.Application.Tests.Salary;

//D224: ბრძანების გარეშე სამუშაო დღე კვირისა და არასამუშაო დღეების გარდა ყველა დღეა. 2026 წლის დეკემბრის 1 სამშაბათია, კვირები 6, 13,
//20 და 27 რიცხვებია
public sealed class WorkingDaysTests
{
    private static DateTime Day(int year, int month, int day, int hour = 0) =>
        new(year, month, day, hour, 0, 0, DateTimeKind.Unspecified);

    [Fact]
    public void IsWorkingDay_Sunday_IsFalse()
    {
        Assert.False(WorkingDays.IsWorkingDay(Day(2026, 12, 6), [], []));
    }

    [Fact]
    public void IsWorkingDay_Saturday_IsTrue()
    {
        Assert.True(WorkingDays.IsWorkingDay(Day(2026, 12, 5), [], []));
    }

    [Fact]
    public void IsWorkingDay_Holiday_IsFalse()
    {
        Assert.False(WorkingDays.IsWorkingDay(Day(2026, 12, 31), [new HolidayData(Day(2026, 12, 31), false, null)], []));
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
        Assert.Equal(27, WorkingDays.Count(Day(2026, 12, 1), Day(2026, 12, 31), [], []));
    }

    [Fact]
    public void Count_HolidayOnAWorkingDay_IsSkipped()
    {
        Assert.Equal(26,
            WorkingDays.Count(Day(2026, 12, 1), Day(2026, 12, 31), [new HolidayData(Day(2026, 12, 31), false, null)], []));
    }

    [Fact]
    public void Count_HolidayOnASunday_TakesNoExtraDay()
    {
        Assert.Equal(27,
            WorkingDays.Count(Day(2026, 12, 1), Day(2026, 12, 31), [new HolidayData(Day(2026, 12, 27), false, null)], []));
    }

    [Fact]
    public void Count_IncludesBothEnds()
    {
        Assert.Equal(1, WorkingDays.Count(Day(2026, 12, 15, 10), Day(2026, 12, 15), [], []));
    }

    //AppMimosiGe#16: 15 დეკემბრიდან (სამშაბათი) მოქმედი ბრძანებით შაბათი და კვირა ისვენებს
    [Theory]
    [InlineData(12, true)]
    [InlineData(13, false)]
    [InlineData(14, true)]
    [InlineData(19, false)]
    [InlineData(20, false)]
    [InlineData(21, true)]
    public void IsWorkingDay_FollowsTheOrderInForceOnThatDay(int day, bool expected)
    {
        WeekDaysOrderData[] orders = [new WeekDaysOrderData(Day(2026, 12, 15), [6, 7])];

        Assert.Equal(expected, WorkingDays.IsWorkingDay(Day(2026, 12, day, 9), [], orders));
    }

    //ბრძანებამ კვირა სამუშაო დღედ შეიძლება გამოაცხადოს და სხვა დღე დაასვენოს
    [Fact]
    public void IsWorkingDay_OrderWithAWorkingSunday_IsTrue()
    {
        WeekDaysOrderData[] orders = [new WeekDaysOrderData(Day(2026, 12, 1), [1])];

        Assert.True(WorkingDays.IsWorkingDay(Day(2026, 12, 6), [], orders));
        Assert.False(WorkingDays.IsWorkingDay(Day(2026, 12, 7), [], orders));
    }

    //რიგს მნიშვნელობა არ აქვს: ყოველთვის ბოლოს ამოქმედებული ბრძანება მოქმედებს, თავისი პირველივე დღიდან
    [Fact]
    public void IsWorkingDay_SeveralOrders_UsesTheLatestInForce()
    {
        WeekDaysOrderData[] orders =
        [
            new WeekDaysOrderData(Day(2026, 12, 12), [7]), new WeekDaysOrderData(Day(2026, 9, 1), [6, 7]),
            new WeekDaysOrderData(Day(2027, 1, 1), [1])
        ];

        Assert.False(WorkingDays.IsWorkingDay(Day(2026, 12, 5), [], orders));
        Assert.True(WorkingDays.IsWorkingDay(Day(2026, 12, 12), [], orders));
        Assert.True(WorkingDays.IsWorkingDay(Day(2026, 12, 14), [], orders));
    }

    //თვის შუაში ამოქმედება: 27 სამუშაო დღეს მხოლოდ 19 და 26 დეკემბრის შაბათები აკლდება
    [Fact]
    public void Count_OrderFromTheMiddleOfTheMonth_ChangesOnlyTheRest()
    {
        Assert.Equal(25,
            WorkingDays.Count(Day(2026, 12, 1), Day(2026, 12, 31), [],
                [new WeekDaysOrderData(Day(2026, 12, 15), [6, 7])]));
    }

    [Fact]
    public void Count_EmptyPeriod_IsZero()
    {
        Assert.Equal(0, WorkingDays.Count(Day(2026, 12, 16), Day(2026, 12, 15), [], []));
    }
}
