using System.Collections.Generic;
using AppMimosiGeShared.Contracts.V1.Responses;
using SystemTools.Application.Abstractions.Messaging;

namespace AppMimosiGe.Application.WeekDaysOrders.GetWeekDaysOrders;

public sealed record GetWeekDaysOrdersQuery : IQuery<List<WeekDaysOrderResponse>>;
