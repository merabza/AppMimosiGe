using System;
using System.Collections.Generic;
using System.Linq;
using AppMimosiGe.Application.Salary.Models;
using AppMimosiGe.Application.WeekDaysOrders.Models;

namespace AppMimosiGe.Application.WeekDaysOrders;

/// <summary>
///     ბრძანება უკვე გაცემული ხელფასის სამუშაო დღეებს ვერ შეცვლის: ის ჩაკეტილია, თუ მისი მოქმედების პერიოდი
///     (ამოქმედებიდან შემდეგ ბრძანებამდე) გაცემული ხელფასის თვეს კვეთს. ბრძანების გამოცემამდე გადარიცხული ხელფასი არ
///     ითვლება: მას ეს ბრძანება ვერ გამოიყენებდა, ამიტომ უკან დათარიღებული ახალი ბრძანება დაუყოვნებლივ არ იკეტება
/// </summary>
public static class WeekDaysOrderLock
{
    //otherEffectiveDates: დანარჩენი ბრძანებების ამოქმედების თარიღები. პასუხი უადრესი გადარიცხვაა; null: არ იკეტება
    public static PaidSalary? Find(DateTime effectiveDate, DateTime issueDate,
        IEnumerable<DateTime> otherEffectiveDates, IEnumerable<PaidSalary> paidSalaries)
    {
        DateTime from = effectiveDate.Date;
        DateTime? next = otherEffectiveDates.Where(x => x.Date > from).Select(x => (DateTime?)x.Date).Min();
        return paidSalaries.Where(x => x.TransferDate.Date >= issueDate.Date && Intersects(MonthStart(x), from, next))
            .MinBy(x => x.TransferDate);
    }

    private static bool Intersects(DateTime monthStart, DateTime from, DateTime? next)
    {
        return monthStart.AddMonths(1) > from && (next is null || monthStart < next.Value);
    }

    //ხელფასის თვე, როგორც SalaryOrderPartsCalculator-ში
    private static DateTime MonthStart(PaidSalary salary)
    {
        DateTime monthStart = SalaryCalculator.LineMonthDate(salary.ChargeDate);
        return salary.NextMonth ? monthStart.AddMonths(1) : monthStart;
    }
}
