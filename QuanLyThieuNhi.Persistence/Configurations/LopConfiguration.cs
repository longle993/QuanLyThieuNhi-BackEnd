using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Persistence.Configurations
{
    public class LopConfiguration : IEntityTypeConfiguration<Lop>
    {
        public void Configure(EntityTypeBuilder<Lop> builder)
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.PhanNganh).IsRequired();
            builder.Property(x => x.TenLop).IsRequired().HasMaxLength(50);
            builder.Property(x => x.Status).IsRequired();
            builder.Property(x => x.CreatedAt).IsRequired();
            builder.Property(x => x.UpdatedAt).IsRequired();
            builder.HasIndex(x => new { x.NamHocId, x.PhanNganh, x.TenLop }).IsUnique();
            builder.HasOne(x => x.NamHoc)
                .WithMany()
                .HasForeignKey(x => x.NamHocId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
