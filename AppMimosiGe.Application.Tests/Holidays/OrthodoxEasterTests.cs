using System;
using AppMimosiGe.Application.Holidays.Models;
using Xunit;

namespace AppMimosiGe.Application.Tests.Holidays;

public sealed class OrthodoxEasterTests
{
    [Theory]
    [InlineData(2000, 4, 30)]
    [InlineData(2010, 4, 4)]
    [InlineData(2013, 5, 5)]
    [InlineData(2021, 5, 2)]
    [InlineData(2024, 5, 5)]
    [InlineData(2025, 4, 20)]
    [InlineData(2026, 4, 12)]
    [InlineData(2027, 5, 2)]
    [InlineData(2028, 4, 16)]
    public void DateOf_KnownYears(int year, int month, int day)
    {
        Assert.Equal(new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Unspecified), OrthodoxEaster.DateOf(year));
    }

    [Fact]
    public void DateOf_IsAlwaysASundayBetween4AprilAnd8May()
    {
        for (int year = 1918; year < 2100; year++)
        {
            DateTime easter = OrthodoxEaster.DateOf(year);

            Assert.Equal(DayOfWeek.Sunday, easter.DayOfWeek);
            Assert.InRange(easter, new DateTime(year, 4, 4, 0, 0, 0, DateTimeKind.Unspecified),
                new DateTime(year, 5, 8, 0, 0, 0, DateTimeKind.Unspecified));
        }
    }
}
