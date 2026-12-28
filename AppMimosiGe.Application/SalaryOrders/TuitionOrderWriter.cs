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
///     სწავლის საფასურის ბრძანების შემოწმება ბაზით და ჩაწერა (AppMimosiGe#14). ფორმის წესებს SalaryOrderRequestValidator
///     უკვე ამოწმებს. ბრძანება თანამშრომლის კონტრაქტის პერიოდში იწყება და მოსწავლის კონტრაქტის სასწავლო წლის შიგნითაა;
///     ახალი დასრულების თარიღი მომავალშია; მოსწავლეს იმავე დროს სხვა ასეთი ბრძანება არ აქვს. მოსწავლის კონტრაქტის არჩევისას
///     მის გადახდის რიცხვად ხელფასის დარიცხვის რიცხვი იწერება
/// </summary>
public static class TuitionOrderWriter
{
    public static async Task<Error?> Write(ISalaryOrdersRepository repository, SalaryOrder order,
        SalaryOrderRequest request, DateTime today, CancellationToken cancellationToken)
    {
        DateTime orderDate = request.OrderDate!.Value.Date;
        DateTime? endDate = request.EndDate?.Date;
        SalaryOrderEmployeeResponse? employee =
            await repository.GetEmployee(request.TeacherContractId!.Value, cancellationToken);
        if (CheckEmployee(employee, orderDate) is { } employeeError)
        {
            return employeeError;
        }

        StudentContract? studentContract =
            await repository.GetStudentContractForChange(request.StudentContractId!.Value, cancellationToken);
        if (studentContract is null)
        {
            return SalaryOrderErrors.StudentNotFound;
        }

        if (CheckDates(studentContract.AcademicYear, orderDate, endDate, order.EndDate?.Date, today) is
            { } datesError)
        {
            return datesError;
        }

        DateTime lastDate = endDate ?? LastDate(studentContract.AcademicYear);
        List<StudentTuitionOrder> studentOrders =
            await repository.GetTuitionOrdersOfStudent(studentContract.StudentHumanId, cancellationToken);
        if (studentOrders.Find(x => x.OrderId != order.Id && x.StartDate <= lastDate && orderDate <= x.LastDate) is
            { } overlap)
        {
            return SalaryOrderErrors.StudentHasTuitionOrder(overlap.Number, overlap.EmployeeName);
        }

        if (order.StudentContractId != studentContract.ScId)
        {
            int? salaryDay = await repository.GetSalaryDay(cancellationToken);
            if (salaryDay is null)
            {
                return SalaryOrderErrors.SalaryDayOrderIsRequired;
            }

            studentContract.DesiredMonthlyPaymentDay = salaryDay;
        }

        order.OrderDate = orderDate;
        order.TeacherContractId = employee!.Id;
        order.StudentContractId = studentContract.ScId;
        order.FundingPercent = request.FundingPercent;
        order.EndDate = endDate;
        return null;
    }

    //ჩაკეტილ ბრძანებაში (D230) მხოლოდ დასრულების თარიღი იცვლება
    public static bool ChangesOnlyEndDate(SalaryOrder order, SalaryOrderRequest request)
    {
        return request.OrderDate?.Date == order.OrderDate.Date &&
               request.TeacherContractId == order.TeacherContractId &&
               request.StudentContractId == order.StudentContractId && request.FundingPercent == order.FundingPercent;
    }

    //სასწავლო წლის ბოლო დღე: FinishDate შემდეგი წლის პირველი დღეა (CurrentAcademicYear)
    private static DateTime LastDate(AcademicYear academicYear)
    {
        return academicYear.FinishDate.Date.AddDays(-1);
    }

    //ინდ. მეწარმესაც შეიძლება საფასური დაუკავდეს, ამიტომ ხელფასის დანიშვნისგან განსხვავებით აქ არ იკრძალება
    internal static Error? CheckEmployee(SalaryOrderEmployeeResponse? employee, DateTime orderDate)
    {
        if (employee is null)
        {
            return SalaryOrderErrors.EmployeeNotFound;
        }

        if (orderDate < employee.ContractDate.Date)
        {
            return SalaryOrderErrors.TuitionDateBeforeEmployeeContract;
        }

        return employee.ContractEndDate is { } contractEndDate && orderDate > contractEndDate.Date
            ? SalaryOrderErrors.TuitionDateAfterEmployeeContract
            : null;
    }

    //უცვლელი დასრულების თარიღი შეიძლება უკვე წარსულში იყოს
    private static Error? CheckDates(AcademicYear academicYear, DateTime orderDate, DateTime? endDate,
        DateTime? savedEndDate, DateTime today)
    {
        DateTime startDate = academicYear.StartDate.Date;
        DateTime lastDate = LastDate(academicYear);
        if (orderDate < startDate || orderDate > lastDate || endDate > lastDate)
        {
            return SalaryOrderErrors.TuitionDatesOutsideAcademicYear(startDate, lastDate);
        }

        if (endDate < orderDate)
        {
            return SalaryOrderErrors.EndDateBeforeOrderDate;
        }

        return endDate != savedEndDate && endDate <= today ? SalaryOrderErrors.EndDateMustBeInFuture : null;
    }
}
