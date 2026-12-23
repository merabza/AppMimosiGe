using System;

namespace AppMimosiGe.Application.Holidays.Models;

/// <summary>
///     მართლმადიდებლური აღდგომა ახალი სტილით, https://www.orthodoxy.ge/calendar/agdgoma.htm-ის ალგორითმით. ძველ და ახალ
///     სტილს შორის 13 დღეა, ამიტომ შედეგი 1900–2099 წლებისთვისაა სწორი
/// </summary>
public static class OrthodoxEaster
{
    public static DateTime DateOf(int year)
    {
        int moon = (19 * (year % 19) + 16) % 30;
        int days = moon + (2 * (year % 4) + 4 * (year % 7) + 6 * moon) % 7;
        return new DateTime(year, 4, 3, 0, 0, 0, DateTimeKind.Unspecified).AddDays(days);
    }
}
