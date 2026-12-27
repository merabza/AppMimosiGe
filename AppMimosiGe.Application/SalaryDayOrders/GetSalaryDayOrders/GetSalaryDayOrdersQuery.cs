using System.Collections.Generic;
using AppMimosiGeShared.Contracts.V1.Responses;
using SystemTools.Application.Abstractions.Messaging;

namespace AppMimosiGe.Application.SalaryDayOrders.GetSalaryDayOrders;

public sealed record GetSalaryDayOrdersQuery : IQuery<List<SalaryDayOrderResponse>>;
