using QuanLyThieuNhi.Persistence.Configurations;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Persistence.Identity;
using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Persistence
{
    public class AppDbContext : IdentityDbContext<ApplicationUser, Role, Guid>, IUnitOfWork
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }
        public DbSet<GiaoLyVien> GiaoLyViens => Set<GiaoLyVien>();
        public DbSet<Lop> Lops => Set<Lop>();


        public DbSet<Function> Functions => Set<Function>();
        public DbSet<SystemAction> Actions => Set<SystemAction>();
        public DbSet<ActionInFunction> ActionInFunctions => Set<ActionInFunction>();
        public DbSet<Permission> Permissions => Set<Permission>();
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfiguration(new RoleConfiguration());
            modelBuilder.ApplyConfiguration(new FunctionConfiguration());
            modelBuilder.ApplyConfiguration(new SystemActionConfiguration());
            modelBuilder.ApplyConfiguration(new ActionInFunctionConfiguration());
            modelBuilder.ApplyConfiguration(new PermissionConfiguration());

            modelBuilder.Entity<Function>().HasData(new Function
            {
                Id = FunctionIds.GiaoLyVien,
                Name = "Giáo lý viên",
                IsActive = true
            });
            modelBuilder.Entity<SystemAction>().HasData(new SystemAction
            {
                Id = ActionIds.Update,
                Name = "Cập nhật",
                IsActive = true
            });
            modelBuilder.Entity<ActionInFunction>().HasData(new ActionInFunction
            {
                FunctionId = FunctionIds.GiaoLyVien,
                ActionId = ActionIds.Update
            });

            modelBuilder.Entity<ApplicationUser>()
                .HasOne<GiaoLyVien>()
                .WithOne()
                .HasForeignKey<ApplicationUser>(user => user.GiaoLyVienId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
