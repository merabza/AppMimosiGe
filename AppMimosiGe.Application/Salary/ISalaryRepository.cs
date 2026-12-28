using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.Salary.Models;
using AppMimosiGeShared.Contracts.V1.Responses;
using MimosiGeCore.Domain.Models;

namespace AppMimosiGe.Application.Salary;

/// <summary>
///     ხელფასის უწყისების, მდგენელებისა და სტრიქონების რეპოზიტორია. რეალიზაცია AppMimosiGe.Infrastructure-შია
/// </summary>
public interface ISalaryRepository
{
    //დარიცხვის თარიღით (Access-ის ფორმის რიგი)
    Task<List<SalaryHeaderRowResponse>> GetHeaders(CancellationToken cancellationToken = default);

    Task<SalaryHeaderResponse?> GetHeader(int shId, CancellationToken cancellationToken = default);

    //შესაცვლელად ან წასაშლელად, EF-ის თვალყურის დევნებით
    Task<SalaryHeader?> GetHeaderForChange(int shId, CancellationToken cancellationToken = default);

    //გამოთვლისთვის: უწყისი მისი მდგენელებით, სტრიქონებით და ბრძანებების კავშირებით, EF-ის თვალყურის დევნებით
    Task<SalaryHeader?> GetHeaderWithDataForChange(int shId, CancellationToken cancellationToken = default);

    Task<bool> HeaderExists(int shId, CancellationToken cancellationToken = default);

    //თვის უწყისი უკვე არსებობს; exceptShId: შესაცვლელი უწყისი, რომელიც არ ითვლება
    Task<bool> MonthHasHeader(DateTime salaryMonth, int? exceptShId, CancellationToken cancellationToken = default);

    Task<bool> HeaderHasData(int shId, CancellationToken cancellationToken = default);

    Task<SalaryPart?> GetPartForChange(int spId, CancellationToken cancellationToken = default);

    Task<bool> EmployeeExists(int teacherContractId, CancellationToken cancellationToken = default);

    //null: ტიპი არ არსებობს
    Task<SalaryPartTypeLookupResponse?> GetPartType(int sptId, CancellationToken cancellationToken = default);

    Task<List<LookupItemResponse>> GetEmployeeLookups(CancellationToken cancellationToken = default);
    Task<List<SalaryPartTypeLookupResponse>> GetPartTypeLookups(CancellationToken cancellationToken = default);

    //გამოთვლის მონაცემები: ყველა კონტრაქტი, [from, toExclusive)-ის გაკვეთილები, სამუშაო თვეები, სქემები და ტიპები
    Task<List<SalaryContractData>> GetContracts(CancellationToken cancellationToken = default);

    Task<List<SalaryLessonStudentRow>> GetLessonRows(DateTime from, DateTime toExclusive,
        CancellationToken cancellationToken = default);

    Task<List<DateTime>> GetOperationMonths(CancellationToken cancellationToken = default);
    Task<Dictionary<int, decimal>> GetHourRates(CancellationToken cancellationToken = default);
    Task<Dictionary<int, int?>> GetPartTypeCountPlaces(CancellationToken cancellationToken = default);

    //ხელფასის დანიშვნის ბრძანებები მათი მოხსნის თარიღით, კონტრაქტის დასრულებითა და სამუშაო კვირის დღეებით (D223)
    //და უქმე დღეები (D224)
    Task<List<SalaryAssignmentData>> GetSalaryAssignments(CancellationToken cancellationToken = default);

    //სწავლის საფასურის ბრძანებები, რომლებიც chargeDate-ზე მოქმედებს (AppMimosiGe#14)
    Task<List<TuitionOrderData>> GetTuitionOrders(DateTime chargeDate, CancellationToken cancellationToken = default);

    //დაუბეგრავი მინიმუმისა და მისი გაუქმების ბრძანებები, რომლებიც transferDate-ზე უკვე ამოქმედებულია (AppMimosiGe#17)
    Task<List<TaxFreeOrderData>> GetTaxFreeOrders(DateTime transferDate,
        CancellationToken cancellationToken = default);

    //ადამიანის ID → იმავე წლის წინა უწყისებში დაუბეგრავი თანხა. წელიც და რიგიც გადარიცხვის თარიღითაა, ერთ დღეს ID-ით
    Task<Dictionary<int, decimal>> GetUsedTaxFreeAmounts(int shId, DateTime transferDate,
        CancellationToken cancellationToken = default);

    //იმავე წლის შემდეგი უწყისების ხელფასის თვეები, რომლებშიც ამ ადამიანებს სტრიქონი უკვე აქვთ
    Task<List<DateTime>> GetLaterCountedMonths(int shId, DateTime transferDate,
        IReadOnlyCollection<int> teacherHumanIds, CancellationToken cancellationToken = default);

    //ამ უწყისის გამოთვლით ხელფასიდან დაკავებული გადახდები და scIds კონტრაქტების chargeDate-ის „ხელფასიდან“ გადახდები,
    //რომლებიც არც ერთ უწყისს ეკუთვნის (ხელით შეყვანილი); კონტრაქტით, EF-ის თვალყურის დევნებით
    Task<List<Payment>> GetSalaryPaymentsForChange(int shId, DateTime chargeDate, IReadOnlyCollection<int> scIds,
        CancellationToken cancellationToken = default);

    //scIds კონტრაქტების „ხელფასიდან“ გადახდები chargeDate-ის შემდეგ (უფრო გვიანდელი უწყისებისა)
    Task<List<int>> GetLaterSalaryPaymentIds(DateTime chargeDate, IReadOnlyCollection<int> scIds,
        CancellationToken cancellationToken = default);

    Task<List<StudentContract>> GetStudentContractsForChange(IReadOnlyCollection<int> scIds,
        CancellationToken cancellationToken = default);

    Task<List<HolidayData>> GetHolidays(CancellationToken cancellationToken = default);

    Task<List<TransferFileRow>> GetTransferFileRows(int shId, CancellationToken cancellationToken = default);

    //უწყისები, რომელთა გადარიცხვის თარიღი [from, toExclusive)-შია
    Task<List<DeclarationFileRow>> GetDeclarationFileRows(DateTime from, DateTime toExclusive,
        CancellationToken cancellationToken = default);

    void AddHeader(SalaryHeader header);
    void RemoveHeader(SalaryHeader header);
    void AddPart(SalaryPart part);
    void RemovePart(SalaryPart part);
    void RemoveLine(SalaryLine line);
    void RemoveHeaderOrder(SalaryHeaderOrder headerOrder);
    void AddPayment(Payment payment);
    void RemovePayment(Payment payment);
}
