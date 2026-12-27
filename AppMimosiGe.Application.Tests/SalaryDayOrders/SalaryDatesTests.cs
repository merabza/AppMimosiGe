using System;
using System.Collections.Generic;
using System.Globalization;
using AppMimosiGe.Application.GroupOrders.Models;
using AppMimosiGe.Application.Salary.Models;
using AppMimosiGe.Application.SalaryDayOrders.Models;
using MimosiGeCore.Domain.Models;
using Xunit;

namespace AppMimosiGe.Application.Tests.SalaryDayOrders;

public sealed class SalaryDatesTests
{
    private static readonly int[] Weekend = [6, 7];

    private static DateTime Date(string date) => DateTime.Parse(date, CultureInfo.InvariantCulture);

    private static SalaryDayOrderData Order(int id, string orderDate, int salaryDay) =>
        new(id, new OrderNumber(26, id), Date(orderDate), Date(orderDate), salaryDay, ESalaryMonthKind.Previous,
            Weekend, []);

    [Theory]
    [InlineData("2026-11-01", 5, "2026-12-05")]
    [InlineData("2026-12-01", 5, "2027-01-05")]
    //მოკლე თვეში თვის ბოლო დღე
    [InlineData("2027-01-01", 31, "2027-02-28")]
    [InlineData("2028-01-01", 30, "2028-02-29")]
    [InlineData("2027-03-01", 31, "2027-04-30")]
    [InlineData("2027-02-01", 31, "2027-03-31")]
    //თვის შუა დღეც იმ თვეს ნიშნავს
    [InlineData("2026-11-30", 1, "2026-12-01")]
    public void ChargeDate_IsTheSalaryDayOfTheNextMonth(string month, int salaryDay, string expected)
    {
        Assert.Equal(Date(expected), SalaryDates.ChargeDate(Date(month), salaryDay));
    }

    //2026-12-05 შაბათია (issue-ის მაგალითი), 06 კვირა, 07 ორშაბათი
    [Theory]
    [InlineData("2026-12-05", "2026-12-04")]
    [InlineData("2026-12-06", "2026-12-04")]
    [InlineData("2026-12-07", "2026-12-07")]
    public void TransferDate_IsTheNearestEarlierOfficialWorkingDay(string chargeDate, string expected)
    {
        Assert.Equal(Date(expected), SalaryDates.TransferDate(Date(chargeDate), Weekend, []));
    }

    //1 და 2 იანვარი უქმეა, 3 იანვარი 2027 კვირაა: 31 დეკემბერი
    [Fact]
    public void TransferDate_SkipsOfficialHolidays()
    {
        List<HolidayData> holidays =
            [new(Date("2020-01-01"), true, null), new(Date("2020-01-02"), true, null)];

        Assert.Equal(Date("2026-12-31"), SalaryDates.TransferDate(Date("2027-01-03"), Weekend, holidays));
    }

    [Fact]
    public void TransferDate_WithoutNonWorkingDays_IsTheChargeDate()
    {
        Assert.Equal(Date("2026-12-05"), SalaryDates.TransferDate(Date("2026-12-05"), [], []));
    }

    //ბრძანება 1: 5 რიცხვი 2026-09-01-დან; 2: 10 რიცხვი 2026-12-08-დან. ნოემბრის ხელფასი 10 დეკემბერს უკვე მე-2-ით
    [Theory]
    [InlineData("2026-07-01", null)]
    [InlineData("2026-08-01", 1)]
    [InlineData("2026-10-01", 1)]
    [InlineData("2026-11-01", 2)]
    [InlineData("2027-05-01", 2)]
    public void InForce_IsTheLatestOrderEffectiveByItsOwnChargeDate(string month, int? expectedId)
    {
        SalaryDayOrderData[] orders = [Order(2, "2026-12-08", 10), Order(1, "2026-09-01", 5)];

        Assert.Equal(expectedId, SalaryDates.InForce(orders, Date(month))?.Id);
    }

    //მოქმედების პირველი დღე დარიცხვის დღეს ემთხვევა: ბრძანება უკვე მოქმედებს, ერთი დღით გვიან კი აღარ
    [Theory]
    [InlineData("2026-12-05", 1)]
    [InlineData("2026-12-06", null)]
    public void InForce_CountsTheChargeDateItself(string orderDate, int? expectedId)
    {
        Assert.Equal(expectedId, SalaryDates.InForce([Order(1, orderDate, 5)], Date("2026-11-01"))?.Id);
    }

    [Fact]
    public void FindPaidHeader_ReturnsTheEarliestPaidHeaderOfTheOrdersPeriod()
    {
        SalaryDayOrderData[] orders = [Order(1, "2026-09-01", 5), Order(2, "2026-12-08", 10), Order(3, "2027-03-01", 5)];
        var october = new PaidSalaryHeader(Date("2026-10-01"), Date("2026-11-05"), Date("2026-11-05"));
        var september = new PaidSalaryHeader(Date("2026-09-01"), Date("2026-10-05"), Date("2026-10-05"));
        var november = new PaidSalaryHeader(Date("2026-11-01"), Date("2026-12-10"), Date("2026-12-10"));
        PaidSalaryHeader[] headers = [october, september, november];

        Assert.Same(september, SalaryDayOrderLock.FindPaidHeader(1, orders, headers));
        Assert.Same(november, SalaryDayOrderLock.FindPaidHeader(2, orders, headers));
        Assert.Null(SalaryDayOrderLock.FindPaidHeader(3, orders, headers));
    }
}
