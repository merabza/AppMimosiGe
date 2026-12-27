using System;
using System.Linq;
using System.Reflection;
using AppMimosiGeShared.Contracts.Errors;
using SystemTools.SharedKernel;
using Xunit;

namespace AppMimosiGe.Application.Tests.Salary;

public sealed class SalaryErrorsTests
{
    [Fact]
    public void ErrorProperties_HaveTheirNamesAsCodesAndDistinctTexts()
    {
        PropertyInfo[] properties = typeof(SalaryErrors).GetProperties(BindingFlags.Public | BindingFlags.Static);

        Assert.All(properties, p =>
        {
            var error = (Error)p.GetValue(null)!;
            Assert.Equal(p.Name, error.Code);
            Assert.NotEmpty(error.Description);
        });
        Assert.Distinct(properties.Select(p => ((Error)p.GetValue(null)!).Description));
    }

    //D229: თანამშრომლები წერტილმძიმით
    [Fact]
    public void ManualPartDuplicatesOrder_NamesTheEmployees()
    {
        Error error = SalaryErrors.ManualPartDuplicatesOrder(["first", "second"]);

        Assert.Equal((nameof(SalaryErrors.ManualPartDuplicatesOrder), ErrorType.Conflict), (error.Code, error.Type));
        Assert.StartsWith("უწყისი არ დაითვლება: ", error.Description, StringComparison.Ordinal);
        Assert.EndsWith("მდგენელიც: first; second. ჯერ ხელით ჩაწერილი მდგენელი წაშალეთ", error.Description,
            StringComparison.Ordinal);
    }
}
