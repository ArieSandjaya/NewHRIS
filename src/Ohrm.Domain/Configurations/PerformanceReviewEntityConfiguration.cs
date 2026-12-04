using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class PerformanceReviewEntityConfiguration : IEntityTypeConfiguration<PerformanceReview>
{
    public void Configure(EntityTypeBuilder<PerformanceReview> b)
    {
        b.ToTable("ohrm_performance_review");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.StatusId).HasColumnName("status_id");
        b.Property(x => x.ReviewPeriodStart).HasColumnName("work_period_start").HasColumnType("date");
        b.Property(x => x.ReviewPeriodEnd).HasColumnName("work_period_end").HasColumnType("date");
        b.Property(x => x.DueDate).HasColumnName("due_date").HasColumnType("date");
        b.Property(x => x.CompletedDate).HasColumnName("completed_date").HasColumnType("date");
        b.Property(x => x.ActivatedDate).HasColumnName("activated_date");
        b.Property(x => x.FinalComment).HasColumnName("final_comment").HasColumnType("longtext");
        b.Property(x => x.FinalRate).HasColumnName("final_rate").HasColumnType("decimal(18,2)");
        b.Property(x => x.JobTitleCode).HasColumnName("job_title_code");
        b.Property(x => x.DepartmentId).HasColumnName("department_id");
        b.Property(x => x.EmployeeNumber).HasColumnName("employee_number");
        b.HasOne(x => x.JobTitle).WithMany().HasForeignKey(x => x.JobTitleCode).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Subunit).WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeNumber).OnDelete(DeleteBehavior.NoAction);
    }
}
