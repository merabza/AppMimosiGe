namespace AppMimosiGe.Application.BankTransactions.Models;

/// <summary>
///     მოსწავლეზე ხელით განაწილებული ჩარიცხვის გადამხდელი: ასეთი ჩარიცხვა მოსწავლისა და გადამხდელის ბმის საფუძველია
///     (StudentPayers, D169)
/// </summary>
public sealed record StudentReceiptPayer(
    int StudentHumanId,
    string? PartnerTaxCode,
    string? PartnerPersonalNumber,
    string? PartnerAccountIban);
