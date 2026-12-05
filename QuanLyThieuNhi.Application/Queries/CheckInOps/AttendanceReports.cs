using FluentValidation;
using MediatR;
using QuanLyThieuNhi.Domain.Entities.Attendance;

namespace QuanLyThieuNhi.Application.Queries.CheckInOps;

public enum TimingViolation { Late, Early }

public sealed record ReportFilters(Guid YearId, DateOnly FromDate, DateOnly UntilDate, Guid? ClassId,
    AttendancePersonType? PersonType, int Page, int PageSize);

public sealed record AttendanceReportQuery(Guid ActorId, ReportFilters Filters) : IRequest<AttendanceReport>;
public sealed record TimingReportQuery(Guid ActorId, ReportFilters Filters, TimingViolation? Violation) : IRequest<TimingReport>;

public sealed record AttendanceHistoryQuery(Guid ActorId, Guid PersonId, ReportFilters Filters) : IRequest<AttendanceHistory>;
public sealed record AttendanceHistory(IReadOnlyList<AttendanceHistoryRow> Items);
public sealed record AttendanceHistoryRow(Guid SessionId, DateOnly Date, string ClassName, DateTimeOffset OpensAtUtc,
    DateTimeOffset ClosesAtUtc, bool Present, DateTimeOffset? InAtUtc, DateTimeOffset? OutAtUtc);

public sealed record AttendanceReport(IReadOnlyList<AttendanceReportRow> Items, int Total, int Page, int PageSize,
    int Expected, int Present, int Absent);
public sealed record AttendanceReportRow(Guid PersonId, string PersonType, string FullName, string SaintName,
    int Expected, int Present, int Absent);
public sealed record TimingReport(IReadOnlyList<TimingReportRow> Items, int Total, int Page, int PageSize,
    long TotalLateMinutes, long TotalEarlyMinutes);
public sealed record TimingReportRow(Guid SessionId, DateOnly Date, Guid ClassId, string ClassName, Guid PersonId,
    string PersonType, string FullName, string SaintName, DateTimeOffset OpensAtUtc, DateTimeOffset ClosesAtUtc,
    DateTimeOffset InAtUtc, DateTimeOffset? OutAtUtc, long LateMinutes, long EarlyMinutes, bool Adjusted);

public interface IAttendanceReports
{
    Task<AttendanceReport> AttendanceAsync(AttendanceReportQuery request, CancellationToken ct);
    Task<AttendanceHistory> HistoryAsync(AttendanceHistoryQuery request, CancellationToken ct);
    Task<TimingReport> TimingAsync(TimingReportQuery request, CancellationToken ct);
}

internal sealed class AttendanceReportHandlers(IAttendanceReports reports) : IRequestHandler<AttendanceReportQuery, AttendanceReport>,
    IRequestHandler<TimingReportQuery, TimingReport>, IRequestHandler<AttendanceHistoryQuery, AttendanceHistory>
{
    public Task<AttendanceReport> Handle(AttendanceReportQuery request, CancellationToken ct) => reports.AttendanceAsync(request, ct);
    public Task<AttendanceHistory> Handle(AttendanceHistoryQuery request, CancellationToken ct) => reports.HistoryAsync(request, ct);
    public Task<TimingReport> Handle(TimingReportQuery request, CancellationToken ct) => reports.TimingAsync(request, ct);
}

public sealed class ReportFiltersValidator : AbstractValidator<ReportFilters>
{
    public ReportFiltersValidator()
    {
        RuleFor(x => x.YearId).NotEmpty().WithMessage("Cần chọn năm học.");
        RuleFor(x => x.ClassId).NotEqual(Guid.Empty).WithMessage("Lớp không hợp lệ.");
        RuleFor(x => x.PersonType).IsInEnum().WithMessage("Loại hồ sơ không hợp lệ.");
        RuleFor(x => x.FromDate).NotEmpty().WithMessage("Cần chọn ngày bắt đầu.");
        RuleFor(x => x.UntilDate).Must((input, date) => date >= input.FromDate &&
            date.DayNumber - input.FromDate.DayNumber < 92).WithMessage("Khoảng báo cáo phải từ 1 đến 92 ngày.");
        RuleFor(x => x.Page).GreaterThan(0).WithMessage("Số trang phải lớn hơn 0.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200).WithMessage("Kích thước trang phải từ 1 đến 200.");
    }
}

public sealed class AttendanceReportQueryValidator : AbstractValidator<AttendanceReportQuery>
{
    public AttendanceReportQueryValidator() => RuleFor(x => x.Filters).SetValidator(new ReportFiltersValidator());
}

public sealed class TimingReportQueryValidator : AbstractValidator<TimingReportQuery>
{
    public TimingReportQueryValidator()
    {
        RuleFor(x => x.Filters).SetValidator(new ReportFiltersValidator());
        RuleFor(x => x.Violation).IsInEnum().WithMessage("Loại vi phạm không hợp lệ.");
    }
}

public sealed class AttendanceHistoryQueryValidator : AbstractValidator<AttendanceHistoryQuery>
{
    public AttendanceHistoryQueryValidator()
    {
        RuleFor(x => x.PersonId).NotEmpty().WithMessage("Cần chọn hồ sơ.");
        RuleFor(x => x.Filters).SetValidator(new ReportFiltersValidator());
        RuleFor(x => x.Filters.PersonType).NotNull().WithMessage("Cần chọn loại hồ sơ.");
    }
}
