using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.SalaryDayOrders.Models;
using MimosiGeCore.Domain.Models;

namespace AppMimosiGe.Application.SalaryDayOrders;

/// <summary>
///     ხელფასის დარიცხვის რიცხვის ბრძანების შექმნისას, შეცვლისას ან წაშლისას იმ მოსწავლეების გადახდის რიცხვიც სწორდება,
///     რომელთა საფასურიც ხელფასიდან კავდება (AppMimosiGe#14). რიცხვი ბოლო ბრძანებისაა, თუნდაც ის მომავალში ამოქმედდეს:
///     კონტრაქტი მხოლოდ ერთ რიცხვს ინახავს
/// </summary>
public static class TuitionPayDaySync
{
    //savedOrders: ბაზაში შენახული ბრძანებები; changed: შექმნილი ან შეცვლილი ბრძანება, წაშლისას null; changedId: მისი
    //(ან წაშლილის) Id. ბრძანებების გარეშე კონტრაქტები არ იცვლება
    public static async Task Run(ISalaryDayOrdersRepository repository, IEnumerable<SalaryDayOrderData> savedOrders,
        int changedId, SalaryDayOrder? changed, DateTime today, CancellationToken cancellationToken)
    {
        IEnumerable<(DateTime OrderDate, int SalaryDay)> orders = savedOrders.Where(x => x.Id != changedId)
            .Select(x => (x.OrderDate, x.SalaryDay));
        if (changed is not null)
        {
            orders = orders.Append((changed.OrderDate, changed.SalaryDay));
        }

        List<(DateTime OrderDate, int SalaryDay)> all = [.. orders];
        if (all.Count == 0)
        {
            return;
        }

        int salaryDay = all.MaxBy(x => x.OrderDate).SalaryDay;
        foreach (StudentContract studentContract in await repository.GetTuitionStudentContractsForChange(today,
                     cancellationToken))
        {
            studentContract.DesiredMonthlyPaymentDay = salaryDay;
        }
    }
}
