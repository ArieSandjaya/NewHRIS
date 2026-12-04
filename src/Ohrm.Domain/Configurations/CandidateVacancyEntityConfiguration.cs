using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class CandidateVacancyEntityConfiguration : IEntityTypeConfiguration<CandidateVacancy>
{
    public void Configure(EntityTypeBuilder<CandidateVacancy> b)
    {
        b.ToTable("ohrm_job_candidate_vacancy");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Status).HasColumnName("status").HasMaxLength(100);
        b.Property(x => x.AppliedDate).HasColumnName("applied_date").HasColumnType("date");
        b.Property(x => x.CandidateId).HasColumnName("candidate_id");
        b.Property(x => x.VacancyId).HasColumnName("vacancy_id");
        b.HasOne(x => x.Candidate).WithMany().HasForeignKey(x => x.CandidateId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Vacancy).WithMany().HasForeignKey(x => x.VacancyId).OnDelete(DeleteBehavior.NoAction);
    }
}
