using System;
using System.Collections.Generic;
using System.Linq;
using AppMimosiGe.Application.Groups.Models;
using Xunit;

namespace AppMimosiGe.Application.Tests.Groups;

public sealed class GroupRoomScheduleTests
{
    private static readonly GroupSchedulePeriod[] Students = [new(Day(9, 5), null)];

    private static DateTime Day(int month, int day) => new(2026, month, day, 0, 0, 0, DateTimeKind.Unspecified);

    private static GroupScheduleDayTime DayTime(int weekDayId, int hour) =>
        new(weekDayId, new TimeOnly(hour, 0), 1.5f, Day(9, 1), null);

    //D231: rooms 5 (Monday, Thursday) and 3 (Tuesday); the teacher replaced on 01.10 and the one back on 15.11
    private static GroupRoomSchedule Group() =>
        new(42, "1001", Day(12, 20),
            [new GroupRoomDayTime(5, DayTime(1, 15)), new GroupRoomDayTime(3, DayTime(2, 16)),
                new GroupRoomDayTime(5, DayTime(4, 17))],
            [
                new GroupSchedulePeriod(Day(9, 1), Day(10, 1)), new GroupSchedulePeriod(Day(10, 1), Day(11, 1)),
                new GroupSchedulePeriod(Day(11, 15), null)
            ], Students);

    //D231: one schedule for each room, by room id, with that room's rows in their order
    [Fact]
    public void ToSchedules_OneScheduleForEachRoomByRoomId()
    {
        List<GroupSchedule> schedules = [.. Group().ToSchedules()];

        Assert.Equal(2, schedules.Count);
        Assert.Equal([DayTime(2, 16)], schedules[0].DayTimes);
        Assert.Equal([DayTime(1, 15), DayTime(4, 17)], schedules[1].DayTimes);
        Assert.All(schedules, s => Assert.Equal((42, "1001", (DateTime?)Day(12, 20)), (s.GrpId, s.GroupCode, s.VoidDate)));
    }

    //D231: the room is the member while the group has a teacher: replacing the teacher does not split the period,
    //the gap from 01.11 to 15.11 does
    [Fact]
    public void ToSchedules_RoomIsTheMemberForTheTeachersMergedPeriods()
    {
        List<GroupSchedule> schedules = [.. Group().ToSchedules()];

        Assert.Equal(
            [new GroupScheduleMember(3, Day(9, 1), Day(11, 1)), new GroupScheduleMember(3, Day(11, 15), null)],
            schedules[0].Members);
        Assert.Equal(
            [new GroupScheduleMember(5, Day(9, 1), Day(11, 1)), new GroupScheduleMember(5, Day(11, 15), null)],
            schedules[1].Members);
    }

    //D231, D201: the students are the other side, so a room is taken only when the group has both
    [Fact]
    public void ToSchedules_StudentsAreTheOtherSide()
    {
        Assert.All(Group().ToSchedules(), s => Assert.Equal(Students, s.OtherSidePeriods));
    }

    [Fact]
    public void ToSchedules_GroupWithoutSchedule_HasNone()
    {
        Assert.Empty((Group() with { DayTimes = [] }).ToSchedules());
    }

    //a group without a teacher takes no room's time
    [Fact]
    public void ToSchedules_GroupWithoutTeachers_HasNoMembers()
    {
        Assert.All((Group() with { TeacherPeriods = [] }).ToSchedules(), s => Assert.Empty(s.Members));
    }
}
