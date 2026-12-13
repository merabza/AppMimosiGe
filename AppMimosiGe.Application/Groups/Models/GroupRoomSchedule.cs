using System;
using System.Collections.Generic;
using System.Linq;

namespace AppMimosiGe.Application.Groups.Models;

/// <summary>
///     ჯგუფი ოთახების დროების შესამოწმებლად (რეპორტი r06 "ოთახების გადაფარვა", D231): გაუქმების თარიღი, განრიგის
///     სტრიქონები ოთახებით და მასწავლებლებისა და მოსწავლეების სტრიქონების პერიოდები. ოთახი, როგორც r06-ში, მხოლოდ იმ
///     დღეებშია დაკავებული, როცა ჯგუფი მოქმედია: გაუქმებული არ არის და მასწავლებელიც ჰყავს და მოსწავლეც (D201).
///     შესანახ ახალ ჯგუფს GrpId 0 აქვს
/// </summary>
public sealed record GroupRoomSchedule(
    int GrpId,
    string GroupCode,
    DateTime? VoidDate,
    IReadOnlyList<GroupRoomDayTime> DayTimes,
    IReadOnlyList<GroupSchedulePeriod> TeacherPeriods,
    IReadOnlyList<GroupSchedulePeriod> StudentPeriods)
{
    /// <summary>
    ///     ოთახები GroupScheduleOverlapsRule-ისთვის, თითო ოთახზე ერთი GroupSchedule: წევრი ოთახია (ContractId = RoomId)
    ///     მასწავლებლების უწყვეტი პერიოდებით, განრიგი ამ ოთახის სტრიქონებია, მეორე მხარე კი მოსწავლეები. ასე ოთახის
    ///     გაკვეთილი მხოლოდ იმ დღეებს იკავებს, როცა ჯგუფს მასწავლებელიც ჰყავს და მოსწავლეც
    /// </summary>
    public IEnumerable<GroupSchedule> ToSchedules()
    {
        List<GroupSchedulePeriod> teacherPeriods = GroupScheduleOverlapsRule.Union(TeacherPeriods);
        return DayTimes.GroupBy(d => d.RoomId).OrderBy(room => room.Key).Select(room => new GroupSchedule(GrpId,
            GroupCode, VoidDate,
            [.. teacherPeriods.Select(p => new GroupScheduleMember(room.Key, p.StartDate, p.EndDate))],
            [.. room.Select(d => d.DayTime)], StudentPeriods));
    }
}

/// <summary>
///     ჯგუფის განრიგის სტრიქონი (GroupDayTimePlaces) და მისი ოთახი
/// </summary>
public sealed record GroupRoomDayTime(int RoomId, GroupScheduleDayTime DayTime);
