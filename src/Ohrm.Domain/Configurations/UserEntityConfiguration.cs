using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class UserEntityConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("ohrm_user");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.UserName).HasColumnName("user_name").HasMaxLength(40);
        b.Property(x => x.UserPassword).HasColumnName("user_password").HasMaxLength(255);
        b.Property(x => x.Deleted).HasColumnName("deleted");
        b.Property(x => x.Status).HasColumnName("status");
        b.Property(x => x.DateEntered).HasColumnName("date_entered");
        b.Property(x => x.DateModified).HasColumnName("date_modified");
        b.Property(x => x.ModifiedUserId).HasColumnName("modified_user_id");
        b.Property(x => x.CreatedBy).HasColumnName("created_by");
        b.Property(x => x.EmpNumber).HasColumnName("emp_number");
        b.Property(x => x.UserRoleId).HasColumnName("user_role_id");
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmpNumber).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.UserRole).WithMany().HasForeignKey(x => x.UserRoleId).OnDelete(DeleteBehavior.NoAction);
    }
}
