namespace QuanLyThieuNhi.Domain.Entities.Attendance;

public sealed class AttendanceEnrollmentPeriod
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid YearId { get; set; }
    public Guid StudentId { get; set; }
    public Guid ClassId { get; set; }
    public DateOnly FromDate { get; set; }
    public DateOnly? UntilDate { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
