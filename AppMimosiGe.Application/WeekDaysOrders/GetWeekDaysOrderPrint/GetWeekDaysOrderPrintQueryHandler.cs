using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGeShared.Contracts.Errors;
using AppMimosiGeShared.Contracts.V1.Responses;
using MimosiGeCore.Domain.Models;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.SharedKernel;

namespace AppMimosiGe.Application.WeekDaysOrders.GetWeekDaysOrderPrint;

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class GetWeekDaysOrderPrintQueryHandler(IWeekDaysOrdersRepository repository)
    : IQueryHandler<GetWeekDaysOrderPrintQuery, WeekDaysOrderPrintResponse>
{
    public async Task<Result<WeekDaysOrderPrintResponse>> Handle(GetWeekDaysOrderPrintQuery request,
        CancellationToken cancellationToken)
    {
        List<WeekDaysOrder> orders = await repository.GetOrders(cancellationToken);
        WeekDaysOrder? order = orders.Find(x => x.Id == request.OrderId);
        return order is null ? WeekDaysOrderErrors.WeekDaysOrderNotFound : WeekDaysOrderMapper.ToPrint(order);
    }
}
