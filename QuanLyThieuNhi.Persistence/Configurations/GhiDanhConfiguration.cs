using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuanLyThieuNhi.Domain.Entities.UserEntities;

namespace QuanLyThieuNhi.Persistence.Configurations;

public sealed class GhiDanhConfiguration : IEntityTypeConfiguration<GhiDanh>
{
    public void Configure(EntityTypeBuilder<GhiDanh> builder)
    {
        builder.HasIndex(x => new { x.ThieuNhiId, x.NamHocId }).IsUnique();
        builder.HasOne(x => x.ThieuNhi)
            .WithMany(x => x.GhiDanhs)
            .HasForeignKey(x => x.ThieuNhiId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Lop)
            .WithMany()
            .HasForeignKey(x => new { x.LopId, x.NamHocId })
            .HasPrincipalKey(x => new { x.Id, x.NamHocId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.NamHoc)
            .WithMany()
            .HasForeignKey(x => x.NamHocId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
