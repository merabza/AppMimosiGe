using System;
using System.Collections.Generic;
using System.Linq;

namespace AppMimosiGe.Application.Salary.Models;

/// <summary>
///     ბრძანებით დანიშნული ხელფასის მდგენელები უწყისისთვის (D223–D230), EF-ის გარეშე. კონტრაქტის თვე გაკვეთილების
///     ხელფასისაა: დარიცხვის თარიღის წინა თვე (NextMonth-ისას იმავე თვე), მდგენელი კი მხოლოდ იმ უწყისში იწერება, რომლის
///     დარიცხვის თარიღი SalaryDate-ია. დანიშვნის ხელფასი ამოქმედებიდან მოხსნის წინა დღემდე და კონტრაქტის დასრულებამდეა;
///     მთელ თვეზე მდგენელი N = 0.8 × დარიცხულია, არასრულზე N × პერიოდის სამუშაო დღეები / თვის სამუშაო დღეები (D224),
///     სამუშაო დღეები კი დანიშვნის ბრძანებაში მონიშნული კვირის დღეებია (AppMimosiGe#16).
///     გამოყენებული ბრძანებებია დანიშვნა, რომელმაც მდგენელი შექმნა, და მოხსნა, რომელმაც თავისი დანიშვნის თანხა ამ თვეში
///     შეცვალა (D230)
/// </summary>
public static class SalaryOrderPartsCalculator
{
    public static SalaryOrderPartsResult Calculate(DateTime chargeDate, IReadOnlyList<SalaryAssignmentData> assignments,
        IReadOnlyDictionary<int, SalaryContractData> contracts, IReadOnlyCollection<HolidayData> holidays)
    {
        List<CalculatedSalaryOrderPart> parts = [];
        List<int> usedOrderIds = [];
        foreach (SalaryAssignmentData assignment in assignments.OrderBy(x => x.OrderId))
        {
            if (!contracts.TryGetValue(assignment.TeacherContractId, out SalaryContractData? contract))
            {
                continue;
            }

            DateTime monthStart = SalaryCalculator.LineMonthDate(chargeDate);
            if (contract.NextMonth)
            {
                monthStart = monthStart.AddMonths(1);
            }

            if (SalaryCalculator.SalaryDate(monthStart, contract.NextMonth) != chargeDate)
            {
                continue;
            }

            decimal amount = MonthAmount(assignment, monthStart, assignment.RemovalDate, holidays);
            if (amount > 0m)
            {
                parts.Add(new CalculatedSalaryOrderPart(assignment.OrderId, assignment.TeacherContractId,
                    assignment.SalaryPartTypeId, amount));
                usedOrderIds.Add(assignment.OrderId);
            }

            if (assignment.RemovalOrderId is { } removalOrderId &&
                MonthAmount(assignment, monthStart, null, holidays) != amount)
            {
                usedOrderIds.Add(removalOrderId);
            }
        }

        return new SalaryOrderPartsResult(parts, usedOrderIds);
    }

    //დანიშვნის თანხა თვეში; removalDate: პირველი დღე ხელფასის გარეშე (null: მოხსნის გარეშე)
    private static decimal MonthAmount(SalaryAssignmentData assignment, DateTime monthStart, DateTime? removalDate,
        IReadOnlyCollection<HolidayData> holidays)
    {
        DateTime monthEnd = monthStart.AddMonths(1).AddDays(-1);
        DateTime from = assignment.StartDate.Date > monthStart ? assignment.StartDate.Date : monthStart;
        DateTime to = monthEnd;
        if (assignment.ContractEndDate is { } contractEndDate && contractEndDate.Date < to)
        {
            to = contractEndDate.Date;
        }

        if (removalDate is { } removal && removal.Date.AddDays(-1) < to)
        {
            to = removal.Date.AddDays(-1);
        }

        if (from > to)
        {
            return 0m;
        }

        decimal monthNet = SalaryOrderAmounts.NetBase(assignment.GrossAmount);
        if (from == monthStart && to == monthEnd)
        {
            return monthNet;
        }

        IReadOnlyCollection<int> weekDayIds = assignment.WorkingWeekDayIds.Count == 0
            ? WorkingDays.DefaultWeekDayIds
            : assignment.WorkingWeekDayIds;
        int monthWorkingDays = WorkingDays.Count(monthStart, monthEnd, holidays, weekDayIds);
        return monthWorkingDays == 0
            ? 0m
            : SalaryCalculator.Money(monthNet * WorkingDays.Count(from, to, holidays, weekDayIds) / monthWorkingDays);
    }
}
