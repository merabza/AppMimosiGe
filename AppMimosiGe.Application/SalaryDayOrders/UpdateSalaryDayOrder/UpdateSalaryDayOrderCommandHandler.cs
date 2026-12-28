using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.SalaryDayOrders.Models;
using AppMimosiGeShared.Contracts.Errors;
using BackendCarcass.Application.Identity;
using MimosiGeCore.Domain.Models;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.Domain.Abstractions;
using SystemTools.SharedKernel;

namespace AppMimosiGe.Application.SalaryDayOrders.UpdateSalaryDayOrder;

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class UpdateSalaryDayOrderCommandHandler(
    ISalaryDayOrdersRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<UpdateSalaryDayOrderCommand>
{
    //ნომერი და გამოცემის თარიღი რჩება. უკვე შექმნილი უწყისების თარიღებს ბრძანება არ ცვლის
    public async Task<Result> Handle(UpdateSalaryDayOrderCommand command, CancellationToken cancellationToken)
    {
        SalaryDayOrder? order = await repository.GetOrderForChange(command.OrderId, cancellationToken);
        if (order is null)
        {
            return Result.Failure(SalaryDayOrderErrors.SalaryDayOrderNotFound);
        }

        DateTime now = timeProvider.GetLocalNow().DateTime;
        List<SalaryDayOrderData> orders = await repository.GetOrders(cancellationToken);
        if (SalaryDayOrderLock.FindPaidHeader(order.Id, orders,
                await repository.GetPaidHeaders(now.Date, cancellationToken)) is { } paidHeader)
        {
            return Result.Failure(
                SalaryDayOrderErrors.SalaryDayOrderIsLocked(paidHeader.ChargeDate, paidHeader.TransferDate));
        }

        //ვალიდატორი (ValidationDecorator) Request-ის null-ობას და ფორმის წესებს უკვე ამოწმებს
        if (SalaryDayOrderWriter.Write(order, command.Request!, orders) is { } error)
        {
            return Result.Failure(error);
        }

        await TuitionPayDaySync.Run(repository, orders, order.Id, order, now.Date, cancellationToken);
        order.ChangedByUserName = currentUser.Name;
        order.ChangedAt = now;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
