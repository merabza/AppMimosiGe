using SystemTools.Application.Abstractions.Messaging;

namespace AppMimosiGe.Application.SalaryOrders.DeleteSalaryOrder;

public sealed record DeleteSalaryOrderCommand(int OrderId) : ICommand;
