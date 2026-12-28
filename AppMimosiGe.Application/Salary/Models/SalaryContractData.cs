namespace AppMimosiGe.Application.Salary.Models;

/// <summary>
///     თანამშრომლის კონტრაქტის ხელფასის პარამეტრები. TeacherHumanId ადამიანია: დაუბეგრავი მინიმუმი მის ყველა კონტრაქტზე
///     საერთოა (AppMimosiGe#17)
/// </summary>
public sealed record SalaryContractData(
    int Id,
    bool PensionScheme,
    bool IndEnt,
    bool NextMonth,
    int TeacherHumanId);
