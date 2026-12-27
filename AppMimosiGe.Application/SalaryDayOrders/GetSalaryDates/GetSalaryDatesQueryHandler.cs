using System;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.SalaryDayOrders.Models;
using AppMimosiGeShared.Contracts.Errors;
using AppMimosiGeShared.Contracts.V1.Responses;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.SharedKernel;

namespace AppMimosiGe.Application.SalaryDayOrders.GetSalaryDates;

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class GetSalaryDatesQueryHandler(ISalaryDayOrdersRepository repository)
    : IQueryHandler<GetSalaryDatesQuery, SalaryDatesResponse>
{
    //თარიღები უწყისის ფორმას ავსებს და არ ინახება: ოპერატორს მათი შეცვლა შეუძლია. ValidationDecorator query-ებს არ
    //ამოწმებს, ამიტომ თვე აქ მოწმდება
    public async Task<Result<SalaryDatesResponse>> Handle(GetSalaryDatesQuery request,
        CancellationToken cancellationToken)
    {
        if (request.Month is not { } month)
        {
            return SalaryErrors.SalaryMonthIsRequired;
        }

        SalaryDayOrderData? order = SalaryDates.InForce(await repository.GetOrders(cancellationToken), month);
        if (order is null)
        {
            return new SalaryDatesResponse(null, null, null);
        }

        DateTime chargeDate = SalaryDates.ChargeDate(month, order.SalaryDay);
        DateTime transferDate = SalaryDates.TransferDate(chargeDate, order.OfficialNonWorkingWeekDayIds,
            await repository.GetOfficialHolidays(cancellationToken));
        return new SalaryDatesResponse(chargeDate, transferDate, order.Number.ToString());
    }
}
