namespace QuanLyThieuNhi.Domain.Entities.Attendance;

public sealed class AttendanceCorrectionAudit
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RecordId { get; set; }
    public Guid SessionId { get; set; }
    public Guid ActorId { get; set; }
    public AttendancePersonType PersonType { get; set; }
    public Guid PersonId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public string Reason { get; set; } = "";
    public string? BeforeJson { get; set; }
    public string AfterJson { get; set; } = "";
}
