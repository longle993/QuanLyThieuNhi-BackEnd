namespace QuanLyThieuNhi.Domain.Entities.Attendance;

public enum AttendancePersonType { Student, Catechist }

public sealed class AttendanceSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid YearId { get; set; }
    public Guid ClassId { get; set; }
    public string ClassName { get; set; } = "";
    public DateOnly Date { get; set; }
    public DateTimeOffset OpensAtUtc { get; set; }
    public DateTimeOffset ClosesAtUtc { get; set; }
    public bool StudentAttendanceEnabled { get; set; }
    public bool CatechistAttendanceEnabled { get; set; }
    public bool Cancelled { get; set; }
    public bool ManuallyCancelled { get; set; }
    public Guid? WeeklySlotId { get; set; }
    public DateOnly? OccurrenceDate { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
    public DateTimeOffset UpdatedAt { get; set; }

    public void Revise(DateTimeOffset updatedAt)
    {
        Version = Guid.NewGuid();
        UpdatedAt = updatedAt;
    }
}

public sealed class CatechistAssignment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid YearId { get; set; }
    public Guid ClassId { get; set; }
    public Guid CatechistId { get; set; }
    public DateOnly FromDate { get; set; }
    public DateOnly? UntilDate { get; set; }
}

public sealed class AttendanceRosterEntry
{
    public Guid SessionId { get; set; }
    public AttendancePersonType PersonType { get; set; }
    public Guid PersonId { get; set; }
    public string SaintName { get; set; } = "";
    public string FamilyName { get; set; } = "";
    public string GivenName { get; set; } = "";
    public string Code { get; set; } = "";
    public string FullName => $"{FamilyName} {GivenName}".Trim();
}

public sealed class AttendanceRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SessionId { get; set; }
    public AttendancePersonType PersonType { get; set; }
    public Guid PersonId { get; set; }
    public DateTimeOffset RecordedAtUtc { get; set; }
    public bool Present { get; set; } = true;
    public DateTimeOffset? CheckedInAtUtc { get; set; }
    public DateTimeOffset? CheckedOutAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
}

public sealed class AttendanceReceipt
{
    public Guid ActorId { get; set; }
    public string RequestKeyHash { get; set; } = "";
    public string Fingerprint { get; set; } = "";
    public string ResultJson { get; set; } = "";
}

public sealed class AttendanceAudit
{
    public Guid RecordId { get; set; }
    public Guid ActorId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public string Method { get; set; } = "";
}

public sealed class LegacyCheckInCredential
{
    public string TokenHash { get; set; } = "";
    public AttendancePersonType PersonType { get; set; }
    public Guid PersonId { get; set; }
    public DateTimeOffset ImportedAtUtc { get; set; }
    public DateTimeOffset? RevokedAtUtc { get; set; }
}
