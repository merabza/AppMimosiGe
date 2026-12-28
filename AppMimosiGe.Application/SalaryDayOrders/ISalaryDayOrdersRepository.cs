using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.Salary.Models;
using AppMimosiGe.Application.SalaryDayOrders.Models;
using AppMimosiGeShared.Contracts.V1.Responses;
using MimosiGeCore.Domain.Models;

namespace AppMimosiGe.Application.SalaryDayOrders;

/// <summary>
///     ხელფასის დარიცხვის რიცხვის ბრძანებების რეპოზიტორია (AppMimosiGe#15). ნომერს ISalaryOrdersRepository.NextNumber
///     იძლევა: მთვლელი ხელფასის ყველა ბრძანებას საერთო აქვს. რეალიზაცია AppMimosiGe.Infrastructure-შია
/// </summary>
public interface ISalaryDayOrdersRepository
{
    //ყველა ბრძანება, ნომრის კლებადობით
    Task<List<SalaryDayOrderData>> GetOrders(CancellationToken cancellationToken = default);

    //უწყისები, რომელთა გადარიცხვის თარიღი today-ზე ადრეა
    Task<List<PaidSalaryHeader>> GetPaidHeaders(DateTime today, CancellationToken cancellationToken = default);

    Task<SalaryDayOrderPrintResponse?> GetPrint(int orderId, CancellationToken cancellationToken = default);

    //ოფიციალური უქმე დღეები (ხელფასის სამუშაო დღეებს კი ცენტრისა აკლდება, ISalaryRepository.GetHolidays)
    Task<List<HolidayData>> GetOfficialHolidays(CancellationToken cancellationToken = default);

    //შესაცვლელად ან წასაშლელად, EF-ის თვალყურის დევნებით, კვირის დღეებით
    Task<SalaryDayOrder?> GetOrderForChange(int orderId, CancellationToken cancellationToken = default);

    //მოსწავლეების კონტრაქტები, რომელთა სწავლის საფასურის ბრძანება today-ზე ჯერ არ დასრულებულა, თვალყურის დევნებით
    Task<List<StudentContract>> GetTuitionStudentContractsForChange(DateTime today,
        CancellationToken cancellationToken = default);

    void AddOrder(SalaryDayOrder order);
    void RemoveOrder(SalaryDayOrder order);
}
