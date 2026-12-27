using System;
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

        if (SalaryDayOrderLock.FindPaidHeader(order.Id, await repository.GetOrders(cancellationToken),
                await repository.GetPaidHeaders(timeProvider.GetLocalNow().Date, cancellationToken)) is
            { } paidHeader)
        {
            return Result.Failure(
                SalaryDayOrderErrors.SalaryDayOrderIsLocked(paidHeader.ChargeDate, paidHeader.TransferDate));
        }

        repository.RemoveOrder(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
