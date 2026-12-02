using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuanLyThieuNhi.Domain.Entities.UserEntities;

namespace QuanLyThieuNhi.Persistence.Configurations;

public sealed class LichDiemDanhConfiguration : IEntityTypeConfiguration<LichDiemDanh>
{
    public void Configure(EntityTypeBuilder<LichDiemDanh> builder)
    {
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("CK_LichDiemDanhs_Gio", "[GioTu] < [GioDen]");
            table.HasCheckConstraint("CK_LichDiemDanhs_DoiTuong", "[IsGiaoLyVien] = 1 OR [IsThieuNhi] = 1");
        });
        builder.Ignore(x => x.Thu);
        builder.HasIndex(x => new { x.Ngay, x.GioTu });
        builder.Property(x => x.CreatedAt)
            .HasConversion(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
        builder.Property(x => x.UpdatedAt)
            .HasConversion(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
    }
}
