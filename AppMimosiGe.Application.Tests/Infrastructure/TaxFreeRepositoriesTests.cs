using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AppMimosiGe.Application.Salary.Models;
using AppMimosiGe.Application.SalaryOrders.Models;
using AppMimosiGe.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using MimosiGeCore.Domain.Models;
using MimosiGeDbPart.Db;
using Xunit;

namespace AppMimosiGe.Application.Tests.Infrastructure;

//AppMimosiGe#17. ადამიან 1-ის კონტრაქტებია 1 და 2, ადამიან 2-ის 3. უწყისები გადარიცხვის თარიღით: 1 (30.12.2026), 2 და 3
//(05.02.2027), 4 (05.03.2027), 5 (05.01.2028); ყველაში კონტრაქტ 1-ს 100 ლარი დაუბეგრავი აქვს, 3-ში კონტრაქტ 2-საც 10
public sealed class TaxFreeRepositoriesTests : IDisposable
{
    private readonly MimosiGeDbContext _context;
    private readonly SalaryOrdersRepository _orders;
    private readonly SalaryRepository _salary;

    public TaxFreeRepositoriesTests()
    {
        DbContextOptions<MimosiGeDbContext> options = new DbContextOptionsBuilder<MimosiGeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        _context = new MimosiGeDbContext(options, true);
        _context.RsCountries.Add(new RsCountry { Id = 1, Code = "268", CountryName = "Georgia" });
        _context.Humans.AddRange(Person(1), Person(2));
        _context.TeacherContracts.AddRange(Contract(1, 1), Contract(2, 1), Contract(3, 2));
        _context.SalaryOrders.AddRange(Order(1, 1, ESalaryOrderType.TaxFreeMinimum, Day(2027, 1, 1), 6000m),
            Order(2, 2, ESalaryOrderType.TaxFreeMinimumCancellation, Day(2027, 3, 1), null),
            Order(3, 3, ESalaryOrderType.TaxFreeMinimum, Day(2027, 2, 1), 3000m),
            Order(4, 1, ESalaryOrderType.Assignment, Day(2027, 1, 1), null));
        _context.SalaryHeaders.AddRange(Header(1, Day(2026, 12, 30)), Header(2, Day(2027, 2, 5)),
            Header(3, Day(2027, 2, 5)), Header(4, Day(2027, 3, 5)), Header(5, Day(2028, 1, 5)));
        _context.SalaryLines.AddRange(Enumerable.Range(1, 5).Select(x => Line(x, x, 1, 100m)));
        _context.SalaryLines.AddRange(Line(6, 3, 2, 10m), Line(7, 4, 3, 0m));
        //carcass SaveChangesAsync needs a domain events dispatcher the design-time constructor does not set,
        //so test data is saved synchronously
        _context.SaveChanges();
        _context.ChangeTracker.Clear();
        _orders = new SalaryOrdersRepository(_context);
        _salary = new SalaryRepository(_context);
    }

    public void Dispose()
    {
        _context.Dispose();
    }

    private void AddAndSave(params object[] entities)
    {
        _context.AddRange(entities);
        _context.SaveChanges();
        _context.ChangeTracker.Clear();
    }

    private static DateTime Day(int year, int month, int day) => new(year, month, day, 0, 0, 0, DateTimeKind.Unspecified);

    private static Human Person(int id) =>
        new() { HumId = id, LastName = $"Last{id}", FirstName = "Ann", PersonalId = $"0100000000{id}" };

    private static TeacherContract Contract(int id, int humanId) =>
        new()
        {
            Id = id,
            ContractNumber = $"T{id}",
            ContractDate = Day(2026, 9, 1),
            TeacherHumanId = humanId,
            RsCountryId = 1
        };

    private static SalaryOrder Order(int id, int contractId, ESalaryOrderType orderType, DateTime orderDate,
        decimal? amount) =>
        new()
        {
            Id = id,
            OrderType = orderType,
            NumberYear = 27,
            Number = id,
            IssueDate = orderDate,
            OrderDate = orderDate,
            TeacherContractId = contractId,
            TaxFreeAmount = amount,
            OrganizationName = "ორგანიზაცია",
            SignerTitle = "დირექტორი",
            SignerName = "ხელმომწერი",
            CreatedByUserName = "accountant"
        };

    //ხელფასის თვე გადარიცხვის წინა თვეა, ერთი დღის უწყისებს კი ID ანსხვავებს
    private static SalaryHeader Header(int id, DateTime transferDate) =>
        new() { ShId = id, ShSalaryMonth = Day(2026, id, 1), ShChargeDate = transferDate, ShTransferDate = transferDate };

    private static SalaryLine Line(int id, int headerId, int contractId, decimal taxFreeAmount) =>
        new() { SaId = id, ShId = headerId, TeacherContractId = contractId, SaTaxFreeAmount = taxFreeAmount };

    [Fact]
    public async Task GetTaxFreeOrders_ReturnsTheOrdersEffectiveByTheTransferDate()
    {
        List<TaxFreeOrderData> february = await _salary.GetTaxFreeOrders(Day(2027, 2, 1));
        List<TaxFreeOrderData> march = await _salary.GetTaxFreeOrders(Day(2027, 3, 1));

        Assert.Equal([
            new TaxFreeOrderData(1, 1, Day(2027, 1, 1), 6000m), new TaxFreeOrderData(3, 2, Day(2027, 2, 1), 3000m)
        ], february.OrderBy(x => x.OrderId));
        Assert.Equal(new TaxFreeOrderData(2, 1, Day(2027, 3, 1), 0m), march.Single(x => x.OrderId == 2));
    }

    //წინა წლის უწყისი არ ითვლება, იმავე დღისას კი ნაკლები ID-ისა
    [Theory]
    [InlineData(1, 2026, 12, 30, "0")]
    [InlineData(2, 2027, 2, 5, "0")]
    [InlineData(3, 2027, 2, 5, "100")]
    [InlineData(4, 2027, 3, 5, "210")]
    [InlineData(5, 2028, 1, 5, "0")]
    public async Task GetUsedTaxFreeAmounts_SumsTheEarlierStatementsOfTheTransferYear(int shId, int year, int month,
        int day, string expected)
    {
        Dictionary<int, decimal> used = await _salary.GetUsedTaxFreeAmounts(shId, Day(year, month, day));

        Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture),
            used.GetValueOrDefault(1));
        Assert.DoesNotContain(2, used.Keys);
    }

    //წელი 1 იანვრის ჩათვლით იწყება და შემდეგი წლის 1 იანვარს აღარ მოიცავს
    [Fact]
    public async Task TransferOnTheFirstOfJanuary_BelongsToTheYearItStarts()
    {
        // Arrange
        AddAndSave(Header(6, Day(2027, 1, 1)), Header(7, Day(2028, 1, 1)), Line(8, 6, 1, 7m), Line(9, 7, 1, 7m));

        // Act
        Dictionary<int, decimal> used = await _salary.GetUsedTaxFreeAmounts(2, Day(2027, 2, 5));
        List<DateTime> laterMonths = await _salary.GetLaterCountedMonths(4, Day(2027, 3, 5), [1]);

        // Assert
        Assert.Equal(7m, used[1]);
        Assert.Empty(laterMonths);
    }

    [Fact]
    public async Task GetLaterCountedMonths_AreTheLaterStatementsOfTheYearWithLinesOfThePeople()
    {
        Assert.Equal([Day(2026, 3, 1), Day(2026, 4, 1)],
            await _salary.GetLaterCountedMonths(2, Day(2027, 2, 5), [1]));
        Assert.Equal([Day(2026, 4, 1)], await _salary.GetLaterCountedMonths(2, Day(2027, 2, 5), [2]));
        Assert.Empty(await _salary.GetLaterCountedMonths(4, Day(2027, 3, 5), [1, 2]));
    }

    [Fact]
    public async Task GetTaxFreeOrdersOfEmployee_ReturnsTheOrdersOfAllContractsOfThePerson()
    {
        Assert.Equal([
            new EmployeeTaxFreeOrder(1, "27.1", ESalaryOrderType.TaxFreeMinimum, Day(2027, 1, 1)),
            new EmployeeTaxFreeOrder(2, "27.2", ESalaryOrderType.TaxFreeMinimumCancellation, Day(2027, 3, 1))
        ], await _orders.GetTaxFreeOrdersOfEmployee(2));
    }

    [Fact]
    public async Task TaxFreeAmount_IsReadEverywhere()
    {
        Assert.Equal(6000m, (await _orders.GetOrder(1, Day(2027, 1, 1)))!.TaxFreeAmount);
        Assert.Equal(6000m, (await _orders.GetPrint(1))!.TaxFreeAmount);
        Assert.Equal(6000m, (await _orders.GetOrders(Day(2027, 1, 1))).Single(x => x.Id == 1).TaxFreeAmount);
        Assert.Equal(100m, Assert.Single((await _salary.GetHeader(2))!.Lines).SaTaxFreeAmount);
        Assert.Equal(100m, Assert.Single(await _salary.GetDeclarationFileRows(Day(2026, 12, 1), Day(2027, 1, 1)))
            .TaxFreeAmount);
    }
}
