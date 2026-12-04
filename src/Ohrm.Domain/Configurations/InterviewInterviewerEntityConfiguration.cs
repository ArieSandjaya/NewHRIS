using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class InterviewInterviewerEntityConfiguration : IEntityTypeConfiguration<InterviewInterviewer>
{
    public void Configure(EntityTypeBuilder<InterviewInterviewer> b)
    {
        b.ToTable("ohrm_job_interview_interviewer");
        b.HasKey(x => new { x.InterviewId, x.InterviewerId });
        b.Property(x => x.InterviewId).HasColumnName("interview_id");
        b.Property(x => x.InterviewerId).HasColumnName("interviewer_id");
        b.HasOne(x => x.Interview).WithMany().HasForeignKey(x => x.InterviewId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Interviewer).WithMany().HasForeignKey(x => x.InterviewerId).OnDelete(DeleteBehavior.NoAction);
    }
}
