using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class CandidateHistoryEntityConfiguration : IEntityTypeConfiguration<CandidateHistory>
{
    public void Configure(EntityTypeBuilder<CandidateHistory> b)
    {
        b.ToTable("ohrm_job_candidate_history");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.CandidateVacancyName).HasColumnName("candidate_vacancy_name").HasMaxLength(255);
        b.Property(x => x.Action).HasColumnName("action");
        b.Property(x => x.PerformedDate).HasColumnName("performed_date");
        b.Property(x => x.Note).HasColumnName("note").HasColumnType("longtext");
        b.Property(x => x.Interviewers).HasColumnName("interviewers").HasMaxLength(255);
        b.Property(x => x.CandidateId).HasColumnName("candidate_id");
        b.Property(x => x.VacancyId).HasColumnName("vacancy_id");
        b.Property(x => x.InterviewId).HasColumnName("interview_id");
        b.Property(x => x.PerformedBy).HasColumnName("performed_by");
        b.HasOne(x => x.Candidate).WithMany().HasForeignKey(x => x.CandidateId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Vacancy).WithMany().HasForeignKey(x => x.VacancyId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Interview).WithMany().HasForeignKey(x => x.InterviewId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.PerformedByNav).WithMany().HasForeignKey(x => x.PerformedBy).OnDelete(DeleteBehavior.NoAction);
    }
}
