using AppMimosiGeShared.Contracts.V1.Requests;
using SystemTools.Application.Abstractions.Messaging;

namespace AppMimosiGe.Application.WeekDaysOrders.CreateWeekDaysOrder;

public sealed record CreateWeekDaysOrderCommand(WeekDaysOrderRequest? Request) : ICommand<int>;
