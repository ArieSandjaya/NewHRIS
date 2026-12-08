using Ohrm.Core.Leave;
using Xunit;

namespace Ohrm.Core.Tests;

// Generated from orangehrmLeavePlugin/test/Dao/LeaveRequestDaoTest.php and fixtures/LeaveRequestDao.yml (getOverlappingLeave cases that assert a count).
public class UpstreamOverlapTests
{
    private static readonly (int Id, int Emp, string Date, int Status, string? Start, string? End)[] Rows =
    {
        (1, 1, "2010-09-01", 1, null, null),
        (2, 1, "2010-09-02", 1, null, null),
        (3, 1, "2010-09-06", -1, null, null),
        (4, 1, "2010-09-07", -1, null, null),
        (5, 1, "2010-09-09", -1, null, null),
        (6, 1, "2010-09-13", 0, null, null),
        (7, 1, "2010-09-16", 0, null, null),
        (8, 1, "2010-09-15", 0, null, null),
        (9, 1, "2010-09-17", 0, null, null),
        (10, 1, "2010-09-21", 2, null, null),
        (11, 1, "2010-09-23", 2, null, null),
        (12, 1, "2010-09-28", 2, null, null),
        (13, 1, "2010-09-29", 2, null, null),
        (14, 1, "2010-08-09", 3, null, null),
        (15, 1, "2010-08-11", 3, null, null),
        (16, 1, "2010-08-18", 3, null, null),
        (17, 1, "2010-08-19", 3, null, null),
        (18, 1, "2010-08-20", 3, null, null),
        (19, 2, "2010-10-04", 2, null, null),
        (20, 2, "2010-10-06", 2, null, null),
        (21, 2, "2010-10-07", 2, null, null),
        (22, 2, "2010-10-11", 1, null, null),
        (23, 2, "2010-10-12", 1, null, null),
        (24, 3, "2010-09-06", 1, null, null),
        (25, 3, "2010-09-07", 1, null, null),
        (26, 5, "2010-10-04", 1, null, null),
        (27, 5, "2010-10-14", 1, null, null),
        (28, 5, "2010-10-15", 1, null, null),
        (29, 5, "2010-05-12", 3, null, null),
        (30, 5, "2010-05-13", 3, null, null),
        (31, 5, "2011-02-07", 1, null, null),
        (32, 5, "2011-02-08", 1, null, null),
        (33, 6, "2011-01-01", 1, "10:00", "11:00"),
        (34, 6, "2011-01-01", 1, "11:00", "12:00"),
        (35, 6, "2011-01-01", 1, "13:00", "14:00"),
        (36, 6, "2011-04-02", 1, "13:00", "14:00"),
    };

    private static DateTime D(string s) => DateTime.ParseExact(s, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
    private static TimeSpan? T(string? s) => s == null ? null : TimeSpan.Parse(s);

    private static int Count(string from, string to, int emp, string? sStart = null, string? sEnd = null, bool allPartial = false, string? eStart = null, string? eEnd = null)
    {
        var f = D(from); var t = D(to);
        return Rows.Where(r => r.Emp == emp && r.Status != 0 && r.Status != -1 && r.Status != 4 && r.Status != 5 && D(r.Date) >= f && D(r.Date) <= t)
            .Count(r => LeaveOverlapRules.Overlaps(D(r.Date), T(r.Start), T(r.End), f, t, T(sStart), T(sEnd), allPartial, T(eStart), T(eEnd)));
    }

    [Fact] public void testGetOverlappingLeaveMultipleFullDayLeave() => Assert.Equal(11, Count("2010-01-01", "2010-12-31", 1, null, null, false, null, null));
    [Fact] public void testGetOverlappingLeaveInSameDay1() => Assert.Equal(1, Count("2011-01-01", "2011-01-01", 6, "11:00:00", "12:00:00", false, null, null));
    [Fact] public void testGetOverlappingLeaveInSameDay2() => Assert.Equal(1, Count("2011-01-01", "2011-01-01", 6, "10:00:00", "11:00:00", false, null, null));
    [Fact] public void testGetOverlappingLeaveInSameDay3() => Assert.Equal(2, Count("2011-01-01", "2011-01-01", 6, "10:00:00", "12:00:00", false, null, null));
    [Fact] public void testGetOverlappingLeaveInSameDay4() => Assert.Equal(1, Count("2011-01-01", "2011-01-01", 6, "09:15:00", "10:10:00", false, null, null));
    [Fact] public void testGetOverlappingLeaveInSameDay8() => Assert.Equal(3, Count("2011-01-01", "2011-01-01", 6, null, null, false, null, null));
    [Fact] public void testGetOverlappingLeaveInSameDay9() => Assert.Equal(1, Count("2011-01-01", "2011-01-01", 6, "10:30:00", "10:45:00", false, null, null));
    [Fact] public void testGetOverlappingLeaveInSameDay10() => Assert.Equal(1, Count("2011-01-01", "2011-01-01", 6, "13:30:00", "15:00:00", false, null, null));
    [Fact] public void testGetOverlappingLeaveInSameDay12() => Assert.Equal(1, Count("2011-01-01", "2011-01-01", 6, "09:00:00", "10:30:00", false, null, null));
    [Fact] public void testGetOverlappingLeaveMultiDayFullOverlapWithFullDay() => Assert.Equal(1, Count("2010-08-01", "2010-08-10", 1, null, null, false, null, null));
    [Fact] public void testGetOverlappingLeaveMultiDayFullOverlapWithPartialDay() => Assert.Equal(3, Count("2010-12-30", "2011-01-01", 6, null, null, false, null, null));
    [Fact] public void testGetOverlappingLeaveMultiDayPartialStartDayFullDayNonStart() => Assert.Equal(1, Count("2010-08-01", "2010-08-10", 1, "10:00:00", "13:00:00", false, null, null));
    [Fact] public void testGetOverlappingLeaveMultiDayPartialStartDayFullDayEnd() => Assert.Equal(1, Count("2010-08-01", "2010-08-09", 1, "10:00:00", "13:00:00", false, null, null));
    [Fact] public void testGetOverlappingLeaveMultiDayPartialStartDayPartialDayEnd() => Assert.Equal(1, Count("2011-03-30", "2011-04-02", 6, "10:00:00", "13:20:00", false, null, null));
    [Fact] public void testGetOverlappingLeaveMultiDayPartialStartDayPartialDayStart() => Assert.Equal(1, Count("2011-04-02", "2011-04-06", 6, "10:00:00", "13:20:00", false, null, null));
    [Fact] public void testGetOverlappingLeaveMultiDayPartialStartDayFullDayStart() => Assert.Equal(1, Count("2010-08-20", "2010-08-25", 1, "10:00:00", "13:20:00", false, null, null));
    [Fact] public void testGetOverlappingLeaveMultiDayPartialStartDayEndDayStartMatch() => Assert.Equal(1, Count("2011-01-01", "2011-04-02", 6, "13:50:00", "15:20:00", false, "12:00:00", "13:00:00"));
    [Fact] public void testGetOverlappingLeaveMultiDayPartialStartDayEndDayEndMatch() => Assert.Equal(1, Count("2011-01-01", "2011-04-02", 6, "14:00:00", "15:20:00", false, "12:10:00", "13:10:00"));
    [Fact] public void testGetOverlappingLeaveMultiDayPartialStartDayEndDayBothMatch() => Assert.Equal(2, Count("2011-01-01", "2011-04-02", 6, "13:50:00", "15:20:00", false, "12:10:00", "13:10:00"));
    [Fact] public void testGetOverlappingLeaveMultiDayPartialAllDaysMatchPartialDayMiddle() => Assert.Equal(1, Count("2011-03-30", "2011-04-05", 6, "13:50:00", "15:20:00", true, null, null));
    [Fact] public void testGetOverlappingLeaveMultiDayPartialAllDaysMatchPartialDayStart() => Assert.Equal(1, Count("2011-04-02", "2011-04-05", 6, "13:50:00", "15:20:00", true, null, null));
    [Fact] public void testGetOverlappingLeaveMultiDayPartialAllDaysMatchPartialDayEnd() => Assert.Equal(1, Count("2011-03-25", "2011-04-02", 6, "13:50:00", "15:20:00", true, null, null));
    [Fact] public void testGetOverlappingLeaveMultiDayPartialAllDaysMatchFullDayMiddle() => Assert.Equal(1, Count("2010-08-10", "2010-08-13", 1, "13:50:00", "15:20:00", true, null, null));
    [Fact] public void testGetOverlappingLeaveMultiDayPartialAllDaysMatchFullDayStart() => Assert.Equal(1, Count("2010-08-20", "2010-08-23", 1, "13:50:00", "15:20:00", true, null, null));
    [Fact] public void testGetOverlappingLeaveMultiDayPartialAllDaysMatchFullDayEnd() => Assert.Equal(1, Count("2010-08-01", "2010-08-09", 1, "13:50:00", "15:20:00", true, null, null));
    [Fact] public void testGetOverlappingLeaveMultiDayPartialEndDayMatchPartialDayEnd() => Assert.Equal(1, Count("2011-03-25", "2011-04-02", 6, null, null, false, "13:50:00", "15:20:00"));
    [Fact] public void testGetOverlappingLeaveMultiDayPartialEndDayMatchFullDayEnd() => Assert.Equal(1, Count("2010-08-01", "2010-08-09", 1, null, null, false, "13:50:00", "15:20:00"));
    [Fact] public void testGetOverlappingLeaveMultiDayPartialEndDayMatchFullDayStart() => Assert.Equal(1, Count("2010-08-20", "2010-08-25", 1, null, null, false, "13:50:00", "15:20:00"));
    [Fact] public void testGetOverlappingLeaveMultiDayPartialEndDayMatchFullDayMiddle() => Assert.Equal(1, Count("2010-08-03", "2010-08-10", 1, null, null, false, "13:50:00", "15:20:00"));
    [Fact] public void testGetOverlappingLeaveInSameDay5_empty() => Assert.Equal(0, Count("2011-01-01", "2011-01-01", 6, "12:00:00", "13:00:00", false, null, null));
    [Fact] public void testGetOverlappingLeaveInSameDay6_empty() => Assert.Equal(0, Count("2011-01-01", "2011-01-01", 6, "09:00:00", "10:00:00", false, null, null));
    [Fact] public void testGetOverlappingLeaveInSameDay7_empty() => Assert.Equal(0, Count("2011-01-01", "2011-01-01", 6, "15:00:00", "16:00:00", false, null, null));
    [Fact] public void testGetOverlappingLeaveInSameDay11_empty() => Assert.Equal(0, Count("2011-01-01", "2011-01-01", 6, "09:00:00", "10:00:00", false, null, null));
    [Fact] public void testGetOverlappingLeaveMultiDayFullNoOverlap_empty() => Assert.Equal(0, Count("2011-01-05", "2011-01-10", 6, null, null, false, null, null));
    [Fact] public void testGetOverlappingLeaveMultiDayPartialStartDayFullDayNonStartNoMatch_empty() => Assert.Equal(0, Count("2010-08-01", "2010-08-08", 1, "10:00:00", "13:00:00", false, null, null));
    [Fact] public void testGetOverlappingLeaveMultiDayPartialStartDayPartialDayStartNoMatch_empty() => Assert.Equal(0, Count("2011-04-02", "2011-04-06", 6, "10:00:00", "13:00:00", false, null, null));
    [Fact] public void testGetOverlappingLeaveMultiDayPartialStartDayEndDay_empty() => Assert.Equal(0, Count("2011-01-01", "2011-04-02", 6, "14:00:00", "15:20:00", false, "12:00:00", "13:00:00"));
    [Fact] public void testGetOverlappingLeaveMultiDayPartialEndDayMatchPartialDayEndNoMatch_empty() => Assert.Equal(0, Count("2011-03-25", "2011-04-02", 6, null, null, false, "12:50:00", "13:00:00"));
}
