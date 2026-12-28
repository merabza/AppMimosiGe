namespace AppMimosiGe.Application.Salary.Models;

/// <summary>
///     ხელფასიდან სწავლის საფასურის დაკავების ცნობარების Id-ები (AppMimosiGe#14): საფასური გამოქვითვად იწერება, ცენტრის
///     დაფინანსება დანამატად, მოსწავლის გადახდის წყარო კი „ხელფასიდან“-ია (BankAccounts)
/// </summary>
public static class TuitionFromSalary
{
    public const int BonusPartTypeId = 3;
    public const int DeductionPartTypeId = 4;
    public const int SalaryBankAccountId = 7;
}
