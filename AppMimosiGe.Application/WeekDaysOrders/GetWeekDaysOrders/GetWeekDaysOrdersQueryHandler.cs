using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.WeekDaysOrders.Models;
using AppMimosiGeShared.Contracts.V1.Responses;
using MimosiGeCore.Domain.Models;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.SharedKernel;

namespace AppMimosiGe.Application.WeekDaysOrders.GetWeekDaysOrders;

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class GetWeekDaysOrdersQueryHandler(IWeekDaysOrdersRepository repository, TimeProvider timeProvider)
    : IQueryHandler<GetWeekDaysOrdersQuery, List<WeekDaysOrderResponse>>
{
    //ამოქმედების თარიღის კლებადობით: ბოლოს ამოქმედებული პირველია
    public async Task<Result<List<WeekDaysOrderResponse>>> Handle(GetWeekDaysOrdersQuery request,
        CancellationToken cancellationToken)
    {
        List<WeekDaysOrder> orders = await repository.GetOrders(cancellationToken);
        List<PaidSalary> paidSalaries =
            await repository.GetPaidSalaries(timeProvider.GetLocalNow().Date, cancellationToken);
        List<WeekDaysOrderResponse> rows =
        [
            .. orders.OrderByDescending(x => x.EffectiveDate)
                .Select(x => WeekDaysOrderMapper.ToResponse(x, orders, paidSalaries))
        ];
        return rows;
    }
}
