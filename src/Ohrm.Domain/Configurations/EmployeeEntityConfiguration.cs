using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class EmployeeEntityConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> b)
    {
        b.ToTable("hs_hr_employee");
        b.HasKey(x => x.EmpNumber);
        b.Property(x => x.EmpNumber).HasColumnName("emp_number").ValueGeneratedOnAdd();
        b.Property(x => x.EmployeeId).HasColumnName("employee_id").HasMaxLength(50);
        b.Property(x => x.LastName).HasColumnName("emp_lastname").HasMaxLength(100);
        b.Property(x => x.FirstName).HasColumnName("emp_firstname").HasMaxLength(100);
        b.Property(x => x.MiddleName).HasColumnName("emp_middle_name").HasMaxLength(100);
        b.Property(x => x.NickName).HasColumnName("emp_nick_name").HasMaxLength(100);
        b.Property(x => x.Smoker).HasColumnName("emp_smoker");
        b.Property(x => x.EthnicRaceCode).HasColumnName("ethnic_race_code").HasMaxLength(13);
        b.Property(x => x.Birthday).HasColumnName("emp_birthday").HasColumnType("date");
        b.Property(x => x.Gender).HasColumnName("emp_gender");
        b.Property(x => x.MaritalStatus).HasColumnName("emp_marital_status").HasMaxLength(20);
        b.Property(x => x.SsnNumber).HasColumnName("emp_ssn_num").HasMaxLength(512);
        b.Property(x => x.SinNumber).HasColumnName("emp_sin_num").HasMaxLength(100);
        b.Property(x => x.OtherId).HasColumnName("emp_other_id").HasMaxLength(100);
        b.Property(x => x.DrivingLicenseNo).HasColumnName("emp_dri_lice_num").HasMaxLength(100);
        b.Property(x => x.DrivingLicenseExpiredDate).HasColumnName("emp_dri_lice_exp_date").HasColumnType("date");
        b.Property(x => x.MilitaryService).HasColumnName("emp_military_service").HasMaxLength(100);
        b.Property(x => x.Street1).HasColumnName("emp_street1").HasMaxLength(100);
        b.Property(x => x.Street2).HasColumnName("emp_street2").HasMaxLength(100);
        b.Property(x => x.City).HasColumnName("city_code").HasMaxLength(100);
        b.Property(x => x.Country).HasColumnName("coun_code").HasMaxLength(100);
        b.Property(x => x.Province).HasColumnName("provin_code").HasMaxLength(100);
        b.Property(x => x.Zipcode).HasColumnName("emp_zipcode").HasMaxLength(20);
        b.Property(x => x.HomeTelephone).HasColumnName("emp_hm_telephone").HasMaxLength(50);
        b.Property(x => x.Mobile).HasColumnName("emp_mobile").HasMaxLength(50);
        b.Property(x => x.WorkTelephone).HasColumnName("emp_work_telephone").HasMaxLength(50);
        b.Property(x => x.WorkEmail).HasColumnName("emp_work_email").HasMaxLength(50);
        b.Property(x => x.SalaryGradeCode).HasColumnName("sal_grd_code").HasMaxLength(13);
        b.Property(x => x.JoinedDate).HasColumnName("joined_date").HasColumnType("date");
        b.Property(x => x.OtherEmail).HasColumnName("emp_oth_email").HasMaxLength(50);
        b.Property(x => x.Custom1).HasColumnName("custom1").HasMaxLength(250);
        b.Property(x => x.Custom2).HasColumnName("custom2").HasMaxLength(250);
        b.Property(x => x.Custom3).HasColumnName("custom3").HasMaxLength(250);
        b.Property(x => x.Custom4).HasColumnName("custom4").HasMaxLength(250);
        b.Property(x => x.Custom5).HasColumnName("custom5").HasMaxLength(250);
        b.Property(x => x.Custom6).HasColumnName("custom6").HasMaxLength(250);
        b.Property(x => x.Custom7).HasColumnName("custom7").HasMaxLength(250);
        b.Property(x => x.Custom8).HasColumnName("custom8").HasMaxLength(250);
        b.Property(x => x.Custom9).HasColumnName("custom9").HasMaxLength(250);
        b.Property(x => x.Custom10).HasColumnName("custom10").HasMaxLength(250);
        b.Property(x => x.PurgedAt).HasColumnName("purged_at");
        b.Property(x => x.NationCode).HasColumnName("nation_code");
        b.Property(x => x.EmpStatus).HasColumnName("emp_status");
        b.Property(x => x.JobTitleCode).HasColumnName("job_title_code");
        b.Property(x => x.EeoCatCode).HasColumnName("eeo_cat_code");
        b.Property(x => x.WorkStation).HasColumnName("work_station");
        b.Property(x => x.TerminationId).HasColumnName("termination_id");
        b.HasOne(x => x.Nationality).WithMany().HasForeignKey(x => x.NationCode).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.EmpStatusNav).WithMany().HasForeignKey(x => x.EmpStatus).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.JobTitle).WithMany().HasForeignKey(x => x.JobTitleCode).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.JobCategory).WithMany().HasForeignKey(x => x.EeoCatCode).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.SubDivision).WithMany().HasForeignKey(x => x.WorkStation).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.EmployeeTerminationRecord).WithMany().HasForeignKey(x => x.TerminationId).OnDelete(DeleteBehavior.NoAction);
    }
}
