using System;
using System.Collections.Generic;
using System.Linq;
using AppMimosiGe.Application.SalaryDayOrders.Models;
using AppMimosiGeShared.Contracts.Errors;
using AppMimosiGeShared.Contracts.V1.Requests;
using MimosiGeCore.Domain.Models;
using SystemTools.SharedKernel;

namespace AppMimosiGe.Application.SalaryDayOrders;

/// <summary>
///     მოთხოვნის ჩაწერა ბრძანებაში, საერთო შექმნისა და შეცვლისთვის. ფორმის წესებს SalaryDayOrderRequestValidator უკვე
///     ამოწმებს
/// </summary>
public static class SalaryDayOrderWriter
{
    //orders: ყველა შენახული ბრძანება, შეცვლისას თვითონ ესეც
    public static Error? Write(SalaryDayOrder order, SalaryDayOrderRequest request,
        IEnumerable<SalaryDayOrderData> orders)
    {
        DateTime orderDate = request.OrderDate!.Value.Date;
        if (orders.Any(x => x.Id != order.Id && x.OrderDate.Date == orderDate))
        {
            return SalaryDayOrderErrors.EffectiveDateIsTaken;
        }

        order.OrderDate = orderDate;
        order.SalaryDay = request.SalaryDay;
        order.MonthKind = (ESalaryMonthKind)request.MonthKind;
        WriteWeekDays(order, request.OfficialNonWorkingWeekDayIds ?? [], request.OwnNonWorkingWeekDayIds ?? []);
        return null;
    }

    //ჩანაწერი მხოლოდ არასამუშაო დღეს აქვს: იშლება მოხსნილი დღე, დანარჩენს ნიშნები ეცვლება ან ემატება
    private static void WriteWeekDays(SalaryDayOrder order, IReadOnlyList<int> officialIds, IReadOnlyList<int> ownIds)
    {
        List<int> weekDayIds = [.. officialIds.Union(ownIds).Order()];
        foreach (SalaryDayOrderWeekDay day in order.SalaryDayOrderWeekDays
                     .Where(x => !weekDayIds.Contains(x.WeekDayId)).ToList())
        {
            order.SalaryDayOrderWeekDays.Remove(day);
        }

        foreach (int weekDayId in weekDayIds)
        {
            SalaryDayOrderWeekDay? day =
                order.SalaryDayOrderWeekDays.SingleOrDefault(x => x.WeekDayId == weekDayId);
            if (day is null)
            {
                day = new SalaryDayOrderWeekDay { WeekDayId = weekDayId };
                order.SalaryDayOrderWeekDays.Add(day);
            }

            day.IsOfficial = officialIds.Contains(weekDayId);
            day.IsOwn = ownIds.Contains(weekDayId);
        }
    }
}
