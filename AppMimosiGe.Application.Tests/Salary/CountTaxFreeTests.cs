using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.Balances;
using AppMimosiGe.Application.LessonGenerator.GenerateGroupsLessons;
using AppMimosiGe.Application.Salary;
using AppMimosiGe.Application.Salary.CountSalary;
using AppMimosiGe.Application.Salary.Models;
using AppMimosiGeShared.Contracts.V1.Responses;
using MimosiGeCore.Domain.Models;
using Moq;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.Domain.Abstractions;
using SystemTools.SharedKernel;
using Xunit;

namespace AppMimosiGe.Application.Tests.Salary;

//AppMimosiGe#17. უწყისი 2: დარიცხვა 05.04.2027, გადარიცხვა 02.04.2027. კონტრაქტი 1 (ადამიანი 11) და ინდ. მეწარმე 3
//(ადამიანი 13), ორივეს ხელით ჩაწერილი დანამატი 2000 აქვს
public sealed class CountTaxFreeTests
{
    private const int Addition = 3;
    private static readonly DateTime TransferDate = Day(4, 2);

    private readonly SalaryHeader _header = new()
    {
        ShId = 2, ShSalaryMonth = Day(3, 1), ShChargeDate = Day(4, 5), ShTransferDate = TransferDate
    };

    private readonly Mock<ISalaryRepository> _repository = new();

    public CountTaxFreeTests()
    {
        _header.SalaryParts.Add(new SalaryPart { SpId = 1, TeacherContractId = 1, SalaryPartTypeId = Addition, SpAmount = 2000m });
        _header.SalaryParts.Add(new SalaryPart { SpId = 2, TeacherContractId = 3, SalaryPartTypeId = Addition, SpAmount = 2000m });
        _repository.Setup(r => r.GetHeaderWithDataForChange(2, It.IsAny<CancellationToken>())).ReturnsAsync(_header);
        _repository.Setup(r => r.GetContracts(It.IsAny<CancellationToken>())).ReturnsAsync([
            new SalaryContractData(1, true, false, false, 11), new SalaryContractData(2, true, false, false, 12),
            new SalaryContractData(3, false, true, false, 13)
        ]);
        _repository.Setup(r => r.GetSalaryAssignments(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _repository.Setup(r => r.GetHolidays(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _repository.Setup(r => r.GetTuitionOrders(It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _repository.Setup(r => r.GetLessonRows(It.IsAny<DateTime>(), It.IsAny<DateTime>(),
            It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _repository.Setup(r => r.GetOperationMonths(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _repository.Setup(r => r.GetHourRates(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, decimal>());
        _repository.Setup(r => r.GetPartTypeCountPlaces(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, int?> { [Addition] = 1 });
        _repository.Setup(r => r.GetSalaryPaymentsForChange(It.IsAny<int>(), It.IsAny<DateTime>(),
            It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _repository.Setup(r => r.RemoveLine(It.IsAny<SalaryLine>()))
            .Callback((SalaryLine l) => _header.SalaryLines.Remove(l));
        _repository.Setup(r => r.GetTaxFreeOrders(TransferDate, It.IsAny<CancellationToken>())).ReturnsAsync([
            new TaxFreeOrderData(50, 11, Day(1, 1), 6000m), new TaxFreeOrderData(51, 12, Day(1, 1), 6000m),
            new TaxFreeOrderData(52, 13, Day(1, 1), 6000m)
        ]);
        _repository.Setup(r => r.GetUsedTaxFreeAmounts(2, TransferDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, decimal> { [11] = 4900m });
        _repository.Setup(r => r.GetLaterCountedMonths(2, TransferDate,
            It.Is<IReadOnlyCollection<int>>(x => x.Count == 1 && x.Contains(11)), It.IsAny<CancellationToken>()))
            .ReturnsAsync([Day(4, 1), Day(5, 1)]);
    }

    private static DateTime Day(int month, int day) => new(2027, month, day, 0, 0, 0, DateTimeKind.Unspecified);

    private Task<Result<SalaryCountResponse>> Count() =>
        new CountSalaryCommandHandler(_repository.Object, Mock.Of<IBalancesRepository>(),
            Mock.Of<ICommandHandler<GenerateGroupsLessonsCommand, LessonsGenerationResponse>>(),
            Mock.Of<IUnitOfWork>()).Handle(new CountSalaryCommand(2), CancellationToken.None);

    private SalaryLine Line(int contractId) => _header.SalaryLines.Single(x => x.TeacherContractId == contractId);

    //ნაშთი 1100: (2450 − 1100) × 20% = 270. უწყისს მხოლოდ იმ ადამიანის ბრძანება ებმის, რომელსაც სტრიქონი აქვს
    [Fact]
    public async Task WritesTheTaxFreeAmountAndLinksTheOrder()
    {
        // Act
        Result<SalaryCountResponse> result = await Count();

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal((1100m, 270m, 2180m, 2500m),
            (Line(1).SaTaxFreeAmount, Line(1).SaIncomeTax, Line(1).SaAmountNet, Line(1).SaAmountGross));
        Assert.Equal((0m, 1980m), (Line(3).SaTaxFreeAmount, Line(3).SaAmountNet));
        Assert.Equal([50], _header.SalaryHeaderOrders.Select(x => x.SalaryOrderId));
        Assert.Equal([Day(4, 1), Day(5, 1)], result.Value.MonthsToRecount);
    }

    [Fact]
    public async Task Cancellation_TaxesTheWholeSalaryAndIsLinked()
    {
        // Arrange
        _repository.Setup(r => r.GetTaxFreeOrders(TransferDate, It.IsAny<CancellationToken>())).ReturnsAsync([
            new TaxFreeOrderData(53, 11, Day(3, 1), 0m), new TaxFreeOrderData(50, 11, Day(1, 1), 6000m)
        ]);

        // Act
        await Count();

        // Assert
        Assert.Equal((0m, 490m, 1960m), (Line(1).SaTaxFreeAmount, Line(1).SaIncomeTax, Line(1).SaAmountNet));
        Assert.Equal([53], _header.SalaryHeaderOrders.Select(x => x.SalaryOrderId));
    }

    //დაუბეგრავი თანხა იგივეა: შემდეგი უწყისების ნაშთი არ შეცვლილა
    [Fact]
    public async Task UnchangedTaxFreeAmount_NeedsNoRecount()
    {
        // Arrange
        _header.SalaryLines.Add(new SalaryLine { SaId = 30, TeacherContractId = 1, SaTaxFreeAmount = 1100m });

        // Act
        Result<SalaryCountResponse> result = await Count();

        // Assert
        Assert.Empty(result.Value.MonthsToRecount);
        _repository.Verify(r => r.GetLaterCountedMonths(It.IsAny<int>(), It.IsAny<DateTime>(),
            It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()), Times.Never());
    }
}
