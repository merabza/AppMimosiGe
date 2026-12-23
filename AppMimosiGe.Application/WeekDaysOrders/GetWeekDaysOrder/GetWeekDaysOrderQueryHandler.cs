using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGeShared.Contracts.Errors;
using AppMimosiGeShared.Contracts.V1.Responses;
using MimosiGeCore.Domain.Models;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.SharedKernel;

namespace AppMimosiGe.Application.WeekDaysOrders.GetWeekDaysOrder;

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class GetWeekDaysOrderQueryHandler(IWeekDaysOrdersRepository repository, TimeProvider timeProvider)
    : IQueryHandler<GetWeekDaysOrderQuery, WeekDaysOrderResponse>
{
    public async Task<Result<WeekDaysOrderResponse>> Handle(GetWeekDaysOrderQuery request,
        CancellationToken cancellationToken)
    {
        List<WeekDaysOrder> orders = await repository.GetOrders(cancellationToken);
        WeekDaysOrder? order = orders.Find(x => x.Id == request.OrderId);
        return order is null
            ? WeekDaysOrderErrors.WeekDaysOrderNotFound
            : WeekDaysOrderMapper.ToResponse(order, orders,
                await repository.GetPaidSalaries(timeProvider.GetLocalNow().Date, cancellationToken));
    }
}
