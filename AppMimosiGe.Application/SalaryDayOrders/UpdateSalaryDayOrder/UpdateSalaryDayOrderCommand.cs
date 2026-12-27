using AppMimosiGeShared.Contracts.V1.Requests;
using SystemTools.Application.Abstractions.Messaging;

namespace AppMimosiGe.Application.SalaryDayOrders.UpdateSalaryDayOrder;

public sealed record UpdateSalaryDayOrderCommand(int OrderId, SalaryDayOrderRequest? Request) : ICommand;
