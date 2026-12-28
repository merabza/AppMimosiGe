using System;
using System.Collections.Generic;
using AppMimosiGe.Application.Salary.Models;
using Xunit;

namespace AppMimosiGe.Application.Tests.Salary;

public sealed class TaxFreeMinimumTests
{
    private static TaxFreeOrderData Order(int id, int human, int month, decimal amount) =>
        new(id, human, new DateTime(2027, month, 1, 0, 0, 0, DateTimeKind.Unspecified), amount);

    [Fact]
    public void OrdersInForce_AreTheLatestOfEachPerson()
    {
        Dictionary<int, TaxFreeOrderData> result = TaxFreeMinimum.OrdersInForce([
            Order(3, 1, 6, 0m), Order(1, 1, 1, 6000m), Order(2, 2, 2, 3000m)
        ]);

        Assert.Equal(2, result.Count);
        Assert.Equal((3, 2), (result[1].OrderId, result[2].OrderId));
    }

    //შემცირებული ლიმიტი უკვე გამოყენებულზე ნაკლებია: ნაშთი უარყოფითი არ ხდება
    [Fact]
    public void Remaining_IsTheYearAmountWithoutTheUsedOne()
    {
        var orders = new Dictionary<int, TaxFreeOrderData>
        {
            [1] = Order(1, 1, 1, 6000m), [2] = Order(2, 2, 1, 1000m), [3] = Order(3, 3, 1, 500m)
        };

        Dictionary<int, decimal> result = TaxFreeMinimum.Remaining(orders,
            new Dictionary<int, decimal> { [1] = 4900m, [2] = 2450m, [7] = 10m });

        Assert.Equal(new Dictionary<int, decimal> { [1] = 1100m, [2] = 0m, [3] = 500m }, result);
    }
}
