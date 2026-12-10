using AppMimosiGeShared.Contracts.V1.Responses;
using SystemTools.Application.Abstractions.Messaging;

namespace AppMimosiGe.Application.SalaryOrders.GetSalaryOrderFormLookups;

public sealed record GetSalaryOrderFormLookupsQuery : IQuery<SalaryOrderFormLookupsResponse>;
