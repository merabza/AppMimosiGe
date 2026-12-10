using AppMimosiGeShared.Contracts.V1.Requests;
using SystemTools.Application.Abstractions.Messaging;

namespace AppMimosiGe.Application.SalaryOrders.UpdateSalaryOrder;

public sealed record UpdateSalaryOrderCommand(int OrderId, SalaryOrderRequest? Request) : ICommand;
