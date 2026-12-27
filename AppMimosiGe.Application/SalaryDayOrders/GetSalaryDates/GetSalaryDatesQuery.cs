using System;
using AppMimosiGeShared.Contracts.V1.Responses;
using SystemTools.Application.Abstractions.Messaging;

namespace AppMimosiGe.Application.SalaryDayOrders.GetSalaryDates;

public sealed record GetSalaryDatesQuery(DateTime? Month) : IQuery<SalaryDatesResponse>;
