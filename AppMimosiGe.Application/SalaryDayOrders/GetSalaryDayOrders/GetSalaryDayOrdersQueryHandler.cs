using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGeShared.Contracts.V1.Responses;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.SharedKernel;

namespace AppMimosiGe.Application.SalaryDayOrders.GetSalaryDayOrders;

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class GetSalaryDayOrdersQueryHandler(ISalaryDayOrdersRepository repository, TimeProvider timeProvider)
    : IQueryHandler<GetSalaryDayOrdersQuery, List<SalaryDayOrderResponse>>
{
    public async Task<Result<List<SalaryDayOrderResponse>>> Handle(GetSalaryDayOrdersQuery request,
        CancellationToken cancellationToken)
    {
        return await SalaryDayOrderReader.Read(repository, timeProvider.GetLocalNow().Date, cancellationToken);
    }
}
