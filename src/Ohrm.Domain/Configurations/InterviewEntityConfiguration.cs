using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class InterviewEntityConfiguration : IEntityTypeConfiguration<Interview>
{
    public void Configure(EntityTypeBuilder<Interview> b)
    {
        b.ToTable("ohrm_job_interview");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.InterviewName).HasColumnName("interview_name").HasMaxLength(100);
        b.Property(x => x.InterviewDate).HasColumnName("interview_date").HasColumnType("date");
        b.Property(x => x.InterviewTime).HasColumnName("interview_time");
        b.Property(x => x.Note).HasColumnName("note").HasColumnType("longtext");
        b.Property(x => x.CandidateVacancyId).HasColumnName("candidate_vacancy_id");
        b.Property(x => x.CandidateId).HasColumnName("candidate_id");
        b.HasOne(x => x.CandidateVacancy).WithMany().HasForeignKey(x => x.CandidateVacancyId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Candidate).WithMany().HasForeignKey(x => x.CandidateId).OnDelete(DeleteBehavior.NoAction);
    }
}
