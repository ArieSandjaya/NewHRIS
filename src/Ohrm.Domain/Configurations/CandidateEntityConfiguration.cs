using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class CandidateEntityConfiguration : IEntityTypeConfiguration<Candidate>
{
    public void Configure(EntityTypeBuilder<Candidate> b)
    {
        b.ToTable("ohrm_job_candidate");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.FirstName).HasColumnName("first_name").HasMaxLength(30);
        b.Property(x => x.MiddleName).HasColumnName("middle_name").HasMaxLength(30);
        b.Property(x => x.LastName).HasColumnName("last_name").HasMaxLength(30);
        b.Property(x => x.Email).HasColumnName("email").HasMaxLength(100);
        b.Property(x => x.ContactNumber).HasColumnName("contact_number").HasMaxLength(30);
        b.Property(x => x.Status).HasColumnName("status");
        b.Property(x => x.Comment).HasColumnName("comment").HasColumnType("longtext");
        b.Property(x => x.ModeOfApplication).HasColumnName("mode_of_application");
        b.Property(x => x.DateOfApplication).HasColumnName("date_of_application").HasColumnType("date");
        b.Property(x => x.CvFileId).HasColumnName("cv_file_id");
        b.Property(x => x.CvTextVersion).HasColumnName("cv_text_version").HasColumnType("longtext");
        b.Property(x => x.Keywords).HasColumnName("keywords").HasMaxLength(255);
        b.Property(x => x.ConsentToKeepData).HasColumnName("consent_to_keep_data");
        b.Property(x => x.AddedPerson).HasColumnName("added_person");
        b.HasOne(x => x.AddedPersonNav).WithMany().HasForeignKey(x => x.AddedPerson).OnDelete(DeleteBehavior.NoAction);
    }
}
