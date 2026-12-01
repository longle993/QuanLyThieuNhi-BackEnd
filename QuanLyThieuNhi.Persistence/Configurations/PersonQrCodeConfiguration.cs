using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuanLyThieuNhi.Domain.Entities.UserEntities;

namespace QuanLyThieuNhi.Persistence.Configurations;

public sealed class PersonQrCodeConfiguration : IEntityTypeConfiguration<PersonQrCode>
{
    public void Configure(EntityTypeBuilder<PersonQrCode> builder)
    {
        builder.ToTable(table => table.HasCheckConstraint(
            "CK_PersonQrCodes_ExactlyOneOwner",
            "([GiaoLyVienId] IS NULL AND [ThieuNhiId] IS NOT NULL) OR ([GiaoLyVienId] IS NOT NULL AND [ThieuNhiId] IS NULL)"));
        builder.Property(x => x.Code).IsUnicode(false).HasMaxLength(PersonQrCode.CodeLength).IsConcurrencyToken();
        builder.HasIndex(x => x.Code).IsUnique();
        builder.HasIndex(x => x.GiaoLyVienId).IsUnique();
        builder.HasIndex(x => x.ThieuNhiId).IsUnique();
        builder.HasOne<GiaoLyVien>().WithOne().HasForeignKey<PersonQrCode>(x => x.GiaoLyVienId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ThieuNhi>().WithOne().HasForeignKey<PersonQrCode>(x => x.ThieuNhiId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
