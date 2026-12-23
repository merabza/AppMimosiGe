using System.Collections.Generic;
using System.Linq;
using AppMimosiGe.Application.GroupOrders.Models;
using AppMimosiGe.Application.WeekDaysOrders.Models;
using AppMimosiGeShared.Contracts.V1.Requests;
using AppMimosiGeShared.Contracts.V1.Responses;
using MimosiGeCore.Domain.Models;

namespace AppMimosiGe.Application.WeekDaysOrders;

public static class WeekDaysOrderMapper
{
    //orders: ყველა ბრძანება, რომ მოქმედების დასასრული შემდეგი ბრძანებით დადგინდეს
    public static WeekDaysOrderResponse ToResponse(WeekDaysOrder order, IReadOnlyCollection<WeekDaysOrder> orders,
        IReadOnlyCollection<PaidSalary> paidSalaries)
    {
        bool isLocked = WeekDaysOrderLock.Find(order.EffectiveDate, order.IssueDate,
            orders.Select(x => x.EffectiveDate), paidSalaries) is not null;
        return new WeekDaysOrderResponse(order.Id, Number(order), order.IssueDate, order.EffectiveDate, Days(order),
            isLocked);
    }

    public static WeekDaysOrderPrintResponse ToPrint(WeekDaysOrder order)
    {
        return new WeekDaysOrderPrintResponse(order.Id, Number(order), order.IssueDate, order.EffectiveDate,
            order.OrganizationName, order.SignerTitle, order.SignerName, Days(order));
    }

    //ვალიდატორი შვიდივე დღის არსებობას უკვე ამოწმებს; არსებული დღის ჩანაწერი ადგილზე იცვლება
    public static void Write(WeekDaysOrder order, WeekDaysOrderRequest request)
    {
        order.EffectiveDate = request.EffectiveDate!.Value.Date;
        foreach (WeekDaysOrderDayRequest dayRequest in request.Days!)
        {
            WeekDaysOrderDay? day = order.Days.FirstOrDefault(x => x.WeekDayId == dayRequest.WeekDayId);
            if (day is null)
            {
                day = new WeekDaysOrderDay { WeekDayId = dayRequest.WeekDayId };
                order.Days.Add(day);
            }

            day.IsOfficial = dayRequest.IsOfficial;
            day.IsOwn = dayRequest.IsOwn;
        }
    }

    private static string Number(WeekDaysOrder order)
    {
        return new OrderNumber(order.NumberYear, order.Number).ToString();
    }

    private static List<WeekDaysOrderDayResponse> Days(WeekDaysOrder order)
    {
        return
        [
            .. order.Days.OrderBy(x => x.WeekDayId)
                .Select(x => new WeekDaysOrderDayResponse(x.WeekDayId, x.IsOfficial, x.IsOwn))
        ];
    }
}
