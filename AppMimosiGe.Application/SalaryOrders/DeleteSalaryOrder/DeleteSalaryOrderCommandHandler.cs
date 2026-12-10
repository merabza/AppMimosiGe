using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGeShared.Contracts.Errors;
using MimosiGeCore.Domain.Models;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.Domain.Abstractions;
using SystemTools.SharedKernel;

namespace AppMimosiGe.Application.SalaryOrders.DeleteSalaryOrder;

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class DeleteSalaryOrderCommandHandler(
    ISalaryOrdersRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<DeleteSalaryOrderCommand>
{
    //მოხსნილი დანიშვნა ჯერ მოხსნის წაშლას ელოდება (D223), ჩაკეტილი ბრძანება არ იშლება (D230). ბრძანების მდგენელები
    //(მხოლოდ გაუცემელ უწყისებში) ბრძანებასთან ერთად იშლება, კავშირებს ბაზა კასკადით შლის; სტრიქონები შემდეგ
    //გამოთვლაზე იცვლება. ნომერი თავიდან აღარ გაიცემა
    public async Task<Result> Handle(DeleteSalaryOrderCommand command, CancellationToken cancellationToken)
    {
        SalaryOrder? order = await repository.GetOrderForChange(command.OrderId, cancellationToken);
        if (order is null)
        {
            return Result.Failure(SalaryOrderErrors.SalaryOrderNotFound);
        }

        if (order.RemovalOrder is not null)
        {
            return Result.Failure(SalaryOrderErrors.AssignmentHasRemoval);
        }

        if (await SalaryOrderLock.Check(repository, order.Id, timeProvider.GetLocalNow().Date, cancellationToken) is
            { } lockError)
        {
            return Result.Failure(lockError);
        }

        foreach (SalaryPart part in order.SalaryParts.ToList())
        {
            repository.RemovePart(part);
        }

        repository.RemoveOrder(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
