using AppMimosiGeShared.Contracts.V1.Responses;
using SystemTools.Application.Abstractions.Messaging;

namespace AppMimosiGe.Application.SalaryDayOrders.GetSalaryDayOrder;

public sealed record GetSalaryDayOrderQuery(int OrderId) : IQuery<SalaryDayOrderResponse>;
