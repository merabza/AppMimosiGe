using System.Threading;
using System.Threading.Tasks;
using AppMimosiGeShared.Contracts.V1.Responses;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.SharedKernel;

namespace AppMimosiGe.Application.SalaryOrders.GetSalaryOrderFormLookups;

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class GetSalaryOrderFormLookupsQueryHandler(ISalaryOrdersRepository repository)
    : IQueryHandler<GetSalaryOrderFormLookupsQuery, SalaryOrderFormLookupsResponse>
{
    public async Task<Result<SalaryOrderFormLookupsResponse>> Handle(GetSalaryOrderFormLookupsQuery request,
        CancellationToken cancellationToken)
    {
        return new SalaryOrderFormLookupsResponse(await repository.GetEmployees(cancellationToken),
            await repository.GetSalaryTypes(cancellationToken), await repository.GetAssignments(cancellationToken),
            await repository.GetStudents(cancellationToken));
    }
}
