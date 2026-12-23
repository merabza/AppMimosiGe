using SystemTools.Application.Abstractions.Messaging;

namespace AppMimosiGe.Application.WeekDaysOrders.DeleteWeekDaysOrder;

public sealed record DeleteWeekDaysOrderCommand(int OrderId) : ICommand;
