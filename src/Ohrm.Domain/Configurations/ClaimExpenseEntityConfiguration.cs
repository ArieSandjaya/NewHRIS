using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class ClaimExpenseEntityConfiguration : IEntityTypeConfiguration<ClaimExpense>
{
    public void Configure(EntityTypeBuilder<ClaimExpense> b)
    {
        b.ToTable("ohrm_expense");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Date).HasColumnName("date");
        b.Property(x => x.Amount).HasColumnName("amount").HasColumnType("decimal(12,2)");
        b.Property(x => x.Note).HasColumnName("note").HasMaxLength(1000);
        b.Property(x => x.IsDeleted).HasColumnName("is_deleted");
        b.Property(x => x.ExpenseTypeId).HasColumnName("expense_type_id");
        b.Property(x => x.RequestId).HasColumnName("request_id");
        b.HasOne(x => x.ExpenseType).WithMany().HasForeignKey(x => x.ExpenseTypeId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.ClaimRequest).WithMany().HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.NoAction);
    }
}
