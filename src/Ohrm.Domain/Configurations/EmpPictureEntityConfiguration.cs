using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class EmpPictureEntityConfiguration : IEntityTypeConfiguration<EmpPicture>
{
    public void Configure(EntityTypeBuilder<EmpPicture> b)
    {
        b.ToTable("hs_hr_emp_picture");
        b.HasKey(x => x.EmpNumber);
        b.Property(x => x.Picture).HasColumnName("epic_picture").HasColumnType("longblob");
        b.Property(x => x.Filename).HasColumnName("epic_filename").HasMaxLength(100);
        b.Property(x => x.FileType).HasColumnName("epic_type").HasMaxLength(50);
        b.Property(x => x.Size).HasColumnName("epic_file_size").HasMaxLength(20);
        b.Property(x => x.Width).HasColumnName("epic_file_width").HasMaxLength(20);
        b.Property(x => x.Height).HasColumnName("epic_file_height").HasMaxLength(20);
        b.Property(x => x.EmpNumber).HasColumnName("emp_number");
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmpNumber).OnDelete(DeleteBehavior.NoAction);
    }
}
