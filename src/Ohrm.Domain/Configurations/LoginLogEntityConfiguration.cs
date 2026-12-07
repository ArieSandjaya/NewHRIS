using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class LoginLogEntityConfiguration : IEntityTypeConfiguration<LoginLog>
{
    public void Configure(EntityTypeBuilder<LoginLog> b)
    {
        b.ToTable("ohrm_login");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.UserName).HasColumnName("user_name").HasMaxLength(255);
        b.Property(x => x.UserRoleName).HasColumnName("user_role_name").HasColumnType("longtext");
        b.Property(x => x.UserRolePredefined).HasColumnName("user_role_predefined");
        b.Property(x => x.LoginTime).HasColumnName("login_time");
    }
}
