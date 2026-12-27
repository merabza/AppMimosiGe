using SystemTools.Application.Abstractions.Messaging;

namespace AppMimosiGe.Application.SalaryDayOrders.DeleteSalaryDayOrder;

public sealed record DeleteSalaryDayOrderCommand(int OrderId) : ICommand;
