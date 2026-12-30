using System.Collections.Generic;
using System.Linq;
using MimosiGeCore.Domain.Models;

namespace AppMimosiGe.Application.BankTransactions.Models;

/// <summary>
///     გადამხდელის მიბმა მოსწავლეებზე ხელით განაწილებისას (D169): ჩარიცხვის გადამხდელი ებმება ყველა მოსწავლეს, ვისზეც
///     თანხა გაანაწილეს, თუ ჩარიცხვას პირადი ნომერი ან IBAN აქვს და მოსწავლეს ეს გადამხდელი უკვე არ ჰყავს (პირადი ნომრით,
///     მის გარეშე IBAN-ით). განაწილებიდან ამოღებულ მოსწავლეს გადამხდელი სცილდება, თუ ამ გადამხდელის სხვა ხელით
///     განაწილებული ჩარიცხვა არ აქვს (AppMimosiGe#25)
/// </summary>
public static class StudentPayerLearning
{
    //მხოლოდ ახალი მიბმები
    public static List<StudentPayer> NewLinks(BankTransaction bankTransaction, IEnumerable<int> studentHumanIds,
        IReadOnlyCollection<StudentPayer> existing)
    {
        string? personalNumber =
            PayerIdentity.PersonalNumber(bankTransaction.PartnerTaxCode, bankTransaction.PartnerPersonalNumber);
        string? iban = PayerIdentity.Iban(bankTransaction.PartnerAccountIban);
        if (personalNumber is null && iban is null)
        {
            return [];
        }

        return
        [
            .. studentHumanIds.Distinct().Order()
                .Where(student =>
                    !existing.Any(p => p.StudentHumanId == student && IsSamePayer(p, personalNumber, iban))).Select(
                    student => new StudentPayer
                    {
                        StudentHumanId = student,
                        PersonalNumber = personalNumber,
                        AccountIban = iban,
                        PayerName = bankTransaction.PartnerName
                    })
        ];
    }

    //ამოღებული მოსწავლეების მიბმები ჩარიცხვის გადამხდელთან, რომლებსაც otherReceipts (ამ მოსწავლეების სხვა, ხელით
    //განაწილებული ჩარიცხვები) აღარ ამყარებს
    public static List<StudentPayer> StaleLinks(BankTransaction bankTransaction,
        IReadOnlyCollection<int> removedStudentHumanIds, IReadOnlyCollection<StudentPayer> existing,
        IReadOnlyCollection<StudentReceiptPayer> otherReceipts)
    {
        return
        [
            .. existing.Where(link => removedStudentHumanIds.Contains(link.StudentHumanId) &&
                                      IsPayerOf(link, bankTransaction.PartnerTaxCode,
                                          bankTransaction.PartnerPersonalNumber, bankTransaction.PartnerAccountIban) &&
                                      !otherReceipts.Any(r => r.StudentHumanId == link.StudentHumanId &&
                                                              IsPayerOf(link, r.PartnerTaxCode, r.PartnerPersonalNumber,
                                                                  r.PartnerAccountIban)))
        ];
    }

    private static bool IsPayerOf(StudentPayer link, string? taxCode, string? personalNumber, string? iban)
    {
        return IsSamePayer(link, PayerIdentity.PersonalNumber(taxCode, personalNumber), PayerIdentity.Iban(iban));
    }

    //პირადი ნომრით, მის გარეშე IBAN-ით; უცნობი გადამხდელი არავის ემთხვევა
    private static bool IsSamePayer(StudentPayer link, string? personalNumber, string? iban)
    {
        return personalNumber is not null
            ? link.PersonalNumber == personalNumber
            : iban is not null && PayerIdentity.Iban(link.AccountIban) == iban;
    }
}
