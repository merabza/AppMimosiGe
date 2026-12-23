using AppMimosiGeShared.Contracts.V1.Responses;
using SystemTools.Application.Abstractions.Messaging;

namespace AppMimosiGe.Application.WeekDaysOrders.GetWeekDaysOrderPrint;

public sealed record GetWeekDaysOrderPrintQuery(int OrderId) : IQuery<WeekDaysOrderPrintResponse>;
