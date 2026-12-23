using AppMimosiGeShared.Contracts.V1.Requests;
using SystemTools.Application.Abstractions.Messaging;

namespace AppMimosiGe.Application.WeekDaysOrders.UpdateWeekDaysOrder;

public sealed record UpdateWeekDaysOrderCommand(int OrderId, WeekDaysOrderRequest? Request) : ICommand;
