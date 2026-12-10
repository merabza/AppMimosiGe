using System;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGeShared.Contracts.Errors;
using AppMimosiGeShared.Contracts.V1.Responses;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.SharedKernel;

namespace AppMimosiGe.Application.SalaryOrders.GetSalaryOrder;

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class GetSalaryOrderQueryHandler(ISalaryOrdersRepository repository, TimeProvider timeProvider)
    : IQueryHandler<GetSalaryOrderQuery, SalaryOrderResponse>
{
    public async Task<Result<SalaryOrderResponse>> Handle(GetSalaryOrderQuery request,
        CancellationToken cancellationToken)
    {
        SalaryOrderResponse? order =
            await repository.GetOrder(request.OrderId, timeProvider.GetLocalNow().Date, cancellationToken);
        return order is null ? SalaryOrderErrors.SalaryOrderNotFound : order;
    }
}
