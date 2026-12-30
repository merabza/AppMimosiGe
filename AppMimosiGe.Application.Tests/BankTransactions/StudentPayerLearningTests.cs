using System.Collections.Generic;
using System.Linq;
using AppMimosiGe.Application.BankTransactions.Models;
using MimosiGeCore.Domain.Models;
using Xunit;

namespace AppMimosiGe.Application.Tests.BankTransactions;

public sealed class StudentPayerLearningTests
{
    private static BankTransaction Transaction(string? taxCode = "01001000100", string? personalNumber = null,
        string? iban = "ge00 tb00 0000 0000 0001 00")
    {
        return new BankTransaction
        {
            MovementId = "1",
            Currency = "GEL",
            PartnerName = "თამარ ბერიძე",
            PartnerTaxCode = taxCode,
            PartnerPersonalNumber = personalNumber,
            PartnerAccountIban = iban
        };
    }

    private static (int, string?, string?, string?)[] Links(IEnumerable<StudentPayer> links)
    {
        return [.. links.Select(l => (l.StudentHumanId, l.PersonalNumber, l.AccountIban, l.PayerName))];
    }

    [Fact]
    public void NewLinks_ThePayerGoesToEveryStudentOnce()
    {
        Assert.Equal([
            (1, "01001000100", "GE00TB0000000000000100", "თამარ ბერიძე"),
            (2, "01001000100", "GE00TB0000000000000100", "თამარ ბერიძე")
        ], Links(StudentPayerLearning.NewLinks(Transaction(), [2, 1, 2], [])));
    }

    [Fact]
    public void NewLinks_KnownPayerOfAStudent_IsSkippedByPersonalNumber()
    {
        StudentPayer known = new() { StudentHumanId = 1, PersonalNumber = "01001000100", AccountIban = "OTHER" };
        StudentPayer otherStudent = new() { StudentHumanId = 3, PersonalNumber = "01001000100" };

        Assert.Equal([2],
            StudentPayerLearning.NewLinks(Transaction(), [1, 2], [known, otherStudent]).Select(l => l.StudentHumanId));
    }

    [Fact]
    public void NewLinks_WithoutAPersonalNumber_TheIbanIdentifies()
    {
        StudentPayer known = new() { StudentHumanId = 1, AccountIban = "GE00TB0000000000000100" };

        List<StudentPayer> links = StudentPayerLearning.NewLinks(Transaction("204567891"), [1, 2], [known]);

        Assert.Equal([(2, null, "GE00TB0000000000000100", "თამარ ბერიძე")], Links(links));
    }

    [Fact]
    public void NewLinks_PersonalNumberOfACashOperation_Counts()
    {
        Assert.Equal("01001000200",
            Assert.Single(StudentPayerLearning.NewLinks(Transaction(null, "01001000200", null), [1], []))
                .PersonalNumber);
    }

    [Fact]
    public void NewLinks_NoIdentifier_LinksNothing()
    {
        Assert.Empty(StudentPayerLearning.NewLinks(Transaction("204567891", null, " "), [1], []));
    }

    private static StudentPayer Link(int id, int student, string? personalNumber, string? iban = null)
    {
        return new StudentPayer
        {
            Id = id, StudentHumanId = student, PersonalNumber = personalNumber, AccountIban = iban
        };
    }

    private static int[] Stale(BankTransaction transaction, StudentPayer[] existing,
        params StudentReceiptPayer[] otherReceipts)
    {
        return [.. StudentPayerLearning.StaleLinks(transaction, [1], existing, otherReceipts).Select(l => l.Id)];
    }

    [Fact]
    public void StaleLinks_OnlyThisPayerOfTheRemovedStudent()
    {
        Assert.Equal([5],
            Stale(Transaction(),
            [
                Link(5, 1, "01001000100"), Link(6, 2, "01001000100"), Link(7, 1, "01001000999")
            ]));
    }

    // another person who pays from the same account keeps his link
    [Fact]
    public void StaleLinks_APersonalNumberIsNotComparedByIban()
    {
        Assert.Empty(Stale(Transaction(), [Link(5, 1, "01001000999", "GE00TB0000000000000100")]));
    }

    [Fact]
    public void StaleLinks_WithoutAPersonalNumber_TheIbanIdentifies()
    {
        Assert.Equal([5],
            Stale(Transaction("204567891"),
                [Link(5, 1, null, "ge00 tb0000000000000100"), Link(6, 1, null, "GE00TB0000000000000999")]));
    }

    [Fact]
    public void StaleLinks_NoIdentifier_RemovesNothing()
    {
        Assert.Empty(Stale(Transaction("204567891", null, " "), [Link(5, 1, null), Link(6, 1, "01001000100")]));
    }

    // a parent of two pays now for one, now for the other
    [Fact]
    public void StaleLinks_AnotherReceiptOfThePayerForTheStudent_KeepsTheLink()
    {
        Assert.Empty(Stale(Transaction(), [Link(5, 1, "01001000100")],
            new StudentReceiptPayer(1, null, "01001000100", null)));
        Assert.Empty(Stale(Transaction(), [Link(5, 1, "01001000100", "GE00TB0000000000000100")],
            new StudentReceiptPayer(1, null, null, "GE00 TB00 0000 0000 0001 00")));
    }

    [Fact]
    public void StaleLinks_AnotherPayersOrStudentsReceipt_KeepsNothing()
    {
        Assert.Equal([5],
            Stale(Transaction(), [Link(5, 1, "01001000100")], new StudentReceiptPayer(1, "01001000999", null, null),
                new StudentReceiptPayer(2, "01001000100", null, null), new StudentReceiptPayer(1, null, null, null)));
    }
}
