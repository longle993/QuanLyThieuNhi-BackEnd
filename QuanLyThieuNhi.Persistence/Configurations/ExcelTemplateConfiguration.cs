using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace QuanLyThieuNhi.Persistence.Configurations;

internal sealed class ExcelTemplateConfiguration : IEntityTypeConfiguration<ExcelTemplate>
{
    public void Configure(EntityTypeBuilder<ExcelTemplate> builder)
    {
        builder.HasKey(x => new { x.Direction, x.Resource, x.TemplateId });
        builder.Property(x => x.TemplateId).HasMaxLength(64).IsUnicode(false);
        builder.Property(x => x.Hash).HasMaxLength(64).IsUnicode(false);
    }
}
