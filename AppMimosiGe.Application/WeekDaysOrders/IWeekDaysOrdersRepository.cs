using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.GroupOrders.Models;
using AppMimosiGe.Application.WeekDaysOrders.Models;
using MimosiGeCore.Domain.Models;

namespace AppMimosiGe.Application.WeekDaysOrders;

/// <summary>
///     კვირის დღეების ბრძანებების რეპოზიტორია (AppMimosiGe#16). რეალიზაცია AppMimosiGe.Infrastructure-შია
/// </summary>
public interface IWeekDaysOrdersRepository
{
    //ყველა ბრძანება დღეებით, მხოლოდ საკითხავად; ბრძანებები ცოტაა
    Task<List<WeekDaysOrder>> GetOrders(CancellationToken cancellationToken = default);

    //შესაცვლელად ან წასაშლელად, EF-ის თვალყურის დევნებით, დღეებით
    Task<WeekDaysOrder?> GetOrderForChange(int orderId, CancellationToken cancellationToken = default);

    //ხელფასის ბრძანებებით დათვლილი უწყისები, რომელთა გადარიცხვის თარიღი today-ზე ადრეა
    Task<List<PaidSalary>> GetPaidSalaries(DateTime today, CancellationToken cancellationToken = default);

    //წლის შემდეგი ნომერი; მთვლელი ბრძანებასთან ერთად ინახება
    Task<OrderNumber> NextNumber(int numberYear, CancellationToken cancellationToken = default);

    void AddOrder(WeekDaysOrder order);
    void RemoveOrder(WeekDaysOrder order);
}
