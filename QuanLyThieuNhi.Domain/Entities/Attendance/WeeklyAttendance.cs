namespace QuanLyThieuNhi.Domain.Entities.Attendance;

public sealed class WeeklyAttendanceSlot
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid YearId { get; set; }
    public Guid ClassId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public DateOnly FromDate { get; set; }
    public DateOnly? UntilDate { get; set; }
    public TimeOnly OpensAt { get; set; }
    public TimeOnly ClosesAt { get; set; }
    public bool StudentAttendanceEnabled { get; set; }
    public bool CatechistAttendanceEnabled { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class WeeklyAttendanceException
{
    public Guid SlotId { get; set; }
    public DateOnly Date { get; set; }
    public bool Cancelled { get; set; }
    public TimeOnly? OpensAt { get; set; }
    public TimeOnly? ClosesAt { get; set; }
    public bool? StudentAttendanceEnabled { get; set; }
    public bool? CatechistAttendanceEnabled { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
