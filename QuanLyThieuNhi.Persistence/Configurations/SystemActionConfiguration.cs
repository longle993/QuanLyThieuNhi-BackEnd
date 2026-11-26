using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Persistence.Configurations
{
    public class SystemActionConfiguration : IEntityTypeConfiguration<SystemAction>
    {
        public void Configure(EntityTypeBuilder<SystemAction> builder)
        {
            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id).HasMaxLength(50);

            builder.Property(x => x.Name).HasMaxLength(128).IsRequired();

            builder.HasIndex(x => x.SortOrder);
        }
    }
}
