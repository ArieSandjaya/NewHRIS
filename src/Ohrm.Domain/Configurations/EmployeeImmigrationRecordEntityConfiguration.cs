using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class EmployeeImmigrationRecordEntityConfiguration : IEntityTypeConfiguration<EmployeeImmigrationRecord>
{
    public void Configure(EntityTypeBuilder<EmployeeImmigrationRecord> b)
    {
        b.ToTable("hs_hr_emp_passport");
        b.HasKey(x => new { x.EmpNumber, x.RecordId });
        b.Property(x => x.RecordId).HasColumnName("ep_seqno").HasColumnType("decimal(2,0)").ValueGeneratedNever();
        b.Property(x => x.Number).HasColumnName("ep_passport_num").HasMaxLength(100);
        b.Property(x => x.IssuedDate).HasColumnName("ep_passportissueddate");
        b.Property(x => x.ExpiryDate).HasColumnName("ep_passportexpiredate");
        b.Property(x => x.Comment).HasColumnName("ep_comments").HasMaxLength(255);
        b.Property(x => x.Type).HasColumnName("ep_passport_type_flg");
        b.Property(x => x.Status).HasColumnName("ep_i9_status").HasMaxLength(100);
        b.Property(x => x.ReviewDate).HasColumnName("ep_i9_review_date").HasColumnType("date");
        b.Property(x => x.CountryCode).HasColumnName("cou_code").HasMaxLength(6);
        b.Property(x => x.EmpNumber).HasColumnName("emp_number");
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmpNumber).OnDelete(DeleteBehavior.NoAction);
    }
}
