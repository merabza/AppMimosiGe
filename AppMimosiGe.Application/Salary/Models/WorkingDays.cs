using System;
using System.Collections.Generic;
using System.Linq;

namespace AppMimosiGe.Application.Salary.Models;

/// <summary>
///     სამუშაო დღეები ხელფასის პროპორციისთვის (D224, AppMimosiGe#16): თანამშრომლის დანიშვნის ბრძანებაში
///     მონიშნული კვირის დღეები ცენტრის უქმე დღეების გარდა. ცენტრი ყოველდღე მუშაობს, ამიტომ საერთო დასვენების კვირის
///     დღე არ არსებობს. ყოველწლიური 29 თებერვალი მხოლოდ ნაკიან წლებში ხვდება; არასამუშაო კვირის დღეს დამთხვეული
///     დღესასწაული სამუშაო დღეს არ აკლებს
/// </summary>
public static class WorkingDays
{
    //ორშაბათი–პარასკევი: დღეების შემოღებამდე გამოცემულ დანიშვნებს დღეები არ აქვს და ამ გრაფიკით ითვლება
    public static readonly IReadOnlyCollection<int> DefaultWeekDayIds = [1, 2, 3, 4, 5];

    public static bool IsHoliday(DateTime date, IReadOnlyCollection<HolidayData> holidays)
    {
        DateTime day = date.Date;
        return holidays.Any(holiday => OccursOn(holiday, day));
    }

    public static bool IsWorkingDay(DateTime date, IReadOnlyCollection<HolidayData> holidays,
        IReadOnlyCollection<int> workingWeekDayIds)
    {
        return workingWeekDayIds.Contains(WeekDayId(date)) && !IsHoliday(date, holidays);
    }

    //[from, toInclusive]-ის სამუშაო დღეები; ცარიელ პერიოდში 0
    public static int Count(DateTime from, DateTime toInclusive, IReadOnlyCollection<HolidayData> holidays,
        IReadOnlyCollection<int> workingWeekDayIds)
    {
        int count = 0;
        for (DateTime day = from.Date; day <= toInclusive.Date; day = day.AddDays(1))
        {
            if (IsWorkingDay(day, holidays, workingWeekDayIds))
            {
                count++;
            }
        }

        return count;
    }

    //WeekDays-ის Id: 1 = ორშაბათი … 7 = კვირა
    private static int WeekDayId(DateTime day)
    {
        return day.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)day.DayOfWeek;
    }

    private static bool OccursOn(HolidayData holiday, DateTime day)
    {
        DateTime holidayDate = holiday.HolidayDate.Date;
        if (!holiday.IsYearly)
        {
            return day == holidayDate;
        }

        bool inValidity = day >= holidayDate && (holiday.ValidTo is null || day <= holiday.ValidTo.Value.Date);
        return inValidity && day.Month == holidayDate.Month && day.Day == holidayDate.Day;
    }
}
