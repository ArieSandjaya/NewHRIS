using Ohrm.Core.Leave;
using Xunit;

namespace Ohrm.Core.Tests;

public class LeaveReportRulesTests
{
    [Theory]
    [InlineData(0, "0.00")]
    [InlineData(1, "1.00")]
    [InlineData(2.5, "2.50")]
    [InlineData(1234.5, "1,234.50")]
    [InlineData(1234567.891, "1,234,567.89")]
    [InlineData(0.125, "0.13")]
    [InlineData(-1.5, "-1.50")]
    public void Days_are_formatted_like_number_format(double value, string expected)
    {
        Assert.Equal(expected, LeaveReportRules.Days(value));
    }

    [Fact]
    public void The_report_definitions_have_six_columns_with_the_first_pinned()
    {
        foreach (var name in new[] { LeaveReportRules.EmployeeReport, LeaveReportRules.MyReport, LeaveReportRules.LeaveTypeReport })
        {
            var d = LeaveReportRules.Definition(name)!;
            Assert.Equal(6, d.Headers.Count);
            Assert.Equal("colPinStart", d.Headers[0].Pin);
            Assert.Equal("balanceDays", d.Headers[5].Prop);
        }
        Assert.Equal("leaveTypeName", LeaveReportRules.Definition(LeaveReportRules.EmployeeReport)!.Headers[0].Prop);
        Assert.Equal("employeeName", LeaveReportRules.Definition(LeaveReportRules.LeaveTypeReport)!.Headers[0].Prop);
        Assert.Null(LeaveReportRules.Definition("unknown"));
    }

    [Fact]
    public void Past_employees_are_tagged()
    {
        Assert.Equal("Ann Lee", LeaveReportRules.EmployeeName("Ann", "Lee", false));
        Assert.Equal("Ann Lee (Past Employee)", LeaveReportRules.EmployeeName("Ann", "Lee", true));
    }

    [Fact]
    public void Cell_links_point_to_the_my_screens_only_for_the_my_report()
    {
        var from = new DateTime(2026, 1, 1);
        var to = new DateTime(2026, 12, 31);
        var my = LeaveReportRules.Urls(true, true, 5, from, to, 3);
        Assert.Equal("/leave/viewMyLeaveEntitlements?empNumber=5&fromDate=2026-01-01&toDate=2026-12-31&leaveTypeId=3", my["entitlementDays"]);
        Assert.Equal("/leave/viewMyLeaveList?empNumber=5&fromDate=2026-01-01&toDate=2026-12-31&leaveTypeId=3&status=1", my["pendingApprovalDays"]);
        var other = LeaveReportRules.Urls(false, true, 5, from, to, 3);
        Assert.Equal("/leave/viewLeaveList?empNumber=5&fromDate=2026-01-01&toDate=2026-12-31&leaveTypeId=3&status=2", other["scheduledDays"]);
        Assert.Equal("/leave/viewLeaveList?empNumber=5&fromDate=2026-01-01&toDate=2026-12-31&leaveTypeId=3&status=3", other["takenDays"]);
    }
}
