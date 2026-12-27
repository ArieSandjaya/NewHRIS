import re,os
import os
SRC=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','..','src')+'/'
def extract(path,name):
    s=open(SRC+path).read()
    m=re.search(r'^(?:/// .*\n)*(?:public|internal) (?:static |sealed )?(?:class|record|interface) %s\b'%re.escape(name),s,re.M)
    assert m,(path,name)
    i=m.start()
    # find end: record without body ends at ';' before any '{'
    k=m.end()
    depth=0;started=False;paren=0
    n=len(s)
    while k<n:
        c=s[k]
        if c=='/' and k+1<n and s[k+1]=='/':
            k=s.index('\n',k); continue
        if c=='@' and k+1<n and s[k+1]=='"':
            k+=2
            while True:
                if s[k]=='"':
                    if k+1<n and s[k+1]=='"': k+=2; continue
                    break
                k+=1
            k+=1; continue
        if c=='"':
            k+=1
            while s[k]!='"':
                if s[k]=='\\': k+=1
                k+=1
            k+=1; continue
        if c=="'":
            k+=1
            while s[k]!="'":
                if s[k]=='\\': k+=1
                k+=1
            k+=1; continue
        if c=='(':paren+=1
        elif c==')':paren-=1
        elif c=='{' and paren==0:
            depth+=1;started=True
        elif c=='}' and paren==0:
            depth-=1
            if started and depth==0:
                return s[i:k+1]
        elif c==';' and paren==0 and not started:
            return s[i:k+1]
        k+=1
    raise Exception('no end '+name)
parts={
 'Ohrm.Core.Leave':[
  ('Ohrm.Core/Leave/LeavePeriodService.cs',['PeriodHistory','LeavePeriod','LeavePeriodCalculator']),
  ('Ohrm.Core/Leave/HolidayService.cs',['HolidayRules']),
  ('Ohrm.Core/Leave/LeaveAllocation.cs',['LeaveDuration','LeaveParameter','LeaveDay','IWorkSchedule','LeaveAllocationRules','BasicWorkSchedule']),
  ('Ohrm.Core/Leave/LeaveEntitlementService.cs',['LeaveStatuses','EntitlementTypes','LeaveBalanceMath']),
  ('Ohrm.Core/Leave/LeaveRequestQueries.cs',['LeaveOverlapRules']),
  ('Ohrm.Core/Leave/LeaveRequestEndpoints.cs',['DurationInput','LeaveRequestInput','LeaveRequestParams']),
  ('Ohrm.Core/Leave/LeaveRequestService.cs',['LeaveRequestRules']),
  ('Ohrm.Core/Leave/LeaveBalanceEndpoints.cs',['LeaveBalanceBreakdownRules']),
  ('Ohrm.Core/Leave/LeaveReports.cs',['ReportColumn','ReportDefinition','LeaveReportRules']),
  ('Ohrm.Core/Leave/FifoConsumption.cs',['EntitlementState','LeaveDateItem','CurrentAndChange','FifoConsumption']),
  ('Ohrm.Core/Leave/WorkShiftHelpers.cs',[]),
 ],
 'Ohrm.Core.Admin':[('Ohrm.Core/Admin/WorkShiftService.cs',['WorkShiftTimes'])],
 'Ohrm.Core.Mailing':[('Ohrm.Core/Mailing/TemplateRenderer.cs',['TemplateRenderer','PhpSerializer'])],
 'Ohrm.Core.Pim':[('Ohrm.Core/Pim/EmployeeService.cs',['EmployeeRules']),('Ohrm.Core/Pim/EmployeeAccess.cs',['EmployeeScope'])],
}
out=['using System;using System.Collections.Generic;using System.Linq;using System.Globalization;using System.Text.RegularExpressions;using Ohrm.Core.Authorization;using System.Collections;using System.Text;']
for ns,items in parts.items():
    out.append('namespace %s {'%ns)
    for path,names in items:
        for n in names: out.append(extract(path,n))
    out.append('}')
# stubs
# RoleNames stub
out.append('''
namespace Ohrm.Core.Leave {
 public sealed record WorkWeekView(int Monday,int Tuesday,int Wednesday,int Thursday,int Friday,int Saturday,int Sunday);
 public static class WorkWeekService {
   public const int FullDay=0; public const int HalfDay=4; public const int NonWorkingDay=8; public const int DefaultId=1;
   public static IReadOnlyDictionary<string,int> ToIndexed(WorkWeekView v)=>new Dictionary<string,int>{["1"]=v.Monday,["2"]=v.Tuesday,["3"]=v.Wednesday,["4"]=v.Thursday,["5"]=v.Friday,["6"]=v.Saturday,["0"]=v.Sunday};
 }
 public static class FifoLeavePeriodChangeHandler {
   public static DateTime NewEndDateForCurrentPeriod(DateTime currentPeriodStart,int newMonth,int newDay){
     if (currentPeriodStart.Month == 1 && currentPeriodStart.Day == 1 && newMonth == 1 && newDay == 1) { return new DateTime(currentPeriodStart.Year, 12, 31); }
     return new DateTime(currentPeriodStart.Year + 1, newMonth, 1).AddDays(newDay - 1).AddDays(-1);
   }
 }
 public static class LeaveEntitlementService { public static bool IsDeletable(Ohrm.Domain.Entities.LeaveEntitlement e)=>!(e.DaysUsed>0); }
}
namespace Ohrm.Core.Authorization { public static class RoleNames { public const string Ess = "ESS"; public const string Admin="Admin"; public const string Supervisor="Supervisor"; } }
namespace Ohrm.Domain.Entities { public class LeaveEntitlement { public decimal DaysUsed {get;set;} } }
''')
open('Core.cs','w').write('\n'.join(out))
