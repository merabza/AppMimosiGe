using System;
using System.Collections.Generic;
using System.Linq;
using AppMimosiGe.Application.Salary.Models;

namespace AppMimosiGe.Application.SalaryDayOrders.Models;

/// <summary>
///     უწყისის თარიღები ხელფასის დარიცხვის რიცხვის ბრძანებით (AppMimosiGe#15), EF-ის გარეშე. თვის ხელფასი შემდეგი თვის
///     დარიცხვის რიცხვში ერიცხება; გადარიცხვის თარიღი იგივეა, თუ ის ოფიციალური სამუშაო დღეა, თორემ მის წინ უახლოესი
///     ოფიციალური სამუშაო დღე. ოფიციალურად არასამუშაოა ბრძანების კვირის დღეები და ოფიციალური უქმე დღეები
/// </summary>
public static class SalaryDates
{
    //უფრო მოკლე თვეში თვის ბოლო დღე: 31 თებერვალში 28 ან 29-ია
    public static DateTime ChargeDate(DateTime salaryMonth, int salaryDay)
    {
        DateTime chargeMonth = new DateTime(salaryMonth.Year, salaryMonth.Month, 1, 0, 0, 0, salaryMonth.Kind)
            .AddMonths(1);
        int day = Math.Min(salaryDay, DateTime.DaysInMonth(chargeMonth.Year, chargeMonth.Month));
        return chargeMonth.AddDays(day - 1);
    }

    //თვეზე მოქმედი ბრძანება: ბოლო იმათგან, რომელთა მოქმედებაც თავისივე რიცხვით გამოთვლილ დარიცხვის თარიღამდე დაიწყო.
    //null: თვეზე ბრძანება არ მოქმედებს
    public static SalaryDayOrderData? InForce(IEnumerable<SalaryDayOrderData> orders, DateTime salaryMonth)
    {
        return orders.Where(x => x.OrderDate.Date <= ChargeDate(salaryMonth, x.SalaryDay)).MaxBy(x => x.OrderDate);
    }

    //კვირის ერთი დღე მაინც ოფიციალურად სამუშაოა (SalaryDayOrderRequestValidator), ამიტომ ძებნა ყოველთვის მთავრდება
    public static DateTime TransferDate(DateTime chargeDate, IReadOnlyList<int> officialNonWorkingWeekDayIds,
        IReadOnlyCollection<HolidayData> officialHolidays)
    {
        DateTime date = chargeDate.Date;
        while (officialNonWorkingWeekDayIds.Contains(WorkingDays.WeekDayId(date)) ||
               WorkingDays.IsHoliday(date, officialHolidays))
        {
            date = date.AddDays(-1);
        }

        return date;
    }
}
