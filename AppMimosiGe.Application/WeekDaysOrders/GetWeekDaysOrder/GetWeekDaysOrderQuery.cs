using AppMimosiGeShared.Contracts.V1.Responses;
using SystemTools.Application.Abstractions.Messaging;

namespace AppMimosiGe.Application.WeekDaysOrders.GetWeekDaysOrder;

public sealed record GetWeekDaysOrderQuery(int OrderId) : IQuery<WeekDaysOrderResponse>;
