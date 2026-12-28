using System;
using System.Collections.Generic;
using AppMimosiGe.Application.Balances.Models;
using AppMimosiGe.Application.Salary.Models;
using Xunit;

namespace AppMimosiGe.Application.Tests.Salary;

//მოსწავლე 5-ს ორი კონტრაქტი აქვს (10 და 11), მოსწავლე 6-ს ერთი (12); გაკვეთილი 25 ლარია (100 / 4 სთ)
public sealed class TuitionDebtsTests
{
    private static readonly DateTime ChargeDate = Day(2027, 1, 5);

    private static readonly Dictionary<int, int> StudentByContract = new() { [10] = 5, [11] = 5, [12] = 6 };

    private static DateTime Day(int year, int month, int day, int hour = 0) =>
        new(year, month, day, hour, 0, 0, DateTimeKind.Unspecified);

    private static ChargeData Lesson(int contractId, DateTime date, decimal fee = 100m) =>
        new(1, contractId, date, "Course", fee, 4f, 1f);

    private static PaymentData Payment(int contractId, DateTime date, decimal amount) =>
        new(1, contractId, date, null, amount);

    //5 იანვრის დარიცხვაზე 5 თებერვლის გაკვეთილი ითვლება, 6 თებერვლისა აღარ
    [Fact]
    public void Calculate_IncludesTheWholeDayOneMonthAfterTheCharge()
    {
        Dictionary<int, decimal> debts = TuitionDebts.Calculate(
            [Lesson(10, Day(2027, 2, 5, 18)), Lesson(10, Day(2027, 2, 6))], [], StudentByContract, ChargeDate);

        Assert.Equal(25m, debts[5]);
    }

    [Fact]
    public void Calculate_SumsAllContractsOfTheStudentAndSeparatesTheStudents()
    {
        // Act
        Dictionary<int, decimal> debts = TuitionDebts.Calculate(
            [Lesson(10, Day(2026, 5, 1)), Lesson(11, Day(2027, 1, 10)), Lesson(12, Day(2027, 1, 10))],
            [Payment(10, Day(2026, 5, 2), 10m)], StudentByContract, ChargeDate);

        // Assert
        Assert.Equal(40m, debts[5]);
        Assert.Equal(25m, debts[6]);
    }

    [Fact]
    public void Calculate_PrepaidStudent_HasNoDebt()
    {
        Dictionary<int, decimal> debts = TuitionDebts.Calculate([Lesson(10, Day(2027, 1, 10))],
            [Payment(11, Day(2026, 12, 1), 30m)], StudentByContract, ChargeDate);

        Assert.Equal(0m, debts[5]);
    }

    //10 / 4 / … პერიოდული წილადი თეთრამდე ზემოთ მრგვალდება, რომ ვალი არ დარჩეს
    [Fact]
    public void Calculate_RoundsUpToTetri()
    {
        Dictionary<int, decimal> debts = TuitionDebts.Calculate([Lesson(10, Day(2027, 1, 10), 100.01m)], [],
            StudentByContract, ChargeDate);

        Assert.Equal(25.01m, debts[5]);
    }

    //31 იანვრიდან ერთ თვეში 28 თებერვალია
    [Fact]
    public void HorizonEnd_EndOfTheMonth_IsTheDayAfterTheLastDayOfTheNextMonth()
    {
        Assert.Equal(Day(2027, 3, 1), TuitionDebts.HorizonEnd(Day(2027, 1, 31)));
    }
}
