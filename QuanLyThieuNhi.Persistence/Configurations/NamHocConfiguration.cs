using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuanLyThieuNhi.Domain.Entities.UserEntities;

namespace QuanLyThieuNhi.Persistence.Configurations;

public sealed class NamHocConfiguration : IEntityTypeConfiguration<NamHoc>
{
    public void Configure(EntityTypeBuilder<NamHoc> builder)
    {
        builder.Property(x => x.TenNamHoc).HasMaxLength(50);
        builder.ToTable(table => table.HasCheckConstraint("CK_NamHocs_Ngay", "[TuNgay] <= [DenNgay]"));
    }
}
