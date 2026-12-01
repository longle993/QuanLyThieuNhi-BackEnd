using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuanLyThieuNhi.Domain.Entities.UserEntities;

namespace QuanLyThieuNhi.Persistence.Configurations;

public sealed class ThieuNhiConfiguration : IEntityTypeConfiguration<ThieuNhi>
{
    public void Configure(EntityTypeBuilder<ThieuNhi> builder)
    {
        builder.Property(x => x.TenThanh).HasMaxLength(50);
        builder.Property(x => x.HoTenDem).HasMaxLength(50);
        builder.Property(x => x.Ten).HasMaxLength(50);
        builder.Property(x => x.SoDienThoaiPhuHuynh).HasMaxLength(20);
    }
}
