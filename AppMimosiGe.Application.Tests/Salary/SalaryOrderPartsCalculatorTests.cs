using System;
using System.Collections.Generic;
using System.Linq;
using AppMimosiGe.Application.Salary.Models;
using Xunit;

namespace AppMimosiGe.Application.Tests.Salary;

//უწყისი 05.01.2027 დეკემბრის ხელფასს იხდის (NextMonth-ის კონტრაქტს იანვრისას). 2026 წლის დეკემბერში 27 სამუშაო დღეა
//(კვირები 6, 13, 20, 27). დანიშვნის დარიცხული 1250-ია, ანუ N = 1000
public sealed class SalaryOrderPartsCalculatorTests
{
    private const int Contract = 1;
    private const int NextMonthContract = 2;
    private const int SalaryType = 8;

    private static readonly DateTime ChargeDate = Day(2027, 1, 5);

    private static readonly Dictionary<int, SalaryContractData> Contracts = new()
    {
        [Contract] = new SalaryContractData(Contract, true, false, false),
        [NextMonthContract] = new SalaryContractData(NextMonthContract, true, false, true)
    };

    private static DateTime Day(int year, int month, int day) => new(year, month, day, 0, 0, 0, DateTimeKind.Unspecified);

    private static SalaryAssignmentData Assignment(DateTime start, int orderId = 7, int contractId = Contract,
        int? removalOrderId = null, DateTime? removalDate = null, DateTime? contractEndDate = null) =>
        new(orderId, contractId, SalaryType, start, 1250m, removalOrderId, removalDate, contractEndDate);

    private static SalaryOrderPartsResult Calculate(IReadOnlyList<SalaryAssignmentData> assignments,
        IReadOnlyCollection<HolidayData>? holidays = null, DateTime? chargeDate = null,
        IReadOnlyCollection<WeekDaysOrderData>? weekDaysOrders = null) =>
        SalaryOrderPartsCalculator.Calculate(chargeDate ?? ChargeDate, assignments, Contracts, holidays ?? [],
            weekDaysOrders ?? []);

    [Fact]
    public void Calculate_WholeMonth_GivesTheMonthlyNetBase()
    {
        SalaryOrderPartsResult result = Calculate([Assignment(Day(2026, 11, 1))]);

        Assert.Equal([new CalculatedSalaryOrderPart(7, Contract, SalaryType, 1000m)], result.Parts);
        Assert.Equal([7], result.UsedOrderIds);
    }

    //გაკვეთილების ხელფასის მსგავსად მდგენელი მხოლოდ თვის 5 რიცხვის უწყისშია
    [Fact]
    public void Calculate_ChargeDateOtherThanTheFifth_GivesNothing()
    {
        SalaryOrderPartsResult result = Calculate([Assignment(Day(2026, 11, 1))], chargeDate: Day(2027, 1, 6));

        Assert.Empty(result.Parts);
        Assert.Empty(result.UsedOrderIds);
    }

    //AppMimosiGe#16: 15 დეკემბრიდან შაბათიც ისვენებს: თვეში 25 სამუშაო დღეა, 15–31 დეკემბერს 13
    [Fact]
    public void Calculate_WeekDaysOrder_ChangesTheWorkingDays()
    {
        SalaryOrderPartsResult result = Calculate([Assignment(Day(2026, 12, 15))],
            weekDaysOrders: [new WeekDaysOrderData(Day(2026, 12, 15), [6, 7])]);

        Assert.Equal(520m, Assert.Single(result.Parts).Amount);
    }

    //15–31 დეკემბერი: 15 სამუშაო დღე (კვირები 20, 27)
    [Fact]
    public void Calculate_StartInTheMonth_IsProratedByWorkingDays()
    {
        SalaryOrderPartsResult result = Calculate([Assignment(Day(2026, 12, 15))]);

        Assert.Equal(555.5556m, Assert.Single(result.Parts).Amount);
    }

    [Fact]
    public void Calculate_StartAfterTheMonth_GivesNothing()
    {
        SalaryOrderPartsResult result = Calculate([Assignment(Day(2027, 1, 1))]);

        Assert.Empty(result.Parts);
        Assert.Empty(result.UsedOrderIds);
    }

    //მოხსნის თარიღი პირველი დღეა ხელფასის გარეშე: 1–14 დეკემბერი, 12 სამუშაო დღე (კვირები 6, 13)
    [Fact]
    public void Calculate_RemovalInTheMonth_IsProratedAndUsesBothOrders()
    {
        SalaryOrderPartsResult result =
            Calculate([Assignment(Day(2026, 11, 1), removalOrderId: 9, removalDate: Day(2026, 12, 15))]);

        Assert.Equal(444.4444m, Assert.Single(result.Parts).Amount);
        Assert.Equal([7, 9], result.UsedOrderIds);
    }

    [Fact]
    public void Calculate_RemovalOnTheFirstDay_GivesNothingButUsesTheRemoval()
    {
        SalaryOrderPartsResult result =
            Calculate([Assignment(Day(2026, 11, 1), removalOrderId: 9, removalDate: Day(2026, 12, 1))]);

        Assert.Empty(result.Parts);
        Assert.Equal([9], result.UsedOrderIds);
    }

    //ძველი მოხსნა ყოველ მომდევნო თვეს ხელფასს აქრობს, ამიტომ ყველა მომდევნო უწყისი მისით ითვლება (D230)
    [Fact]
    public void Calculate_EarlierRemoval_UsesTheRemoval()
    {
        SalaryOrderPartsResult result =
            Calculate([Assignment(Day(2026, 10, 1), removalOrderId: 9, removalDate: Day(2026, 11, 1))]);

        Assert.Empty(result.Parts);
        Assert.Equal([9], result.UsedOrderIds);
    }

    //1–30 დეკემბერი, 26 სამუშაო დღე
    [Fact]
    public void Calculate_RemovalOnTheLastDay_DoesNotPayTheLastDay()
    {
        SalaryOrderPartsResult result =
            Calculate([Assignment(Day(2026, 11, 1), removalOrderId: 9, removalDate: Day(2026, 12, 31))]);

        Assert.Equal(962.963m, Assert.Single(result.Parts).Amount);
        Assert.Equal([7, 9], result.UsedOrderIds);
    }

    [Fact]
    public void Calculate_StartOnTheLastDay_PaysOneDay()
    {
        SalaryOrderPartsResult result = Calculate([Assignment(Day(2026, 12, 31))]);

        Assert.Equal(37.037m, Assert.Single(result.Parts).Amount);
    }

    //თვეში სამუშაო დღე არ არის: არასრული თვის ხელფასი ვერ იყოფა
    [Fact]
    public void Calculate_PartOfAMonthWithoutWorkingDays_GivesNothing()
    {
        SalaryOrderPartsResult result = Calculate([Assignment(Day(2026, 12, 15))],
            [.. Enumerable.Range(1, 31).Select(day => new HolidayData(Day(2026, 12, day), false, null))]);

        Assert.Empty(result.Parts);
        Assert.Empty(result.UsedOrderIds);
    }

    [Fact]
    public void Calculate_LaterRemoval_DoesNotUseTheRemoval()
    {
        SalaryOrderPartsResult result =
            Calculate([Assignment(Day(2026, 11, 1), removalOrderId: 9, removalDate: Day(2027, 1, 1))]);

        Assert.Equal(1000m, Assert.Single(result.Parts).Amount);
        Assert.Equal([7], result.UsedOrderIds);
    }

    //კონტრაქტის დასრულების დღე ბოლო ანაზღაურებადი დღეა: 1–15 დეკემბერი, 13 სამუშაო დღე
    [Fact]
    public void Calculate_ContractEndInTheMonth_IsProrated()
    {
        SalaryOrderPartsResult result = Calculate([Assignment(Day(2026, 11, 1), contractEndDate: Day(2026, 12, 15))]);

        Assert.Equal(481.4815m, Assert.Single(result.Parts).Amount);
    }

    //კონტრაქტი თვემდე დასრულდა: მოხსნის გარეშეც ხელფასი არ იქნებოდა, ამიტომ მოხსნა არ გამოიყენება
    [Fact]
    public void Calculate_ContractEndedBeforeTheMonth_GivesNothingAndDoesNotUseTheRemoval()
    {
        SalaryOrderPartsResult result = Calculate([
            Assignment(Day(2026, 11, 1), removalOrderId: 9, removalDate: Day(2026, 12, 10),
                contractEndDate: Day(2026, 11, 30))
        ]);

        Assert.Empty(result.Parts);
        Assert.Empty(result.UsedOrderIds);
    }

    //31 დეკემბერი არასამუშაოა: თვეში 26 სამუშაო დღეა, 15–31-ში 14
    [Fact]
    public void Calculate_Holidays_AreNotWorkingDays()
    {
        SalaryOrderPartsResult result = Calculate([Assignment(Day(2026, 12, 15))],
            [new HolidayData(Day(2026, 12, 31), false, null)]);

        Assert.Equal(538.4615m, Assert.Single(result.Parts).Amount);
    }

    //NextMonth-ის კონტრაქტს იმავე (იანვრის) თვის ხელფასი ეკუთვნის
    [Fact]
    public void Calculate_NextMonthContract_UsesTheChargeDateMonth()
    {
        SalaryOrderPartsResult result = Calculate([
            Assignment(Day(2027, 1, 1), 7, NextMonthContract), Assignment(Day(2027, 1, 1), 8)
        ]);

        Assert.Equal([new CalculatedSalaryOrderPart(7, NextMonthContract, SalaryType, 1000m)], result.Parts);
    }

    [Fact]
    public void Calculate_UnknownContract_IsSkipped()
    {
        SalaryOrderPartsResult result = Calculate([Assignment(Day(2026, 11, 1), contractId: 99)]);

        Assert.Empty(result.Parts);
    }

    //ერთ ადამიანს რამდენიმე ხელფასი შეიძლება ჰქონდეს: თითო ბრძანება თავის მდგენელს ქმნის, ბრძანებების რიგით
    [Fact]
    public void Calculate_SeveralOrdersOfOneContract_GiveOnePartEach()
    {
        SalaryOrderPartsResult result = Calculate([Assignment(Day(2026, 12, 15), 12), Assignment(Day(2026, 11, 1), 7)]);

        Assert.Equal([(7, 1000m), (12, 555.5556m)], result.Parts.Select(p => (p.SalaryOrderId, p.Amount)));
        Assert.Equal([7, 12], result.UsedOrderIds);
    }
}
