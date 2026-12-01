using QuanLyThieuNhi.Persistence.Configurations;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Exceptions;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Persistence.Identity;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using QuanLyThieuNhi.Domain.Entities.Authorization;

namespace QuanLyThieuNhi.Persistence
{
    public class AppDbContext : IdentityDbContext<ApplicationUser, Role, Guid>, IUnitOfWork
    {
        internal const string GiaoLyVienAccountConstraint = "FK_AspNetUsers_GiaoLyViens_GiaoLyVienId";

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }
        public DbSet<GiaoLyVien> GiaoLyViens => Set<GiaoLyVien>();
        public DbSet<Lop> Lops => Set<Lop>();


        public DbSet<Function> Functions => Set<Function>();
        public DbSet<SystemAction> Actions => Set<SystemAction>();
        public DbSet<ActionInFunction> ActionInFunctions => Set<ActionInFunction>();
        public DbSet<Permission> Permissions => Set<Permission>();

        async Task IUnitOfWork.SaveSerializableAsync(Func<CancellationToken, Task> stageChanges, CancellationToken cancellationToken)
        {
            try
            {
                await using var transaction = await Database.BeginTransactionAsync(
                    IsolationLevel.Serializable, cancellationToken);
                await stageChanges(cancellationToken);
                await SaveChangesWithConflictTranslationAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            catch (SqlException ex) when (ex.Number == 1205)
            {
                throw new ResourceConflictException("Dữ liệu vừa thay đổi. Hãy thử lại.", ex);
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 1205 })
            {
                throw new ResourceConflictException("Dữ liệu vừa thay đổi. Hãy thử lại.", ex);
            }
        }

        Task<int> IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken) => SaveChangesWithConflictTranslationAsync(cancellationToken);

        private async Task<int> SaveChangesWithConflictTranslationAsync(CancellationToken cancellationToken)
        {
            try
            {
                return await SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException ex) when (ex.Entries.Any(
                entry => entry.Entity is GiaoLyVien))
            {
                throw new ResourceConflictException("Bản ghi vừa thay đổi. Hãy tải lại dữ liệu.", ex);
            }
            catch (DbUpdateException ex) when (IsForeignKeyConflict(ex, GiaoLyVienAccountConstraint))
            {
                throw new ResourceConflictException("Giáo lý viên đã gắn với tài khoản.", ex);
            }

        }

        internal static bool IsForeignKeyConflict(DbUpdateException exception, string constraint) =>
            exception.InnerException is SqlException { Number: 547 } sqlException
            && sqlException.Message.Contains($"\"{constraint}\"", StringComparison.Ordinal);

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
