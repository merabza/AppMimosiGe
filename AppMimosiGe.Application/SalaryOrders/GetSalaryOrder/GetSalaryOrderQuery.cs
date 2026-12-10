using AppMimosiGeShared.Contracts.V1.Responses;
using SystemTools.Application.Abstractions.Messaging;

namespace AppMimosiGe.Application.SalaryOrders.GetSalaryOrder;

public sealed record GetSalaryOrderQuery(int OrderId) : IQuery<SalaryOrderResponse>;
