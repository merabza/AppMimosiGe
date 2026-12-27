using AppMimosiGeShared.Contracts.V1.Responses;
using SystemTools.Application.Abstractions.Messaging;

namespace AppMimosiGe.Application.SalaryDayOrders.GetSalaryDayOrderPrint;

public sealed record GetSalaryDayOrderPrintQuery(int OrderId) : IQuery<SalaryDayOrderPrintResponse>;
