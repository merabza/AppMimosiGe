using System;
using System.Linq;
using System.Reflection;
using AppMimosiGeShared.Contracts.Errors;
using SystemTools.SharedKernel;
using Xunit;

namespace AppMimosiGe.Application.Tests.SalaryDayOrders;

public sealed class SalaryDayOrderErrorsTests
{
    private static DateTime Day(int day) => new(2026, 12, day, 0, 0, 0, DateTimeKind.Unspecified);

    [Fact]
    public void ErrorProperties_HaveTheirNamesAsCodesAndDistinctTexts()
    {
        PropertyInfo[] properties =
            typeof(SalaryDayOrderErrors).GetProperties(BindingFlags.Public | BindingFlags.Static);

        Assert.All(properties, p =>
        {
            var error = (Error)p.GetValue(null)!;
            Assert.Equal(p.Name, error.Code);
            Assert.NotEmpty(error.Description);
        });
        Assert.Distinct(properties.Select(p => ((Error)p.GetValue(null)!).Description));
    }

    //მომხმარებელი ზუსტად ამ ტექსტს ხედავს (AppMimosiGe#15-ის მოთხოვნა)
    [Fact]
    public void CurrentMonthIsNotSupported_HasTheRequiredText()
    {
        Assert.Equal("მიმდინარე თვით დარიცხვა არ შეიძლება",
            SalaryDayOrderErrors.CurrentMonthIsNotSupported.Description);
    }

    [Fact]
    public void SalaryDayOrderIsLocked_NamesTheDatesOfThePaidStatement()
    {
        Error error = SalaryDayOrderErrors.SalaryDayOrderIsLocked(Day(5), Day(4));

        Assert.Equal((nameof(SalaryDayOrderErrors.SalaryDayOrderIsLocked), ErrorType.Conflict),
            (error.Code, error.Type));
        Assert.Contains("დარიცხვა 05.12.2026, გადარიცხვა 04.12.2026", error.Description, StringComparison.Ordinal);
    }
}
