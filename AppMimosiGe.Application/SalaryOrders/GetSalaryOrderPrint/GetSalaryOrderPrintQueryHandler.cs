using System.Threading;
using System.Threading.Tasks;
using AppMimosiGeShared.Contracts.Errors;
using AppMimosiGeShared.Contracts.V1.Responses;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.SharedKernel;

namespace AppMimosiGe.Application.SalaryOrders.GetSalaryOrderPrint;

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class GetSalaryOrderPrintQueryHandler(ISalaryOrdersRepository repository)
    : IQueryHandler<GetSalaryOrderPrintQuery, SalaryOrderPrintResponse>
{
    public async Task<Result<SalaryOrderPrintResponse>> Handle(GetSalaryOrderPrintQuery request,
        CancellationToken cancellationToken)
    {
        SalaryOrderPrintResponse? print = await repository.GetPrint(request.OrderId, cancellationToken);
        return print is null ? SalaryOrderErrors.SalaryOrderNotFound : print;
    }
}
