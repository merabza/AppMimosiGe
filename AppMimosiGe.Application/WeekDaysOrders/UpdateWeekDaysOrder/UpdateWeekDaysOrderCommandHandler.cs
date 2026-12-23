using System;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGeShared.Contracts.Errors;
using AppMimosiGeShared.Contracts.V1.Requests;
using BackendCarcass.Application.Identity;
using MimosiGeCore.Domain.Models;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.Domain.Abstractions;
using SystemTools.SharedKernel;

namespace AppMimosiGe.Application.WeekDaysOrders.UpdateWeekDaysOrder;

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class UpdateWeekDaysOrderCommandHandler(
    IWeekDaysOrdersRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<UpdateWeekDaysOrderCommand>
{
    //ნომერი და გამოცემის თარიღი რჩება; ცვლილება უწყისებში შემდეგ გამოთვლაზე აისახება
    public async Task<Result> Handle(UpdateWeekDaysOrderCommand command, CancellationToken cancellationToken)
    {
        //ვალიდატორი (ValidationDecorator) Request-ის null-ობას და ფორმის წესებს უკვე ამოწმებს
        WeekDaysOrderRequest request = command.Request!;
        WeekDaysOrder? order = await repository.GetOrderForChange(command.OrderId, cancellationToken);
        if (order is null)
        {
            return Result.Failure(WeekDaysOrderErrors.WeekDaysOrderNotFound);
        }

        DateTime now = timeProvider.GetLocalNow().DateTime;
        if (await WeekDaysOrderChecks.Check(repository, order, now.Date,
                [order.EffectiveDate, request.EffectiveDate!.Value], cancellationToken) is { } error)
        {
            return Result.Failure(error);
        }

        WeekDaysOrderMapper.Write(order, request);
        order.ChangedByUserName = currentUser.Name;
        order.ChangedAt = now;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
