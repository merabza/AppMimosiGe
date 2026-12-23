using System;
using AppMimosiGe.Application.WeekDaysOrders;
using AppMimosiGe.Application.WeekDaysOrders.Models;
using Xunit;

namespace AppMimosiGe.Application.Tests.WeekDaysOrders;

//უწყისი: დარიცხვა 05.12.2026, გადარიცხვა 04.12.2026: ჩვეულებრივი კონტრაქტისთვის ნოემბრის ხელფასია, NextMonth-ისთვის
//დეკემბრის
public sealed class WeekDaysOrderLockTests
{
    private static readonly DateTime Issued = Day(2026, 9, 1);
    private static readonly PaidSalary November = new(Day(2026, 12, 5), Day(2026, 12, 4), false);
    private static readonly PaidSalary December = new(Day(2026, 12, 5), Day(2026, 12, 4), true);

    private static DateTime Day(int year, int month, int day) => new(year, month, day, 0, 0, 0, DateTimeKind.Unspecified);

    [Theory]
    [InlineData(2026, 9, 1, true)]
    [InlineData(2026, 11, 30, true)]
    [InlineData(2026, 12, 1, false)]
    public void Find_LocksWhenTheOrderActsInThePaidMonth(int year, int month, int day, bool locked)
    {
        PaidSalary? paid = WeekDaysOrderLock.Find(Day(year, month, day), Issued, [], [November]);

        Assert.Equal(locked ? November : null, paid);
    }

    [Theory]
    [InlineData(31, true)]
    [InlineData(1, true)]
    public void Find_NextMonthContract_LocksTheChargeMonth(int day, bool locked)
    {
        Assert.Equal(locked, WeekDaysOrderLock.Find(Day(2026, 12, day), Issued, [], [December]) is not null);
    }

    //ბრძანება შემდეგის ამოქმედებამდე მოქმედებს: 1 ნოემბრიდან სხვა ბრძანებაა, ამიტომ ნოემბრის ხელფასი მას არ ეხება
    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    public void Find_StopsAtTheNextOrder(int nextOrderDay, bool locked)
    {
        PaidSalary? paid = WeekDaysOrderLock.Find(Day(2026, 9, 1), Issued,
            [Day(2027, 5, 1), Day(2026, 11, nextOrderDay), Day(2026, 1, 1)], [November]);

        Assert.Equal(locked, paid is not null);
    }

    //ბრძანების გამოცემამდე გადარიცხულმა ხელფასმა ის ვერ გამოიყენა
    [Theory]
    [InlineData(4, true)]
    [InlineData(5, false)]
    public void Find_IgnoresSalaryTransferredBeforeTheIssueDate(int issueDay, bool locked)
    {
        PaidSalary? paid = WeekDaysOrderLock.Find(Day(2026, 9, 1), Day(2026, 12, issueDay), [], [November]);

        Assert.Equal(locked, paid is not null);
    }

    [Fact]
    public void Find_SeveralPaidSalaries_ReturnsTheEarliestTransfer()
    {
        var october = new PaidSalary(Day(2026, 11, 5), Day(2026, 11, 4), false);

        Assert.Equal(october, WeekDaysOrderLock.Find(Day(2026, 9, 1), Issued, [], [November, october]));
    }
}
