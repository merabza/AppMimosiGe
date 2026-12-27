using System.Threading;
using System.Threading.Tasks;
using AppMimosiGeShared.Contracts.Errors;
using AppMimosiGeShared.Contracts.V1.Responses;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.SharedKernel;

namespace AppMimosiGe.Application.SalaryDayOrders.GetSalaryDayOrderPrint;

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class GetSalaryDayOrderPrintQueryHandler(ISalaryDayOrdersRepository repository)
    : IQueryHandler<GetSalaryDayOrderPrintQuery, SalaryDayOrderPrintResponse>
{
    public async Task<Result<SalaryDayOrderPrintResponse>> Handle(GetSalaryDayOrderPrintQuery request,
        CancellationToken cancellationToken)
    {
        SalaryDayOrderPrintResponse? print = await repository.GetPrint(request.OrderId, cancellationToken);
        return print is null ? SalaryDayOrderErrors.SalaryDayOrderNotFound : print;
    }
}
