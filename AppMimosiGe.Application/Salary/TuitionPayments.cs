using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.Balances;
using AppMimosiGe.Application.Balances.Models;
using AppMimosiGe.Application.Salary.Models;
using AppMimosiGeShared.Contracts.Errors;
using MimosiGeCore.Domain.Models;
using SystemTools.SharedKernel;

namespace AppMimosiGe.Application.Salary;

/// <summary>
///     უწყისით ხელფასიდან დაკავებული სწავლის საფასურის გადახდები (AppMimosiGe#14): დავალიანების წაკითხვა მათ გარეშე და
///     გამოთვლის შემდეგ მათი შექმნა, შეცვლა ან წაშლა
/// </summary>
public static class TuitionPayments
{
    //payments: GetSalaryPaymentsForChange-ის შედეგი. დავალიანებაში არ ითვლება გადახდები, რომლებსაც ეს გამოთვლა თავიდან
    //წერს (ხელახალი გამოთვლა იმავე შედეგს იძლევა), და უფრო გვიანდელი უწყისების გადახდები
    public static async Task<Dictionary<int, decimal>> ReadDebts(ISalaryRepository repository,
        IBalancesRepository balancesRepository, List<TuitionOrderData> orders, List<Payment> payments,
        DateTime chargeDate, CancellationToken cancellationToken)
    {
        if (orders.Count == 0)
        {
            return [];
        }

        Dictionary<int, int> studentByContract =
            await balancesRepository.GetStudentAccountContracts([.. orders.Select(x => x.StudentContractId)],
                cancellationToken);
        int[] scIds = [.. studentByContract.Keys];
        HashSet<int> excludedIds =
        [
            .. payments.Where(x => x.SalaryHeaderId is not null).Select(x => x.Id),
            .. orders.Select(x => FindPayment(payments, x.StudentContractId)?.Id).OfType<int>(),
            .. await repository.GetLaterSalaryPaymentIds(chargeDate, scIds, cancellationToken)
        ];
        return TuitionDebts.Calculate(await balancesRepository.GetCharges(scIds, cancellationToken),
            (await balancesRepository.GetPayments(scIds, cancellationToken)).Where(x => !excludedIds.Contains(x.Id)),
            studentByContract, chargeDate);
    }

    //არსებულ გადახდას თანხა ეცვლება, ახალი იქმნება, ხოლო უწყისის გადახდა, რომელიც აღარ ეკუთვნის, იშლება. შემოწმებული
    //გადახდა არ იცვლება: გამოთვლა ჩერდება
    public static async Task<Error?> Write(ISalaryRepository repository, SalaryHeader header,
        List<TuitionDeduction> deductions, List<Payment> payments, CancellationToken cancellationToken)
    {
        Dictionary<int, Payment?> paymentByOrder = deductions.ToDictionary(x => x.Order.OrderId,
            x => FindPayment(payments, x.Order.StudentContractId));
        List<Payment> obsolete =
        [
            .. payments.Where(x => x.SalaryHeaderId is not null && !paymentByOrder.ContainsValue(x))
        ];
        List<TuitionDeduction> changed =
        [
            .. deductions.Where(x => paymentByOrder[x.Order.OrderId] is not { } payment ||
                                     payment.Amount != x.Amount || payment.PayDate.Date != header.ShChargeDate.Date)
        ];

        List<string> checkedStudents =
        [
            .. changed.Where(x => paymentByOrder[x.Order.OrderId] is { Checked: true })
                .Select(x => x.Order.StudentName),
            .. obsolete.Where(x => x.Checked).Select(StudentName)
        ];
        if (checkedStudents.Count > 0)
        {
            return SalaryErrors.TuitionPaymentsAreChecked(checkedStudents);
        }

        foreach (Payment payment in obsolete)
        {
            repository.RemovePayment(payment);
        }

        foreach (TuitionDeduction deduction in deductions)
        {
            WritePayment(repository, header, deduction, paymentByOrder[deduction.Order.OrderId]);
        }

        //გადახდა მოსწავლის შემდეგი გადახდის თარიღს ცვლის (D78)
        int[] scIds =
        [
            .. changed.Select(x => x.Order.StudentContractId).Union(obsolete.Select(x => x.StudentContractId))
        ];
        if (scIds.Length > 0)
        {
            foreach (StudentContract studentContract in await repository.GetStudentContractsForChange(scIds,
                         cancellationToken))
            {
                studentContract.DirtyNextPayDate = true;
            }
        }

        return null;
    }

    private static void WritePayment(ISalaryRepository repository, SalaryHeader header, TuitionDeduction deduction,
        Payment? payment)
    {
        if (payment is null)
        {
            payment = new Payment
            {
                StudentContractId = deduction.Order.StudentContractId,
                BankAccountId = TuitionFromSalary.SalaryBankAccountId,
                Document = $"ბრძანება № {deduction.Order.OrderNumber}"
            };
            repository.AddPayment(payment);
        }

        payment.PayDate = header.ShChargeDate.Date;
        payment.Amount = deduction.Amount;
        payment.SalaryHeaderId = header.ShId;
    }

    //კონტრაქტის გადახდა, რომელსაც გამოთვლა გადააწერს: ამ უწყისისა, მის გარეშე იმავე დღის ხელით შეყვანილი
    private static Payment? FindPayment(List<Payment> payments, int studentContractId)
    {
        return payments.Where(x => x.StudentContractId == studentContractId)
            .OrderByDescending(x => x.SalaryHeaderId is not null).ThenBy(x => x.Id).FirstOrDefault();
    }

    private static string StudentName(Payment payment)
    {
        return $"{payment.StudentContract.StudentHuman.LastName} {payment.StudentContract.StudentHuman.FirstName} / {payment.StudentContract.ContractNumber}";
    }
}
