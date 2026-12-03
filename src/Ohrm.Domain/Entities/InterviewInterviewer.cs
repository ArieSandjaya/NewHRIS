using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_job_interview_interviewer</c> (Recruitment module).</summary>
public class InterviewInterviewer
{
    public int InterviewId { get; set; }
    public int InterviewerId { get; set; }
    public Interview Interview { get; set; } = null!;
    public Employee Interviewer { get; set; } = null!;
}
