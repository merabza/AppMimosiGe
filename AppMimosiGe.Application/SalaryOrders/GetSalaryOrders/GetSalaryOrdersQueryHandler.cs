using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGeShared.Contracts.V1.Responses;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.SharedKernel;

namespace AppMimosiGe.Application.SalaryOrders.GetSalaryOrders;

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class GetSalaryOrdersQueryHandler(ISalaryOrdersRepository repository, TimeProvider timeProvider)
    : IQueryHandler<GetSalaryOrdersQuery, List<SalaryOrderRowResponse>>
{
    public async Task<Result<List<SalaryOrderRowResponse>>> Handle(GetSalaryOrdersQuery request,
        CancellationToken cancellationToken)
    {
        return await repository.GetOrders(timeProvider.GetLocalNow().Date, cancellationToken);
    }
}
