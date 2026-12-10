using System.Collections.Generic;
using AppMimosiGeShared.Contracts.V1.Responses;
using SystemTools.Application.Abstractions.Messaging;

namespace AppMimosiGe.Application.SalaryOrders.GetSalaryOrders;

public sealed record GetSalaryOrdersQuery : IQuery<List<SalaryOrderRowResponse>>;
