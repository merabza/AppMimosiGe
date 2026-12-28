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

namespace AppMimosiGe.Application.SalaryOrders.UpdateSalaryOrder;

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class UpdateSalaryOrderCommandHandler(
    ISalaryOrdersRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<UpdateSalaryOrderCommand>
{
    //ბრძანების სახე არ იცვლება; მოხსნილი დანიშვნა (D223) და ჩაკეტილი ბრძანება (D230) აღარ იცვლება, სწავლის საფასურის
    //ჩაკეტილ ბრძანებას კი დასრულების თარიღი ეცვლება (AppMimosiGe#14). ნომერი და
    //გამოცემის თარიღი რჩება; ცვლილება უწყისებში შემდეგ გამოთვლაზე აისახება
    public async Task<Result> Handle(UpdateSalaryOrderCommand command, CancellationToken cancellationToken)
    {
        //ვალიდატორი (ValidationDecorator) Request-ის null-ობას და ფორმის წესებს უკვე ამოწმებს
        SalaryOrderRequest request = command.Request!;
        SalaryOrder? order = await repository.GetOrderForChange(command.OrderId, cancellationToken);
        if (order is null)
        {
            return Result.Failure(SalaryOrderErrors.SalaryOrderNotFound);
        }

        if (request.OrderType != (int)order.OrderType)
        {
            return Result.Failure(SalaryOrderErrors.OrderTypeCannotChange);
        }

        if (order.RemovalOrder is not null)
        {
            return Result.Failure(SalaryOrderErrors.AssignmentHasRemoval);
        }

        DateTime now = timeProvider.GetLocalNow().DateTime;
        if (await SalaryOrderLock.Check(repository, order.Id, now.Date, cancellationToken) is { } lockError &&
            !(order.OrderType == ESalaryOrderType.TuitionDeduction &&
              TuitionOrderWriter.ChangesOnlyEndDate(order, request)))
        {
            return Result.Failure(lockError);
        }

        if (await SalaryOrderWriter.Write(repository, order, request, now.Date, cancellationToken) is { } error)
        {
            return Result.Failure(error);
        }

        order.ChangedByUserName = currentUser.Name;
        order.ChangedAt = now;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
