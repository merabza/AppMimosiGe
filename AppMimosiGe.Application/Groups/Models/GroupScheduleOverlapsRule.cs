using System;
using System.Collections.Generic;
using System.Linq;

namespace AppMimosiGe.Application.Groups.Models;

/// <summary>
///     ჯგუფების განრიგის დროების გადაფარვის წესი: მასწავლებლებისა (რეპორტი r18 "მასწავლებლების დროების გადაფარვა",
///     D178) და მოსწავლეების (რეპორტი r19 "მოსწავლეების დროების გადაფარვა", D179). მასწავლებელს ან მოსწავლეს ორ ჯგუფში
///     კვირის ერთსა და იმავე დღეს დროით გადამფარავი გაკვეთილი [დაწყება, დაწყება + საათები) აქვს იმ დღეებში, როცა ორივე
///     ჯგუფში მოქმედებს მისი სტრიქონიც და ამ კვირის დღის განრიგის სტრიქონიც, ორივე ჯგუფი კი მოქმედია (D201, როგორც
///     r18-სა და r19-ში): გაუქმებული არ არის და მეორე მხარე ჰყავს, ანუ მასწავლებლის შემოწმებისას ერთი მოსწავლე მაინც,
///     მოსწავლისას მასწავლებელი. უმოქმედო ჯგუფი არავის დროს არ იკავებს. ჯგუფის რედაქტორი არ ინახავს ჯგუფს, რომლის
///     მასწავლებელსაც ან მოსწავლესაც სხვა ჯგუფთან გადაფარვა აქვს დღეს ან მომავალში, მათ შორის უკვე არსებულიც. დღემდე
///     დასრულებული გადაფარვა შენახვას არ აბრკოლებს (D203: დროებით, ბრძანებებზე გადასვლისას გამკაცრდება). გადაფარვა
///     მხოლოდ მაშინ ითვლება, თუ მის დღეებში მისი კვირის დღე ერთხელ მაინც ხვდება, ანუ გაკვეთილები რეალურად ემთხვევა
///     (D232): კვირის შუაში დაწყებული ან დასრულებული სტრიქონების საერთო რამდენიმე დღე შეიძლება ამ დღეს არ შეიცავდეს.
///     ერთი ჯგუფის შიგნით გადაფარვას ვალიდატორი არ უშვებს (D55)
/// </summary>
public static class GroupScheduleOverlapsRule
{
    /// <summary>
    ///     schedule-ის (შენახვის შემდგომი მდგომარეობით) გადაფარვები სხვა ჯგუფებთან, რომელთა დღეებში today-დან ან მის
    ///     შემდეგ მათი კვირის დღე ერთხელ მაინც ხვდება (D203, D232); ასეთი გადაფარვა თავისი ყველა დღით ბრუნდება. იმავე
    ///     GrpId-ის ჯგუფი არ ედრება.
    ///     რიგი: პირველი დღე, სხვა ჯგუფის კოდი, კვირის დღე, სხვა ჯგუფის დრო, კონტრაქტი (ერთ ჯგუფში ერთ დღეს ორი
    ///     მასწავლებელი ვალიდატორით ვერ იქნება, მოსწავლე კი ბევრია)
    /// </summary>
    public static IReadOnlyList<GroupScheduleOverlap> Find(GroupSchedule schedule,
        IEnumerable<GroupSchedule> otherSchedules, DateTime today)
    {
        return Find([schedule], otherSchedules, today);
    }

    /// <summary>
    ///     იგივე ერთი ჯგუფის რამდენიმე schedule-ისთვის, ერთი რიგით: ოთახების შემოწმებისას ჯგუფის თითო ოთახს თავისი
    ///     GroupSchedule აქვს (GroupRoomSchedule.ToSchedules, D231)
    /// </summary>
    public static IReadOnlyList<GroupScheduleOverlap> Find(IEnumerable<GroupSchedule> schedules,
        IEnumerable<GroupSchedule> otherSchedules, DateTime today)
    {
        List<GroupSchedule> others = [.. otherSchedules];
        return
        [
            .. schedules.SelectMany(schedule => Overlaps(schedule, others)).Where(o => HasLessonFrom(o, today))
                .OrderBy(o => o.FromDate).ThenBy(o => o.OtherGroupCode, StringComparer.Ordinal)
                .ThenBy(o => o.WeekDayId).ThenBy(o => o.OtherStartTime).ThenBy(o => o.ContractId)
        ];
    }

    //schedule-ის ყველა გადაფარვა სხვა ჯგუფებთან, დღეების შეუმოწმებლად
    private static List<GroupScheduleOverlap> Overlaps(GroupSchedule schedule, List<GroupSchedule> others)
    {
        List<Occupancy> own = [.. Occupancies(schedule)];
        List<GroupScheduleOverlap> overlaps = [];
        foreach (GroupSchedule other in others.Where(g => g.GrpId != schedule.GrpId))
        {
            foreach (Occupancy theirs in Occupancies(other))
            {
                overlaps.AddRange(own.Where(mine => Overlap(mine, theirs)).Select(mine =>
                {
                    (DateTime fromDate, DateTime? toDate) = CommonDays(mine, theirs);
                    return new GroupScheduleOverlap(mine.ContractId, other.GrpId, other.GroupCode,
                        theirs.DayTime.WeekDayId, theirs.DayTime.StartTime, theirs.DayTime.EndTime, fromDate, toDate);
                }));
            }
        }

        return overlaps;
    }

    //გადაფარვის დღეებიდან [FromDate, ToDate) ერთი მაინც today-ა ან მის შემდეგაა (D203) და მისი კვირის დღეა, ანუ ამ
    //დღეს ორივე გაკვეთილია (D232)
    private static bool HasLessonFrom(GroupScheduleOverlap overlap, DateTime today)
    {
        DateTime[] fromDates = [overlap.FromDate, today];
        return GroupPeriods.ContainsWeekDay(fromDates.Max(), overlap.ToDate, overlap.WeekDayId);
    }

    //წევრის (მასწავლებლის ან მოსწავლის) სტრიქონი × განრიგის სტრიქონი × მეორე მხარის უწყვეტი პერიოდი (D201). მეორე
    //მხარის წყვეტა წევრის გაკვეთილს, და მასთან გადაფარვასაც, ორ მონაკვეთად ყოფს. საერთო დღის არმქონე ერთობლიობა
    //გადაფარვას არ იძლევა: მისი გადაფარვის დღეები ცარიელია და მათში კვირის დღე არ ხვდება (D232)
    private static IEnumerable<Occupancy> Occupancies(GroupSchedule schedule)
    {
        List<GroupSchedulePeriod> otherSide = Union(schedule.OtherSidePeriods);
        return schedule.Members.SelectMany(member => schedule.DayTimes.SelectMany(dayTime =>
            otherSide.Select(period => CreateOccupancy(member, dayTime, period, schedule.VoidDate))));
    }

    //დღეები [StartDate, EndDate), როცა წევრის და განრიგის სტრიქონი ორივე მოქმედებს, ჯგუფს მეორე მხარე ჰყავს და
    //გაუქმებული არ არის. EndDate null დაუსრულებელს ნიშნავს: nullable-ის Min null-ებს არ ითვლის
    private static Occupancy CreateOccupancy(GroupScheduleMember member, GroupScheduleDayTime dayTime,
        GroupSchedulePeriod otherSide, DateTime? voidDate)
    {
        DateTime[] starts = [member.StartDate, dayTime.StartDate, otherSide.StartDate];
        DateTime?[] ends = [member.EndDate, dayTime.EndDate, otherSide.EndDate, voidDate];
        return new Occupancy(member.ContractId, dayTime, starts.Max(), ends.Min());
    }

    //მეორე მხარის სტრიქონების დღეები უწყვეტ პერიოდებად: გადამფარავი და ერთმანეთის მომდევნო სტრიქონები ერთდება, რომ
    //ერთმანეთის შემცვლელმა მოსწავლეებმა ან მასწავლებლებმა გადაფარვა არ დაყონ (ოთახებისთვის მასწავლებლებიც, D231)
    internal static List<GroupSchedulePeriod> Union(IEnumerable<GroupSchedulePeriod> periods)
    {
        List<GroupSchedulePeriod> union = [];
        foreach (GroupSchedulePeriod period in periods.OrderBy(p => p.StartDate))
        {
            GroupSchedulePeriod? last = union.LastOrDefault();
            if (last is not null && (last.EndDate is null || period.StartDate <= last.EndDate))
            {
                union[^1] = last with { EndDate = LaterEnd(last.EndDate, period.EndDate) };
            }
            else
            {
                union.Add(period);
            }
        }

        return union;
    }

    //null დაუსრულებელს ნიშნავს
    private static DateTime? LaterEnd(DateTime? end1, DateTime? end2)
    {
        if (end1 is null || end2 is null)
        {
            return null;
        }

        DateTime[] ends = [end1.Value, end2.Value];
        return ends.Max();
    }

    //დღეები, როცა ორივე გაკვეთილი განრიგშია: გვიანი დაწყებიდან ადრეულ დასრულებამდე
    private static (DateTime FromDate, DateTime? ToDate) CommonDays(Occupancy mine, Occupancy theirs)
    {
        DateTime[] starts = [mine.StartDate, theirs.StartDate];
        DateTime?[] ends = [mine.EndDate, theirs.EndDate];
        return (starts.Max(), ends.Min());
    }

    private static bool Overlap(Occupancy mine, Occupancy theirs)
    {
        return mine.ContractId == theirs.ContractId && mine.DayTime.WeekDayId == theirs.DayTime.WeekDayId &&
               mine.DayTime.Start < theirs.DayTime.End && theirs.DayTime.Start < mine.DayTime.End &&
               GroupPeriods.Overlap(mine.StartDate, mine.EndDate, theirs.StartDate, theirs.EndDate);
    }

    //წევრის გაკვეთილი განრიგში: კვირის დღე და დრო, დღეები [StartDate, EndDate)
    private sealed record Occupancy(
        int ContractId,
        GroupScheduleDayTime DayTime,
        DateTime StartDate,
        DateTime? EndDate);
}
