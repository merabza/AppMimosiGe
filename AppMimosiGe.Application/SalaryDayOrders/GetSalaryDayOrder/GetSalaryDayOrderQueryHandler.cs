using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGeShared.Contracts.Errors;
using AppMimosiGeShared.Contracts.V1.Responses;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.SharedKernel;

namespace AppMimosiGe.Application.SalaryDayOrders.GetSalaryDayOrder;

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class GetSalaryDayOrderQueryHandler(ISalaryDayOrdersRepository repository, TimeProvider timeProvider)
    : IQueryHandler<GetSalaryDayOrderQuery, SalaryDayOrderResponse>
{
    public async Task<Result<SalaryDayOrderResponse>> Handle(GetSalaryDayOrderQuery request,
        CancellationToken cancellationToken)
    {
        List<SalaryDayOrderResponse> orders =
            await SalaryDayOrderReader.Read(repository, timeProvider.GetLocalNow().Date, cancellationToken);
        SalaryDayOrderResponse? order = orders.Find(x => x.Id == request.OrderId);
        return order is null ? SalaryDayOrderErrors.SalaryDayOrderNotFound : order;
    }
}
