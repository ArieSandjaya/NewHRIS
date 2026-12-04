using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class EmployeeLicenseEntityConfiguration : IEntityTypeConfiguration<EmployeeLicense>
{
    public void Configure(EntityTypeBuilder<EmployeeLicense> b)
    {
        b.ToTable("ohrm_emp_license");
        b.HasKey(x => new { x.EmpNumber, x.LicenseId });
        b.Property(x => x.LicenseNo).HasColumnName("license_no").HasMaxLength(50);
        b.Property(x => x.LicenseIssuedDate).HasColumnName("license_issued_date").HasColumnType("date");
        b.Property(x => x.LicenseExpiryDate).HasColumnName("license_expiry_date").HasColumnType("date");
        b.Property(x => x.LicenseId).HasColumnName("license_id");
        b.Property(x => x.EmpNumber).HasColumnName("emp_number");
        b.HasOne(x => x.License).WithMany().HasForeignKey(x => x.LicenseId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmpNumber).OnDelete(DeleteBehavior.NoAction);
    }
}
