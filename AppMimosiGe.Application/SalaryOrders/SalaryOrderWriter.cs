using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.Salary.Models;
using AppMimosiGeShared.Contracts.Errors;
using AppMimosiGeShared.Contracts.V1.Requests;
using AppMimosiGeShared.Contracts.V1.Responses;
using MimosiGeCore.Domain.Models;
using SystemTools.SharedKernel;

namespace AppMimosiGe.Application.SalaryOrders;

/// <summary>
///     ბრძანების ველების შემოწმება ბაზით და ჩაწერა (შექმნა და შეცვლა). ფორმის წესებს (სახე, თარიღი, სავალდებულო ველები,
///     დადებითი თანხა) SalaryOrderRequestValidator უკვე ამოწმებს.
///     დანიშვნა: თანამშრომელი არსებობს და ინდ. მეწარმე არაა, თარიღი კონტრაქტის პერიოდშია, ხელფასის სახე დანამატის ტიპია
///     (ტიპი 1-ის გარდა), დარიცხული უწყისის ბადეზეა (D225); საპენსიოს, საშემოსავლოს და ხელზე ასაღებს სერვერი ითვლის;
///     სამუშაო კვირის დღეები მოთხოვნისაა (AppMimosiGe#16).
///     მოხსნა: დანიშვნა არსებობს, მას სხვა მოხსნა არ აქვს და მოხსნის თარიღი დანიშვნისაზე გვიანია (D223).
///     სწავლის საფასურის ბრძანებას TuitionOrderWriter წერს, დაუბეგრავი მინიმუმისას კი TaxFreeOrderWriter
/// </summary>
public static class SalaryOrderWriter
{
    public static async Task<Error?> Write(ISalaryOrdersRepository repository, SalaryOrder order,
        SalaryOrderRequest request, DateTime today, CancellationToken cancellationToken)
    {
        return order.OrderType switch
        {
            ESalaryOrderType.Assignment => await WriteAssignment(repository, order, request, cancellationToken),
            ESalaryOrderType.TuitionDeduction => await TuitionOrderWriter.Write(repository, order, request, today,
                cancellationToken),
            ESalaryOrderType.TaxFreeMinimum or ESalaryOrderType.TaxFreeMinimumCancellation =>
                await TaxFreeOrderWriter.Write(repository, order, request, cancellationToken),
            _ => await WriteRemoval(repository, order, request, cancellationToken)
        };
    }

    private static async Task<Error?> WriteAssignment(ISalaryOrdersRepository repository, SalaryOrder order,
        SalaryOrderRequest request, CancellationToken cancellationToken)
    {
        DateTime orderDate = request.OrderDate!.Value.Date;
        decimal grossAmount = request.GrossAmount!.Value;
        SalaryOrderEmployeeResponse? employee =
            await repository.GetEmployee(request.TeacherContractId!.Value, cancellationToken);
        Error? employeeError = CheckEmployee(employee, orderDate);
        if (employeeError is not null)
        {
            return employeeError;
        }

        if (!await repository.IsSalaryType(request.SalaryPartTypeId!.Value, cancellationToken))
        {
            return SalaryOrderErrors.SalaryTypeIsInvalid;
        }

        bool pensionScheme = employee!.PensionScheme;
        if (!SalaryOrderAmounts.IsRounded(grossAmount, pensionScheme))
        {
            return SalaryOrderErrors.GrossAmountIsNotRounded(
                SalaryOrderAmounts.RoundUpGross(grossAmount, pensionScheme));
        }

        SalaryOrderAmountsResult amounts = SalaryOrderAmounts.FromGross(grossAmount, pensionScheme);
        order.OrderDate = orderDate;
        order.TeacherContractId = employee.Id;
        order.AssignmentOrderId = null;
        order.SalaryPartTypeId = request.SalaryPartTypeId;
        order.GrossAmount = amounts.GrossAmount;
        order.Pension2 = amounts.Pension2;
        order.IncomeTax = amounts.IncomeTax;
        order.NetAmount = amounts.NetAmount;
        WriteWeekDays(order, request.WorkingWeekDayIds!);
        return null;
    }

    //უცვლელი დღეების ჩანაწერები რჩება: იშლება მხოლოდ მოხსნილი და ემატება მხოლოდ ახალი დღე
    private static void WriteWeekDays(SalaryOrder order, IReadOnlyList<int> weekDayIds)
    {
        foreach (SalaryOrderWeekDay day in order.SalaryOrderWeekDays.Where(x => !weekDayIds.Contains(x.WeekDayId))
                     .ToList())
        {
            order.SalaryOrderWeekDays.Remove(day);
        }

        foreach (int weekDayId in weekDayIds.Except(order.SalaryOrderWeekDays.Select(x => x.WeekDayId)).ToList())
        {
            order.SalaryOrderWeekDays.Add(new SalaryOrderWeekDay { WeekDayId = weekDayId });
        }
    }

    private static Error? CheckEmployee(SalaryOrderEmployeeResponse? employee, DateTime orderDate)
    {
        if (employee is null)
        {
            return SalaryOrderErrors.EmployeeNotFound;
        }

        if (employee.IndEnt)
        {
            return SalaryOrderErrors.EmployeeIsIndividualEntrepreneur;
        }

        if (orderDate < employee.ContractDate.Date)
        {
            return SalaryOrderErrors.OrderDateBeforeContract;
        }

        return employee.ContractEndDate is { } contractEndDate && orderDate > contractEndDate.Date
            ? SalaryOrderErrors.OrderDateAfterContractEnd
            : null;
    }

    private static async Task<Error?> WriteRemoval(ISalaryOrdersRepository repository, SalaryOrder order,
        SalaryOrderRequest request, CancellationToken cancellationToken)
    {
        DateTime orderDate = request.OrderDate!.Value.Date;
        SalaryOrder? assignment =
            await repository.GetOrderForChange(request.AssignmentOrderId!.Value, cancellationToken);
        if (assignment is not { OrderType: ESalaryOrderType.Assignment })
        {
            return SalaryOrderErrors.AssignmentNotFound;
        }

        //შეცვლისას დანიშვნის მოხსნა თავად ეს ბრძანებაა
        if (assignment.RemovalOrder is { } removal && removal.Id != order.Id)
        {
            return SalaryOrderErrors.AssignmentAlreadyRemoved;
        }

        if (orderDate <= assignment.OrderDate.Date)
        {
            return SalaryOrderErrors.RemovalDateMustBeAfterAssignmentDate;
        }

        order.OrderDate = orderDate;
        order.AssignmentOrderId = assignment.Id;
        order.AssignmentOrder = assignment;
        order.TeacherContractId = assignment.TeacherContractId;
        order.SalaryPartTypeId = null;
        order.GrossAmount = null;
        order.Pension2 = null;
        order.IncomeTax = null;
        order.NetAmount = null;
        return null;
    }
}
