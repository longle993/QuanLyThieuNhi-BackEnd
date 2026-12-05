using MediatR;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Models.Interfaces;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Queries.CheckInOps;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Domain.Entities.Attendance;

namespace QuanLyThieuNhi.Controllers;

public sealed partial class CheckInOpsController
{
    [HttpGet("reports/attendance")]
    [ProducesResponseType<AttendanceReport>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.Report)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public Task<AttendanceReport> AttendanceReport([FromQuery] ReportQueryInput input, CancellationToken ct) =>
        SendAsync(new AttendanceReportRequest(ActorId, input).ToRequest(), ct);

    [HttpGet("reports/history")]
    [ProducesResponseType<AttendanceHistory>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.Report)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public Task<AttendanceHistory> AttendanceHistory([FromQuery] ReportQueryInput input, [FromQuery] Guid personId, CancellationToken ct) =>
        SendAsync(new AttendanceHistoryRequest(ActorId, personId, input).ToRequest(), ct);

    private sealed record AttendanceHistoryRequest(Guid ActorId, Guid PersonId, ReportQueryInput Input) : IApiRequest<AttendanceHistory>
    {
        public IRequest<AttendanceHistory> ToRequest() => new AttendanceHistoryQuery(ActorId, PersonId, Input.ToFilters());
    }

    [HttpGet("reports/timing")]
    [ProducesResponseType<TimingReport>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.Report)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public Task<TimingReport> TimingReport([FromQuery] ReportQueryInput input, [FromQuery] string? violation, CancellationToken ct) =>
        SendAsync(new TimingReportRequest(ActorId, input, violation).ToRequest(), ct);

    public sealed class ReportQueryInput
    {
        public Guid YearId { get; init; }
        public DateOnly FromDate { get; init; }
        public DateOnly UntilDate { get; init; }
        public Guid? ClassId { get; init; }
        public string? PersonType { get; init; }
        public int Page { get; init; } = 1;
        public int PageSize { get; init; } = 25;

        internal ReportFilters ToFilters() =>
            new(YearId, FromDate, UntilDate, ClassId, OptionalName<AttendancePersonType>(PersonType, "Loại hồ sơ"), Page, PageSize);
    }

    private sealed record AttendanceReportRequest(Guid ActorId, ReportQueryInput Input) : IApiRequest<AttendanceReport>
    {
        public IRequest<AttendanceReport> ToRequest() => new AttendanceReportQuery(ActorId, Input.ToFilters());
    }

    private sealed record TimingReportRequest(Guid ActorId, ReportQueryInput Input, string? Violation) : IApiRequest<TimingReport>
    {
        public IRequest<TimingReport> ToRequest() =>
            new TimingReportQuery(ActorId, Input.ToFilters(), OptionalName<TimingViolation>(Violation, "Loại vi phạm"));
    }

    private static T? OptionalName<T>(string? value, string name) where T : struct, Enum
    {
        if (value is null)
            return null;
        if (Enum.TryParse<T>(value, ignoreCase: true, out var parsed) && Enum.IsDefined(parsed) &&
            parsed.ToString().Equals(value, StringComparison.OrdinalIgnoreCase))
            return parsed;
        throw new AndroidFailure(400, "VALIDATION_ERROR", $"{name} không hợp lệ.");
    }
}
