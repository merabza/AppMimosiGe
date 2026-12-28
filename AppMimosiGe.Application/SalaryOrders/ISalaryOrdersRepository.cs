using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.GroupOrders.Models;
using AppMimosiGe.Application.SalaryOrders.Models;
using AppMimosiGeShared.Contracts.V1.Responses;
using MimosiGeCore.Domain.Models;

namespace AppMimosiGe.Application.SalaryOrders;

/// <summary>
///     ხელფასის ბრძანებების რეპოზიტორია (D223–D230). რეალიზაცია AppMimosiGe.Infrastructure-შია
/// </summary>
public interface ISalaryOrdersRepository
{
    //ნომრის კლებადობით; IsLocked: ბრძანებით დათვლილი უწყისის გადარიცხვის თარიღი today-ზე ადრეა
    Task<List<SalaryOrderRowResponse>> GetOrders(DateTime today, CancellationToken cancellationToken = default);

    Task<SalaryOrderResponse?> GetOrder(int orderId, DateTime today, CancellationToken cancellationToken = default);

    Task<SalaryOrderPrintResponse?> GetPrint(int orderId, CancellationToken cancellationToken = default);

    //ფორმის ცნობარები: ყველა კონტრაქტი, ხელფასის სახეები (დანამატის ტიპები, ტიპი 1-ის გარდა), დანიშვნები
    Task<List<SalaryOrderEmployeeResponse>> GetEmployees(CancellationToken cancellationToken = default);
    Task<List<LookupItemResponse>> GetSalaryTypes(CancellationToken cancellationToken = default);
    Task<List<SalaryOrderAssignmentLookupResponse>> GetAssignments(CancellationToken cancellationToken = default);

    Task<SalaryOrderEmployeeResponse?> GetEmployee(int teacherContractId,
        CancellationToken cancellationToken = default);

    Task<bool> IsSalaryType(int salaryPartTypeId, CancellationToken cancellationToken = default);

    //შესაცვლელად ან წასაშლელად, EF-ის თვალყურის დევნებით: მოხსნით, ბრძანების მდგენელებითა და სამუშაო კვირის დღეებით
    Task<SalaryOrder?> GetOrderForChange(int orderId, CancellationToken cancellationToken = default);

    //ბრძანებით დათვლილი უწყისი, რომლის გადარიცხვის თარიღი today-ზე ადრეა (უადრესი); null: ბრძანება არ იკეტება (D230)
    Task<SalaryHeaderDates?> GetPaidHeaderOfOrder(int orderId, DateTime today,
        CancellationToken cancellationToken = default);

    //სწავლის საფასურის ბრძანების ფორმისთვის: ყველა წლის მოსწავლეების კონტრაქტები სახელით (AppMimosiGe#14)
    Task<List<SalaryOrderStudentResponse>> GetStudents(CancellationToken cancellationToken = default);

    //სასწავლო წლით, EF-ის თვალყურის დევნებით (გადახდის რიცხვის ჩასაწერად)
    Task<StudentContract?> GetStudentContractForChange(int scId, CancellationToken cancellationToken = default);

    //მოსწავლის (Humans) სწავლის საფასურის ბრძანებები მისი ყველა კონტრაქტით
    Task<List<StudentTuitionOrder>> GetTuitionOrdersOfStudent(int studentHumanId,
        CancellationToken cancellationToken = default);

    //კონტრაქტის ადამიანის (Humans) დაუბეგრავი მინიმუმისა და მისი გაუქმების ბრძანებები, ყველა მისი კონტრაქტით
    Task<List<EmployeeTaxFreeOrder>> GetTaxFreeOrdersOfEmployee(int teacherContractId,
        CancellationToken cancellationToken = default);

    //ხელფასის დარიცხვის რიცხვი ბოლო (ყველაზე გვიანი თარიღიდან მოქმედი) ბრძანებით; null: ბრძანება არ არის
    Task<int?> GetSalaryDay(CancellationToken cancellationToken = default);

    //გადახდები, რომლებიც ამ ბრძანებით დათვლილმა უწყისებმა მოსწავლეს ხელფასიდან დაუკავა; კონტრაქტით, თვალყურის დევნებით
    Task<List<Payment>> GetTuitionPaymentsForChange(int orderId, CancellationToken cancellationToken = default);

    //წლის შემდეგი ნომერი; მთვლელი ბრძანებასთან ერთად ინახება
    Task<OrderNumber> NextNumber(int numberYear, CancellationToken cancellationToken = default);

    void AddOrder(SalaryOrder order);
    void RemoveOrder(SalaryOrder order);
    void RemovePart(SalaryPart part);
    void RemovePayment(Payment payment);
}
