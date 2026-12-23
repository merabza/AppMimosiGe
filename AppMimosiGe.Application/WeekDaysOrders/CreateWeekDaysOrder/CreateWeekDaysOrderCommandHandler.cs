using System;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.GroupOrders;
using AppMimosiGe.Application.GroupOrders.Models;
using AppMimosiGeShared.Contracts.Errors;
using AppMimosiGeShared.Contracts.V1.Requests;
using BackendCarcass.Application.Identity;
using Microsoft.EntityFrameworkCore;
using MimosiGeCore.Domain.Models;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.Domain.Abstractions;
using SystemTools.SharedKernel;

namespace AppMimosiGe.Application.WeekDaysOrders.CreateWeekDaysOrder;

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class CreateWeekDaysOrderCommandHandler(
    IWeekDaysOrdersRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    GroupOrdersSettings settings) : ICommandHandler<CreateWeekDaysOrderCommand, int>
{
    //ნომერი, გამოცემის თარიღი, ორგანიზაცია და ხელმომწერი შექმნისას ენიჭება, როგორც ხელფასის ბრძანებას (D226)
    public async Task<Result<int>> Handle(CreateWeekDaysOrderCommand command, CancellationToken cancellationToken)
    {
        //ვალიდატორი (ValidationDecorator) Request-ის null-ობას და ფორმის წესებს უკვე ამოწმებს
        WeekDaysOrderRequest request = command.Request!;
        DateTime now = timeProvider.GetLocalNow().DateTime;
        var order = new WeekDaysOrder
        {
            IssueDate = now.Date,
            OrganizationName = settings.OrganizationName,
            SignerTitle = settings.SignerTitle,
            SignerName = settings.SignerName,
            CreatedByUserName = currentUser.Name,
            CreatedAt = now
        };
        if (await WeekDaysOrderChecks.Check(repository, order, now.Date, [request.EffectiveDate!.Value],
                cancellationToken) is { } error)
        {
            return error;
        }

        OrderNumber number = await repository.NextNumber(OrderNumber.YearOf(now), cancellationToken);
        order.NumberYear = number.NumberYear;
        order.Number = number.Number;
        WeekDaysOrderMapper.Write(order, request);
        repository.AddOrder(order);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return WeekDaysOrderErrors.WeekDaysOrderSavedConcurrently;
        }

        return order.Id;
    }
}
