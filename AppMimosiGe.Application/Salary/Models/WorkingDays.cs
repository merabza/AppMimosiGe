using System;
using System.Collections.Generic;
using System.Linq;

namespace AppMimosiGe.Application.Salary.Models;

/// <summary>
///     სამუშაო დღეები ხელფასის პროპორციისთვის (D224): ყველა დღე კვირისა და არასამუშაო დღეების (Holidays) გარდა.
///     ყოველწლიური 29 თებერვალი მხოლოდ ნაკიან წლებში ხვდება; კვირას დამთხვეული დღესასწაული სამუშაო დღეს არ აკლებს
/// </summary>
public static class WorkingDays
{
    public static bool IsHoliday(DateTime date, IReadOnlyCollection<HolidayData> holidays)
    {
        DateTime day = date.Date;
        return holidays.Any(holiday => OccursOn(holiday, day));
    }

    public static bool IsWorkingDay(DateTime date, IReadOnlyCollection<HolidayData> holidays)
    {
        return date.DayOfWeek != DayOfWeek.Sunday && !IsHoliday(date, holidays);
    }

    //[from, toInclusive]-ის სამუშაო დღეები; ცარიელ პერიოდში 0
    public static int Count(DateTime from, DateTime toInclusive, IReadOnlyCollection<HolidayData> holidays)
    {
        int count = 0;
        for (DateTime day = from.Date; day <= toInclusive.Date; day = day.AddDays(1))
        {
            if (IsWorkingDay(day, holidays))
            {
                count++;
            }
        }

        return count;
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
