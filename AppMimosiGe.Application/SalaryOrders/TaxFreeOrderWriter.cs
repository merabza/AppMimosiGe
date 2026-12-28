using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.SalaryOrders.Models;
using AppMimosiGeShared.Contracts.Errors;
using AppMimosiGeShared.Contracts.V1.Requests;
using AppMimosiGeShared.Contracts.V1.Responses;
using MimosiGeCore.Domain.Models;
using SystemTools.SharedKernel;

namespace AppMimosiGe.Application.SalaryOrders;

/// <summary>
///     დაუბეგრავი მინიმუმისა და მისი გაუქმების ბრძანებების შემოწმება ბაზით და ჩაწერა (AppMimosiGe#17). ფორმის წესებს
///     SalaryOrderRequestValidator უკვე ამოწმებს. ბრძანება ადამიანზე მოქმედებს, მისი ყველა კონტრაქტით, შემდეგ ასეთ
///     ბრძანებამდე; ამიტომ ერთ დღეს ერთი ბრძანება შეიძლება იყოს, გაუქმებას კი მანამდე მოქმედი მინიმუმი სჭირდება
/// </summary>
public static class TaxFreeOrderWriter
{
    public static async Task<Error?> Write(ISalaryOrdersRepository repository, SalaryOrder order,
        SalaryOrderRequest request, CancellationToken cancellationToken)
    {
        DateTime orderDate = request.OrderDate!.Value.Date;
        SalaryOrderEmployeeResponse? employee =
            await repository.GetEmployee(request.TeacherContractId!.Value, cancellationToken);
        if (TuitionOrderWriter.CheckEmployee(employee, orderDate) is { } employeeError)
        {
            return employeeError;
        }

        if (employee!.IndEnt)
        {
            return SalaryOrderErrors.TaxFreeEmployeeIsIndividualEntrepreneur;
        }

        List<EmployeeTaxFreeOrder> otherOrders =
        [
            .. (await repository.GetTaxFreeOrdersOfEmployee(employee.Id, cancellationToken)).Where(x =>
                x.OrderId != order.Id)
        ];
        if (otherOrders.Find(x => x.OrderDate.Date == orderDate) is { } sameDateOrder)
        {
            return SalaryOrderErrors.TaxFreeOrderOfSameDate(sameDateOrder.Number);
        }

        bool isMinimum = order.OrderType == ESalaryOrderType.TaxFreeMinimum;
        if (!isMinimum && otherOrders.Where(x => x.OrderDate < orderDate).MaxBy(x => x.OrderDate) is not
                { OrderType: ESalaryOrderType.TaxFreeMinimum })
        {
            return SalaryOrderErrors.TaxFreeMinimumNotFound;
        }

        order.OrderDate = orderDate;
        order.TeacherContractId = employee.Id;
        order.TaxFreeAmount = isMinimum ? request.TaxFreeAmount : null;
        return null;
    }
}
