using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Persistence.Configurations
{
    public class ActionInFunctionConfiguration : IEntityTypeConfiguration<ActionInFunction>
    {
        public void Configure(EntityTypeBuilder<ActionInFunction> builder)
        {
            builder.HasKey(x => new { x.FunctionId, x.ActionId });
            builder.HasOne(x => x.Function)
            .WithMany(x => x.ActionInFunctions)
            .HasForeignKey(x => x.FunctionId)
            .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(x => x.Action)
                .WithMany(x => x.ActionInFunctions)
                .HasForeignKey(x => x.ActionId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
