using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.GroupOrders;
using AppMimosiGe.Application.GroupOrders.Models;
using AppMimosiGe.Application.SalaryDayOrders.Models;
using AppMimosiGe.Application.SalaryOrders;
using AppMimosiGeShared.Contracts.Errors;
using BackendCarcass.Application.Identity;
using Microsoft.EntityFrameworkCore;
using MimosiGeCore.Domain.Models;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.Domain.Abstractions;
using SystemTools.SharedKernel;

namespace AppMimosiGe.Application.SalaryDayOrders.CreateSalaryDayOrder;

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class CreateSalaryDayOrderCommandHandler(
    ISalaryDayOrdersRepository repository,
    ISalaryOrdersRepository salaryOrdersRepository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    GroupOrdersSettings settings) : ICommandHandler<CreateSalaryDayOrderCommand, int>
{
    //ნომერი, გამოცემის თარიღი, ორგანიზაცია და ხელმომწერი ხელფასის სხვა ბრძანებებივით ენიჭება (D226), ნომერი მათთან
    //საერთო მთვლელიდან
    public async Task<Result<int>> Handle(CreateSalaryDayOrderCommand command, CancellationToken cancellationToken)
    {
        DateTime now = timeProvider.GetLocalNow().DateTime;
        var order = new SalaryDayOrder
        {
            OrganizationName = settings.OrganizationName,
            SignerTitle = settings.SignerTitle,
            SignerName = settings.SignerName,
            CreatedByUserName = currentUser.Name,
            CreatedAt = now
        };

        //ვალიდატორი (ValidationDecorator) Request-ის null-ობას და ფორმის წესებს უკვე ამოწმებს
        List<SalaryDayOrderData> orders = await repository.GetOrders(cancellationToken);
        if (SalaryDayOrderWriter.Write(order, command.Request!, orders) is { } error)
        {
            return error;
        }

        await TuitionPayDaySync.Run(repository, orders, order.Id, order, now.Date, cancellationToken);

        OrderNumber number =
            await salaryOrdersRepository.NextNumber(OrderNumber.YearOf(now), cancellationToken);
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
