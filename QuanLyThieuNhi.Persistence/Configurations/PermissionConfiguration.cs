using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Persistence.Configurations
{
    public class PermissionConfiguration : IEntityTypeConfiguration<Permission>
    {
        public void Configure(EntityTypeBuilder<Permission> builder)
        {
            builder.HasKey(x => new
            {
                x.RoleId,
                x.FunctionId,
                x.ActionId
            });


            builder.HasOne(x => x.Role).WithMany(x => x.Permissions).HasForeignKey(x => x.RoleId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(x => x.ActionInFunction)
                .WithMany()
                .HasForeignKey(x => new { x.FunctionId, x.ActionId })
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
