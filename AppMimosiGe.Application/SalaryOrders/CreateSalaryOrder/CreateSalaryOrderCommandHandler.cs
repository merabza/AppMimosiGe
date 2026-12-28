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

namespace AppMimosiGe.Application.SalaryOrders.CreateSalaryOrder;

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class CreateSalaryOrderCommandHandler(
    ISalaryOrdersRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    GroupOrdersSettings settings) : ICommandHandler<CreateSalaryOrderCommand, int>
{
    //ნომერი, გამოცემის თარიღი, ორგანიზაცია და ხელმომწერი შექმნისას ენიჭება (D226): ნომრის წელი გამოცემის წელია,
    //ორგანიზაცია და ხელმომწერი ბრძანებების კონფიგურაციიდან მოდის (სექცია "GroupOrders", D193)
    public async Task<Result<int>> Handle(CreateSalaryOrderCommand command, CancellationToken cancellationToken)
    {
        //ვალიდატორი (ValidationDecorator) Request-ის null-ობას და ფორმის წესებს უკვე ამოწმებს
        SalaryOrderRequest request = command.Request!;
        DateTime now = timeProvider.GetLocalNow().DateTime;
        var order = new SalaryOrder
        {
            OrderType = (ESalaryOrderType)request.OrderType,
            OrganizationName = settings.OrganizationName,
            SignerTitle = settings.SignerTitle,
            SignerName = settings.SignerName,
            CreatedByUserName = currentUser.Name,
            CreatedAt = now
        };
        if (await SalaryOrderWriter.Write(repository, order, request, now.Date, cancellationToken) is { } error)
        {
            return error;
        }

        //OrderNumber.YearOf წლის ბოლო ორ ციფრს იღებს; აქ გამოცემის წლისას
        OrderNumber number = await repository.NextNumber(OrderNumber.YearOf(now), cancellationToken);
        order.NumberYear = number.NumberYear;
        order.Number = number.Number;
        order.IssueDate = now.Date;
        repository.AddOrder(order);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return SalaryOrderErrors.OrderSavedConcurrently;
        }

        return order.Id;
    }
}
