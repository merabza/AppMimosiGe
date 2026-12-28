using System;
using System.Collections.Generic;

namespace AppMimosiGe.Application.Salary.Models;

/// <summary>
///     გამოთვლის საწყისი მონაცემები. SalaryMonth ხელფასის თვის პირველი რიცხვია (AppMimosiGe#15); LessonRows ამ და შემდეგი
///     თვის გაკვეთილები; OperationMonths სამუშაო თვეების პირველი რიცხვები; HourRates სქემის საათობრივი ხელფასი ხელზე; PartTypeCountPlaces ტიპის
///     გამოთვლის ადგილი; ManualParts უწყისის ტიპი 1-ის გარდა ყველა მდგენელი: ხელით შეტანილი და ბრძანებით დანიშნული
///     ხელფასი (D227); TaxFreeRemaining დაუბეგრავი მინიმუმის ნაშთი ადამიანის ID-ით (AppMimosiGe#17)
/// </summary>
public sealed record SalaryCalculationInput(
    DateTime SalaryMonth,
    IReadOnlyList<SalaryContractData> Contracts,
    IReadOnlyList<SalaryLessonStudentRow> LessonRows,
    IReadOnlySet<DateTime> OperationMonths,
    IReadOnlyDictionary<int, decimal> HourRates,
    IReadOnlyDictionary<int, int?> PartTypeCountPlaces,
    IReadOnlyList<SalaryPartData> ManualParts,
    IReadOnlyDictionary<int, decimal> TaxFreeRemaining);
