using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Domain.Entities.Attendance;

namespace QuanLyThieuNhi.Persistence.Configurations;

internal static class AttendanceConfiguration
{
    internal static void ConfigureAttendance(this ModelBuilder model)
    {
        // Roster/profile identifiers survive catalog Replace, which deletes and reinserts the principal.
        model.Entity<AttendanceSession>(entity =>
        {
            entity.Property(x => x.ClassName).HasMaxLength(50);
            entity.HasIndex(x => new { x.ClassId, x.OpensAtUtc, x.ClosesAtUtc }).IsUnique().HasFilter("[Cancelled] = 0");
            entity.HasIndex(x => new { x.YearId, x.Date });
            entity.ToTable(table => table.HasCheckConstraint("CK_AttendanceSessions_Window", "[OpensAtUtc] < [ClosesAtUtc]"));
        });
        model.Entity<CatechistAssignment>(entity =>
        {
            entity.HasIndex(x => new { x.CatechistId, x.YearId, x.ClassId, x.FromDate, x.UntilDate });
            entity.ToTable(table => table.HasCheckConstraint("CK_CatechistAssignments_Window", "[UntilDate] IS NULL OR [FromDate] < [UntilDate]"));
        });
        model.Entity<AttendanceRosterEntry>(entity =>
        {
            entity.HasKey(x => new { x.SessionId, x.PersonType, x.PersonId });
            entity.Property(x => x.Code).HasMaxLength(36).IsUnicode(false);
            entity.Property(x => x.FamilyName).HasMaxLength(50);
            entity.Property(x => x.GivenName).HasMaxLength(50);
            entity.Property(x => x.SaintName).HasMaxLength(50);
            entity.HasOne<AttendanceSession>().WithMany().HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<AttendanceRecord>(entity =>
        {
            entity.HasIndex(x => new { x.SessionId, x.PersonType, x.PersonId }).IsUnique();
            entity.HasOne<AttendanceRosterEntry>().WithMany().HasForeignKey(x => new { x.SessionId, x.PersonType, x.PersonId })
                .OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<AttendanceReceipt>(entity =>
        {
            entity.HasKey(x => new { x.ActorId, x.RequestKeyHash });
            entity.Property(x => x.RequestKeyHash).HasMaxLength(64).IsUnicode(false);
            entity.Property(x => x.Fingerprint).HasMaxLength(64).IsUnicode(false);
        });
        model.Entity<AttendanceAudit>(entity =>
        {
            entity.HasKey(x => x.RecordId);
            entity.Property(x => x.RecordId).ValueGeneratedNever();
            entity.Property(x => x.Method).HasMaxLength(12).IsUnicode(false);
            entity.HasOne<AttendanceRecord>().WithOne().HasForeignKey<AttendanceAudit>(x => x.RecordId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<LegacyCheckInCredential>(entity =>
        {
            entity.HasKey(x => x.TokenHash);
            entity.Property(x => x.TokenHash).HasMaxLength(64).IsUnicode(false);
        });
    }
}
