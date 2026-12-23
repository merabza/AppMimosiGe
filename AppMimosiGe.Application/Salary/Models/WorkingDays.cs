using System;
using System.Collections.Generic;
using System.Linq;

namespace AppMimosiGe.Application.Salary.Models;

/// <summary>
///     სამუშაო დღეები ხელფასის პროპორციისთვის (D224, AppMimosiGe#16): ყველა დღე ცენტრის დასვენების დღეების გარდა. კვირის
///     დასვენების დღეებს იმ დღეს მოქმედი კვირის დღეების ბრძანება ადგენს, პირველ ბრძანებამდე კი მხოლოდ კვირაა დასვენება.
///     ყოველწლიური 29 თებერვალი მხოლოდ ნაკიან წლებში ხვდება; კვირის დასვენების დღეს დამთხვეული დღესასწაული სამუშაო
///     დღეს არ აკლებს
/// </summary>
public static class WorkingDays
{
    public static bool IsHoliday(DateTime date, IReadOnlyCollection<HolidayData> holidays)
    {
        DateTime day = date.Date;
        return holidays.Any(holiday => OccursOn(holiday, day));
    }

    public static bool IsWorkingDay(DateTime date, IReadOnlyCollection<HolidayData> holidays,
        IReadOnlyCollection<WeekDaysOrderData> weekDaysOrders)
    {
        return !IsRestWeekDay(date.Date, weekDaysOrders) && !IsHoliday(date, holidays);
    }

    //[from, toInclusive]-ის სამუშაო დღეები; ცარიელ პერიოდში 0
    public static int Count(DateTime from, DateTime toInclusive, IReadOnlyCollection<HolidayData> holidays,
        IReadOnlyCollection<WeekDaysOrderData> weekDaysOrders)
    {
        int count = 0;
        for (DateTime day = from.Date; day <= toInclusive.Date; day = day.AddDays(1))
        {
            if (IsWorkingDay(day, holidays, weekDaysOrders))
            {
                count++;
            }
        }

        return count;
    }

    private static bool IsRestWeekDay(DateTime day, IReadOnlyCollection<WeekDaysOrderData> weekDaysOrders)
    {
        WeekDaysOrderData? order = weekDaysOrders.Where(x => x.EffectiveDate.Date <= day).MaxBy(x => x.EffectiveDate);
        return order is null ? day.DayOfWeek == DayOfWeek.Sunday : order.OwnRestWeekDayIds.Contains(WeekDayId(day));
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
