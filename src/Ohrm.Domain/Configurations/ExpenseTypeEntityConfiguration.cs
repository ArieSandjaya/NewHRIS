using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class ExpenseTypeEntityConfiguration : IEntityTypeConfiguration<ExpenseType>
{
    public void Configure(EntityTypeBuilder<ExpenseType> b)
    {
        b.ToTable("ohrm_expense_type");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(100);
        b.Property(x => x.Description).HasColumnName("description").HasMaxLength(1000);
        b.Property(x => x.Status).HasColumnName("status");
        b.Property(x => x.IsDeleted).HasColumnName("is_deleted");
        b.Property(x => x.AddedBy).HasColumnName("added_by");
        b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.AddedBy).OnDelete(DeleteBehavior.NoAction);
    }
}
