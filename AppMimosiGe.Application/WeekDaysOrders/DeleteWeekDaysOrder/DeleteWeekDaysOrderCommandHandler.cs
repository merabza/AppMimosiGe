using System;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGeShared.Contracts.Errors;
using MimosiGeCore.Domain.Models;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.Domain.Abstractions;
using SystemTools.SharedKernel;

namespace AppMimosiGe.Application.WeekDaysOrders.DeleteWeekDaysOrder;

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class DeleteWeekDaysOrderCommandHandler(
    IWeekDaysOrdersRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<DeleteWeekDaysOrderCommand>
{
    //დღეები ბრძანებასთან ერთად იშლება; მის პერიოდში წინა ბრძანება მოქმედებს. ნომერი თავიდან აღარ გაიცემა
    public async Task<Result> Handle(DeleteWeekDaysOrderCommand command, CancellationToken cancellationToken)
    {
        WeekDaysOrder? order = await repository.GetOrderForChange(command.OrderId, cancellationToken);
        if (order is null)
        {
            return Result.Failure(WeekDaysOrderErrors.WeekDaysOrderNotFound);
        }

        if (await WeekDaysOrderChecks.Check(repository, order, timeProvider.GetLocalNow().Date,
                [order.EffectiveDate], cancellationToken) is { } error)
        {
            return Result.Failure(error);
        }

        repository.RemoveOrder(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
