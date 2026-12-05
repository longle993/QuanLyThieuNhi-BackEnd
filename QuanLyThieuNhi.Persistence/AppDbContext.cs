using QuanLyThieuNhi.Persistence.Configurations;
using QuanLyThieuNhi.Persistence.Services;
using QuanLyThieuNhi.Domain.Entities.Attendance;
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
        private const string LopNamHocConstraint = "FK_Lops_NamHocs_NamHocId";
        private const string GhiDanhLopConstraint = "FK_GhiDanhs_Lops_LopId_NamHocId";
        private const string GhiDanhThieuNhiConstraint = "FK_GhiDanhs_ThieuNhis_ThieuNhiId";
        private const string GhiDanhNamHocConstraint = "FK_GhiDanhs_NamHocs_NamHocId";
        private const string LopNameIndex = "IX_Lops_NamHocId_PhanNganh_TenLop";
        private const string GhiDanhChildYearIndex = "IX_GhiDanhs_ThieuNhiId_NamHocId";
        private const string QrCodeIndex = "IX_PersonQrCodes_Code";
        private const string QrGiaoLyVienIndex = "IX_PersonQrCodes_GiaoLyVienId";
        private const string QrThieuNhiIndex = "IX_PersonQrCodes_ThieuNhiId";

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }
        public DbSet<GiaoLyVien> GiaoLyViens => Set<GiaoLyVien>();
        public DbSet<Lop> Lops => Set<Lop>();
        public DbSet<ThieuNhi> ThieuNhis => Set<ThieuNhi>();
        public DbSet<NamHoc> NamHocs => Set<NamHoc>();
        public DbSet<GhiDanh> GhiDanhs => Set<GhiDanh>();
        public DbSet<LichDiemDanh> LichDiemDanhs => Set<LichDiemDanh>();
        public DbSet<PersonQrCode> PersonQrCodes => Set<PersonQrCode>();


        public DbSet<AttendanceEnrollmentPeriod> AttendanceEnrollmentPeriods => Set<AttendanceEnrollmentPeriod>();
        public DbSet<AttendanceCorrectionAudit> AttendanceCorrectionAudits => Set<AttendanceCorrectionAudit>();
        public DbSet<WeeklyAttendanceSlot> WeeklyAttendanceSlots => Set<WeeklyAttendanceSlot>();
        public DbSet<WeeklyAttendanceException> WeeklyAttendanceExceptions => Set<WeeklyAttendanceException>();
        public DbSet<AttendanceSession> AttendanceSessions => Set<AttendanceSession>();
        public DbSet<CatechistAssignment> CatechistAssignments => Set<CatechistAssignment>();
        public DbSet<AttendanceRosterEntry> AttendanceRoster => Set<AttendanceRosterEntry>();
        public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
        public DbSet<AttendanceReceipt> AttendanceReceipts => Set<AttendanceReceipt>();
        public DbSet<AttendanceAudit> AttendanceAudits => Set<AttendanceAudit>();
        public DbSet<LegacyCheckInCredential> LegacyCheckInCredentials => Set<LegacyCheckInCredential>();
        public DbSet<AndroidAuthSession> AndroidAuthSessions => Set<AndroidAuthSession>();
        public DbSet<ExcelTemplate> ExcelTemplates => Set<ExcelTemplate>();
        public DbSet<ExcelImportReceipt> ExcelImportReceipts => Set<ExcelImportReceipt>();

        public DbSet<CheckInDashboardLayout> CheckInDashboardLayouts => Set<CheckInDashboardLayout>();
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
                entry => entry.Entity is GiaoLyVien or Lop or ThieuNhi or NamHoc or GhiDanh or PersonQrCode or LichDiemDanh))
            {
                throw new ResourceConflictException("Bản ghi vừa thay đổi. Hãy tải lại dữ liệu.", ex);
            }
            catch (DbUpdateException ex) when (IsForeignKeyConflict(ex, GiaoLyVienAccountConstraint))
            {
                throw new ResourceConflictException("Giáo lý viên đã gắn với tài khoản.", ex);
            }
            catch (DbUpdateException ex) when (IsForeignKeyConflict(ex, GhiDanhLopConstraint))
            {
                var message = ex.Entries.Any(entry => entry.Entity is Lop && entry.State == EntityState.Deleted)
                    ? "Lớp vẫn còn bản ghi ghi danh."
                    : "Lớp vừa thay đổi. Hãy tải lại dữ liệu.";
                throw new ResourceConflictException(message, ex);
            }
            catch (DbUpdateException ex) when (IsForeignKeyConflict(ex, GhiDanhThieuNhiConstraint))
            {
                var message = ex.Entries.Any(entry => entry.Entity is ThieuNhi && entry.State == EntityState.Deleted)
                    ? "Thiếu nhi vẫn còn bản ghi ghi danh."
                    : "Thiếu nhi vừa thay đổi. Hãy tải lại dữ liệu.";
                throw new ResourceConflictException(message, ex);
            }
            catch (DbUpdateException ex) when (
                IsForeignKeyConflict(ex, LopNamHocConstraint) || IsForeignKeyConflict(ex, GhiDanhNamHocConstraint))
            {
                var message = ex.Entries.Any(entry => entry.Entity is NamHoc && entry.State == EntityState.Deleted)
                    ? "Năm học vẫn còn lớp hoặc bản ghi ghi danh."
                    : "Năm học vừa thay đổi. Hãy tải lại dữ liệu.";
                throw new ResourceConflictException(message, ex);
            }
            catch (DbUpdateException ex) when (IsUniqueConflict(ex, LopNameIndex))
            {
                throw new ResourceConflictException("Lớp đã tồn tại trong phân ngành và năm học này.", ex);
            }
            catch (DbUpdateException ex) when (IsUniqueConflict(ex, GhiDanhChildYearIndex))
            {
                throw new ResourceConflictException("Thiếu nhi đã ghi danh trong năm học này.", ex);
            }
            catch (DbUpdateException ex) when (IsUniqueConflict(ex, QrCodeIndex)
                || IsUniqueConflict(ex, QrGiaoLyVienIndex) || IsUniqueConflict(ex, QrThieuNhiIndex))
            {
                throw new ResourceConflictException("Không thể cấp mã QR do xung đột dữ liệu. Hãy thử lại.", ex);
            }
        }

        internal static bool IsForeignKeyConflict(DbUpdateException exception, string constraint) =>
            exception.InnerException is SqlException { Number: 547 } sqlException
            && sqlException.Message.Contains($"\"{constraint}\"", StringComparison.Ordinal);

        private static bool IsUniqueConflict(DbUpdateException exception, string index) =>
            exception.InnerException is SqlException { Number: 2601 or 2627 } sqlException
            && sqlException.Message.Contains(index, StringComparison.Ordinal);

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<CheckInDashboardLayout>(layout =>
            {
                layout.HasKey(x => x.UserId);
                layout.Property(x => x.Widgets).HasMaxLength(64);
                layout.HasOne<ApplicationUser>().WithOne().HasForeignKey<CheckInDashboardLayout>(x => x.UserId);
            });
            modelBuilder.ConfigureAttendance();
            modelBuilder.ConfigureCheckInOps();
            modelBuilder.Entity<AndroidAuthSession>(session =>
            {
                session.Property(x => x.RefreshHash).HasMaxLength(64).IsUnicode(false);
                session.Property(x => x.SecurityStamp).HasMaxLength(256);
                session.HasIndex(x => x.RefreshHash).IsUnique();
                session.HasIndex(x => x.UserId);
                session.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId);
            });
            modelBuilder.ApplyConfiguration(new ExcelTemplateConfiguration());
            modelBuilder.Entity<ExcelImportReceipt>(receipt =>
            {
                receipt.HasKey(x => new { x.UserId, x.Resource, x.Key });
                receipt.Property(x => x.Key).HasMaxLength(64).IsUnicode(false);
                receipt.Property(x => x.Fingerprint).HasMaxLength(120).IsUnicode(false);
            });

            modelBuilder.ApplyConfiguration(new RoleConfiguration());
            modelBuilder.ApplyConfiguration(new FunctionConfiguration());
            modelBuilder.ApplyConfiguration(new SystemActionConfiguration());
            modelBuilder.ApplyConfiguration(new ActionInFunctionConfiguration());
            modelBuilder.ApplyConfiguration(new PermissionConfiguration());
            modelBuilder.ApplyConfiguration(new GiaoLyVienConfiguration());
            modelBuilder.ApplyConfiguration(new ThieuNhiConfiguration());
            modelBuilder.ApplyConfiguration(new NamHocConfiguration());
            modelBuilder.ApplyConfiguration(new LopConfiguration());
            modelBuilder.ApplyConfiguration(new GhiDanhConfiguration());
            modelBuilder.ApplyConfiguration(new LichDiemDanhConfiguration());
            modelBuilder.ApplyConfiguration(new PersonQrCodeConfiguration());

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
