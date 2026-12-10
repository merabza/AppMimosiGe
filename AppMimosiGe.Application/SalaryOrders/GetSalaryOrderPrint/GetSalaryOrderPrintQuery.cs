using AppMimosiGeShared.Contracts.V1.Responses;
using SystemTools.Application.Abstractions.Messaging;

namespace AppMimosiGe.Application.SalaryOrders.GetSalaryOrderPrint;

public sealed record GetSalaryOrderPrintQuery(int OrderId) : IQuery<SalaryOrderPrintResponse>;
