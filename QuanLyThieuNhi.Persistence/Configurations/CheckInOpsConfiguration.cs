using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Domain.Entities.Attendance;

namespace QuanLyThieuNhi.Persistence.Configurations;

internal static class CheckInOpsConfiguration
{
    internal static void ConfigureCheckInOps(this ModelBuilder model)
    {
        model.Entity<AttendanceSession>(entity =>
        {
            entity.HasIndex(x => new { x.WeeklySlotId, x.OccurrenceDate }).IsUnique()
                .HasFilter("[WeeklySlotId] IS NOT NULL AND [OccurrenceDate] IS NOT NULL");
            entity.HasOne<WeeklyAttendanceSlot>().WithMany().HasForeignKey(x => x.WeeklySlotId).OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(table => table.HasCheckConstraint("CK_AttendanceSessions_Occurrence",
                "([WeeklySlotId] IS NULL AND [OccurrenceDate] IS NULL) OR ([WeeklySlotId] IS NOT NULL AND [OccurrenceDate] IS NOT NULL AND [OccurrenceDate] = [Date])"));
        });
        model.Entity<AttendanceRecord>(entity =>
        {
            entity.ToTable(table => table.HasCheckConstraint("CK_AttendanceRecords_CheckTimes",
                "([Present] = 1 AND [CheckedInAtUtc] IS NOT NULL AND ([CheckedOutAtUtc] IS NULL OR [CheckedOutAtUtc] >= [CheckedInAtUtc])) OR " +
                "([Present] = 0 AND [CheckedInAtUtc] IS NULL AND [CheckedOutAtUtc] IS NULL)"));
        });
        model.Entity<AttendanceEnrollmentPeriod>(entity =>
        {
            entity.HasIndex(x => new { x.YearId, x.StudentId, x.FromDate }).IsUnique();
            entity.HasIndex(x => new { x.YearId, x.ClassId, x.FromDate });
            entity.ToTable(table => table.HasCheckConstraint("CK_AttendanceEnrollmentPeriods_Range", "[UntilDate] IS NULL OR [FromDate] < [UntilDate]"));
        });
        model.Entity<AttendanceCorrectionAudit>(entity =>
        {
            entity.Property(x => x.Reason).HasMaxLength(500);
            entity.HasIndex(x => new { x.SessionId, x.CreatedAtUtc });
            entity.HasOne<AttendanceRecord>().WithMany().HasForeignKey(x => x.RecordId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<WeeklyAttendanceSlot>(entity =>
        {
            entity.HasIndex(x => new { x.YearId, x.ClassId, x.DayOfWeek, x.FromDate });
            entity.ToTable(table => table.HasCheckConstraint("CK_WeeklyAttendanceSlots_Ranges",
                "[OpensAt] < [ClosesAt] AND ([UntilDate] IS NULL OR [FromDate] < [UntilDate]) AND [DayOfWeek] BETWEEN 0 AND 6"));
        });
        model.Entity<WeeklyAttendanceException>(entity =>
        {
            entity.HasKey(x => new { x.SlotId, x.Date });
            entity.HasOne<WeeklyAttendanceSlot>().WithMany().HasForeignKey(x => x.SlotId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
