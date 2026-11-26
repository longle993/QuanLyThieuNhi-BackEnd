using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using System;
using System.Collections.Generic;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace QuanLyThieuNhi.Persistence.Configurations
{
    public class GiaoLyVienConfiguration : IEntityTypeConfiguration<GiaoLyVien>
    {
        public void Configure(EntityTypeBuilder<GiaoLyVien> builder)
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.TenThanh).IsRequired().HasMaxLength(50);
            builder.Property(x => x.HoTenDem).IsRequired().HasMaxLength(50);
            builder.Property(x => x.Ten).IsRequired().HasMaxLength(50);
            builder.Property(x => x.NgaySinh).IsRequired();
            builder.Property(x => x.GioiTinh).IsRequired().HasMaxLength(1);
            builder.Property(x => x.Status).IsRequired();
            builder.Property(x => x.CreatedAt).IsRequired();
            builder.Property(x => x.UpdatedAt).IsRequired();
        }
    }
}
