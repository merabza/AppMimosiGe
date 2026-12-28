using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.SalaryDayOrders.Models;
using AppMimosiGeShared.Contracts.Errors;
using MimosiGeCore.Domain.Models;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.Domain.Abstractions;
using SystemTools.SharedKernel;

namespace AppMimosiGe.Application.SalaryDayOrders.DeleteSalaryDayOrder;

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class DeleteSalaryDayOrderCommandHandler(
    ISalaryDayOrdersRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<DeleteSalaryDayOrderCommand>
{
    //კვირის დღეებს ბაზა კასკადით შლის; ნომერი თავიდან აღარ გაიცემა
    public async Task<Result> Handle(DeleteSalaryDayOrderCommand command, CancellationToken cancellationToken)
    {
        SalaryDayOrder? order = await repository.GetOrderForChange(command.OrderId, cancellationToken);
        if (order is null)
        {
            return Result.Failure(SalaryDayOrderErrors.SalaryDayOrderNotFound);
        }

        DateTime today = timeProvider.GetLocalNow().Date;
        List<SalaryDayOrderData> orders = await repository.GetOrders(cancellationToken);
        if (SalaryDayOrderLock.FindPaidHeader(order.Id, orders,
                await repository.GetPaidHeaders(today, cancellationToken)) is
            { } paidHeader)
        {
            return Result.Failure(
                SalaryDayOrderErrors.SalaryDayOrderIsLocked(paidHeader.ChargeDate, paidHeader.TransferDate));
        }

        await TuitionPayDaySync.Run(repository, orders, order.Id, null, today, cancellationToken);
        repository.RemoveOrder(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
