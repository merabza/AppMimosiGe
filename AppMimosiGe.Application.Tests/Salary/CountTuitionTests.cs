using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.Balances;
using AppMimosiGe.Application.Balances.Models;
using AppMimosiGe.Application.LessonGenerator.GenerateGroupsLessons;
using AppMimosiGe.Application.Salary;
using AppMimosiGe.Application.Salary.CountSalary;
using AppMimosiGe.Application.Salary.Models;
using AppMimosiGeShared.Contracts.Errors;
using AppMimosiGeShared.Contracts.V1.Responses;
using MimosiGeCore.Domain.Models;
using Moq;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.Domain.Abstractions;
using SystemTools.SharedKernel;
using Xunit;

namespace AppMimosiGe.Application.Tests.Salary;

//უწყისი 2: დარიცხვა 05.01.2027. თანამშრომელ 1-ს ხელით ჩაწერილი დანამატი 1000 აქვს და ბრძანება 40 მოსწავლე 5-ზე
//(კონტრაქტი 10, 50%), რომლის ვალი 100 ლარია
public sealed class CountTuitionTests
{
    private const int Addition = 3;
    private const int Deduction = 4;
    private const int FromSalary = 7;

    private static readonly DateTime ChargeDate = Day(2027, 1, 5);
    private readonly Mock<IBalancesRepository> _balances = new();

    private readonly SalaryHeader _header = new()
    {
        ShId = 2,
        ShSalaryMonth = Day(2026, 12, 1),
        ShChargeDate = ChargeDate,
        ShTransferDate = Day(2027, 1, 5)
    };

    private readonly Mock<ICommandHandler<GenerateGroupsLessonsCommand, LessonsGenerationResponse>> _lessons = new();
    private readonly List<Payment> _payments = [];
    private readonly Mock<ISalaryRepository> _repository = new();
    private readonly StudentContract _studentContract = Student(10, "Gamma");
    private readonly List<PaymentData> _studentPayments = [];
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private Payment? _addedPayment;

    public CountTuitionTests()
    {
        _header.SalaryParts.Add(Part(20, Addition, 1000m, null));
        _repository.Setup(r => r.GetHeaderWithDataForChange(2, It.IsAny<CancellationToken>())).ReturnsAsync(_header);
        _repository.Setup(r => r.GetContracts(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new SalaryContractData(1, true, false, false, 1)]);
        _repository.Setup(r => r.GetTaxFreeOrders(It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _repository.Setup(r => r.GetUsedTaxFreeAmounts(It.IsAny<int>(), It.IsAny<DateTime>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<int, decimal>());
        _repository.Setup(r => r.GetSalaryAssignments(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _repository.Setup(r => r.GetHolidays(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _repository.Setup(r => r.GetLessonRows(It.IsAny<DateTime>(), It.IsAny<DateTime>(),
            It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _repository.Setup(r => r.GetOperationMonths(It.IsAny<CancellationToken>())).ReturnsAsync([Day(2026, 12, 1)]);
        _repository.Setup(r => r.GetHourRates(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, decimal>());
        _repository.Setup(r => r.GetPartTypeCountPlaces(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, int?> { [1] = 1, [Addition] = 1, [Deduction] = 2 });
        _repository.Setup(r => r.GetEmployeeLookups(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new LookupItemResponse(1, "Alpha Ann / T1"), new LookupItemResponse(2, "Beta Bob / T2")]);
        _repository.Setup(r => r.RemovePart(It.IsAny<SalaryPart>()))
            .Callback((SalaryPart p) => _header.SalaryParts.Remove(p));
        _repository.Setup(r => r.AddPayment(It.IsAny<Payment>())).Callback((Payment p) => _addedPayment = p);
        _repository.Setup(r => r.GetSalaryPaymentsForChange(2, ChargeDate, It.IsAny<IReadOnlyCollection<int>>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(_payments);
        _repository.Setup(r => r.GetLaterSalaryPaymentIds(ChargeDate, It.IsAny<IReadOnlyCollection<int>>(),
            It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _repository.Setup(r => r.GetStudentContractsForChange(It.IsAny<IReadOnlyCollection<int>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<int> ids, CancellationToken _) =>
                ids.Contains(10) ? [_studentContract] : []);
        WithOrders(new TuitionOrderData(40, "26.4", 1, 10, 5, "Gamma Gia / S10", 50m));

        _balances.Setup(r => r.GetStudentAccountContracts(It.IsAny<IReadOnlyCollection<int>>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<int, int> { [10] = 5 });
        _balances.Setup(r => r.GetCharges(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new ChargeData(1, 10, Day(2027, 1, 20), "Course", 100m, 4f, 4f)]);
        _balances.Setup(r => r.GetPayments(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(_studentPayments);
        _lessons.Setup(h => h.Handle(new GenerateGroupsLessonsCommand(true, false), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LessonsGenerationResponse(false, ChargeDate, 0, []));
    }

    private static DateTime Day(int year, int month, int day) => new(year, month, day, 0, 0, 0, DateTimeKind.Unspecified);

    private static StudentContract Student(int id, string lastName) =>
        new()
        {
            ScId = id,
            ContractNumber = $"S{id}",
            DirtyNextPayDate = false,
            StudentHuman = new Human { LastName = lastName, FirstName = "Gia", PersonalId = "01000000001" }
        };

    private static SalaryPart Part(int id, int typeId, decimal amount, int? orderId) =>
        new()
        {
            SpId = id,
            ShId = 2,
            TeacherContractId = 1,
            SalaryPartTypeId = typeId,
            SpAmount = amount,
            SalaryOrderId = orderId
        };

    private void WithOrders(params TuitionOrderData[] orders)
    {
        _repository.Setup(r => r.GetTuitionOrders(ChargeDate, It.IsAny<CancellationToken>())).ReturnsAsync([.. orders]);
    }

    //უწყისის ან (headerId null) ხელით შეყვანილი გადახდა, რომელიც მოსწავლის ბალანსშიც ჩანს
    private Payment WithPayment(decimal amount, int? headerId, bool isChecked = false, int studentContractId = 10)
    {
        var payment = new Payment
        {
            Id = 70 + _payments.Count,
            StudentContractId = studentContractId,
            StudentContract = studentContractId == 10 ? _studentContract : Student(studentContractId, "Delta"),
            PayDate = ChargeDate,
            Amount = amount,
            BankAccountId = FromSalary,
            SalaryHeaderId = headerId,
            Checked = isChecked
        };
        _payments.Add(payment);
        _studentPayments.Add(new PaymentData(payment.Id, studentContractId, payment.PayDate, null, amount));
        return payment;
    }

    private Task<Result<SalaryCountResponse>> Count() =>
        new CountSalaryCommandHandler(_repository.Object, _balances.Object, _lessons.Object, _unitOfWork.Object)
            .Handle(new CountSalaryCommand(2), CancellationToken.None);

    private void VerifySaved(Times times)
    {
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), times);
    }

    private (int, decimal, int?)[] Parts() =>
        [.. _header.SalaryParts.Select(p => (p.SalaryPartTypeId ?? 0, p.SpAmount, p.SalaryOrderId))];

    //1050 × 0.98 − 100 = 929
    [Fact]
    public async Task WritesTheDeductionTheBonusTheLinkAndThePayment()
    {
        // Act
        Result<SalaryCountResponse> result = await Count();

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value.TuitionDeductionsCount);
        Assert.Empty(result.Value.ManualDeductionEmployees);
        Assert.Equal([(Addition, 1000m, (int?)null), (Deduction, 100m, 40), (Addition, 50m, 40)], Parts());
        Assert.Equal([40], _header.SalaryHeaderOrders.Select(l => l.SalaryOrderId));
        SalaryLine line = Assert.Single(_header.SalaryLines);
        Assert.Equal((100m, 929m), (line.SaGamokvitva, line.SaAmountNet));
        Assert.Equal((10, ChargeDate, 100m, (int?)FromSalary, (int?)2, "ბრძანება № 26.4", false),
            (_addedPayment!.StudentContractId, _addedPayment.PayDate, _addedPayment.Amount, _addedPayment.BankAccountId,
                _addedPayment.SalaryHeaderId, _addedPayment.Document, _addedPayment.Checked));
        Assert.True(_studentContract.DirtyNextPayDate);
        VerifySaved(Times.Once());
    }

    [Fact]
    public async Task ZeroPercent_WritesNoBonus()
    {
        // Arrange
        WithOrders(new TuitionOrderData(40, "26.4", 1, 10, 5, "Gamma Gia / S10", 0m));

        // Act
        await Count();

        // Assert
        Assert.Equal([(Addition, 1000m, (int?)null), (Deduction, 100m, 40)], Parts());
    }

    //ხელახალი გამოთვლა: საკუთარი გადახდა ვალს არ ამცირებს, ძველი მდგენელები იცვლება, გადახდა იგივე რჩება
    [Fact]
    public async Task Recount_GivesTheSameResultAndKeepsThePayment()
    {
        // Arrange
        Payment payment = WithPayment(100m, 2, true);
        _header.SalaryParts.Add(Part(21, Deduction, 100m, 40));
        _header.SalaryParts.Add(Part(22, Addition, 50m, 40));

        // Act
        Result<SalaryCountResponse> result = await Count();

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal([(Addition, 1000m, (int?)null), (Deduction, 100m, 40), (Addition, 50m, 40)], Parts());
        Assert.Equal(100m, payment.Amount);
        Assert.Null(_addedPayment);
        Assert.False(_studentContract.DirtyNextPayDate);
    }

    //იმავე დღის ხელით შეყვანილ „ხელფასიდან“ გადახდას მხოლოდ თანხა ეცვლება და უწყისს ებმის
    [Fact]
    public async Task ManualPaymentOfTheChargeDate_GetsTheNewAmount()
    {
        // Arrange
        Payment payment = WithPayment(30m, null);

        // Act
        await Count();

        // Assert
        Assert.Equal((100m, (int?)2), (payment.Amount, payment.SalaryHeaderId));
        Assert.Null(_addedPayment);
    }

    //უწყისის გადახდას უპირატესობა აქვს; ხელით შეყვანილი უცვლელი რჩება და ვალს ამცირებს
    [Fact]
    public async Task StatementPayment_IsRewrittenRatherThanTheManualOne()
    {
        // Arrange
        Payment manual = WithPayment(30m, null);
        Payment statement = WithPayment(100m, 2);

        // Act
        await Count();

        // Assert
        Assert.Equal((30m, 70m), (manual.Amount, statement.Amount));
        Assert.Null(manual.SalaryHeaderId);
    }

    [Fact]
    public async Task SeveralManualPayments_OnlyTheFirstIsRewritten()
    {
        // Arrange
        Payment first = WithPayment(30m, null);
        Payment second = WithPayment(20m, null);
        _payments.Reverse();

        // Act
        await Count();

        // Assert
        Assert.Equal((80m, 20m), (first.Amount, second.Amount));
    }

    //ბრძანება მოსწავლის სხვა კონტრაქტზე გადავიდა: ძველი კონტრაქტის გადახდა იშლება და ვალს არ ამცირებს
    [Fact]
    public async Task PaymentOfAnotherContractOfTheStudent_IsReplaced()
    {
        // Arrange
        Payment old = WithPayment(100m, 2, studentContractId: 11);
        _balances.Setup(r => r.GetStudentAccountContracts(It.IsAny<IReadOnlyCollection<int>>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<int, int> { [10] = 5, [11] = 5 });

        // Act
        await Count();

        // Assert
        Assert.Equal((10, 100m), (_addedPayment!.StudentContractId, _addedPayment.Amount));
        _repository.Verify(r => r.RemovePayment(old), Times.Once());
    }

    [Fact]
    public async Task CheckedPaymentWithoutAnOrder_IsNamedInTheError()
    {
        // Arrange
        WithOrders();
        WithPayment(100m, 2, true);

        // Act
        Result<SalaryCountResponse> result = await Count();

        // Assert
        Assert.Contains("Gamma Gia / S10", result.Error.Description, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LaterSalaryPayments_DoNotReduceTheDebt()
    {
        // Arrange
        _studentPayments.Add(new PaymentData(90, 10, Day(2027, 2, 5), null, 60m));
        _repository.Setup(r => r.GetLaterSalaryPaymentIds(ChargeDate, It.IsAny<IReadOnlyCollection<int>>(),
            It.IsAny<CancellationToken>())).ReturnsAsync([90]);

        // Act
        await Count();

        // Assert
        Assert.Equal(100m, _addedPayment!.Amount);
    }

    [Fact]
    public async Task OtherPayments_ReduceTheDebt()
    {
        // Arrange
        _studentPayments.Add(new PaymentData(90, 10, Day(2027, 1, 3), null, 60m));

        // Act
        await Count();

        // Assert
        Assert.Equal(40m, _addedPayment!.Amount);
    }

    [Fact]
    public async Task CheckedPaymentWithAnotherAmount_StopsTheCount()
    {
        // Arrange
        Payment payment = WithPayment(30m, null, true);

        // Act
        Result<SalaryCountResponse> result = await Count();

        // Assert
        Assert.Equal(SalaryErrors.TuitionPaymentsAreChecked([]).Code, result.Error.Code);
        Assert.Contains("Gamma Gia / S10", result.Error.Description, StringComparison.Ordinal);
        Assert.Equal(30m, payment.Amount);
        VerifySaved(Times.Never());
    }

    //ბრძანება აღარ მოქმედებს: უწყისის ძველი გადახდა იშლება, შემოწმებული კი გამოთვლას აჩერებს
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PaymentWithoutAnOrder_IsRemovedUnlessChecked(bool isChecked)
    {
        // Arrange
        WithOrders();
        Payment payment = WithPayment(100m, 2, isChecked);

        // Act
        Result<SalaryCountResponse> result = await Count();

        // Assert
        Assert.Equal(!isChecked, result.IsSuccess);
        _repository.Verify(r => r.RemovePayment(payment), isChecked ? Times.Never() : Times.Once());
        Assert.Equal(!isChecked, _studentContract.DirtyNextPayDate);
        VerifySaved(isChecked ? Times.Never() : Times.Once());
        _lessons.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ManualDeduction_IsReportedAsAWarning()
    {
        // Arrange
        _header.SalaryParts.Add(Part(23, Deduction, 10m, null));

        // Act
        Result<SalaryCountResponse> result = await Count();

        // Assert
        Assert.Equal(["Alpha Ann / T1"], result.Value.ManualDeductionEmployees);
        VerifySaved(Times.Once());
    }

    [Fact]
    public async Task LessonsFailure_StopsTheCount()
    {
        // Arrange
        _lessons.Setup(h => h.Handle(It.IsAny<GenerateGroupsLessonsCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure<LessonsGenerationResponse>(SalaryErrors.SalaryHeaderNotFound));

        // Act
        Result<SalaryCountResponse> result = await Count();

        // Assert
        Assert.True(result.IsFailure);
        VerifySaved(Times.Never());
    }
}
