using MediatR;
using QuanLyThieuNhi.Application.Queries.Android;

namespace QuanLyThieuNhi.Application.Commands.CheckInOps;

public sealed record WeeklySlotInput(Guid YearId, Guid ClassId, DayOfWeek DayOfWeek, DateOnly FromDate,
    DateOnly? UntilDate, TimeOnly OpensAt, TimeOnly ClosesAt, bool StudentAttendanceEnabled, bool CatechistAttendanceEnabled,
    Guid? Version);
public sealed record WeeklyExceptionInput(bool Cancelled, TimeOnly? OpensAt, TimeOnly? ClosesAt,
    bool? StudentAttendanceEnabled, bool? CatechistAttendanceEnabled);
public sealed record WeeklyExceptionDto(DateOnly Date, bool Cancelled, TimeOnly? OpensAt, TimeOnly? ClosesAt,
    bool? StudentAttendanceEnabled, bool? CatechistAttendanceEnabled);
public sealed record WeeklySlotDto(Guid Id, Guid Version, Guid YearId, Guid ClassId, DayOfWeek DayOfWeek,
    DateOnly FromDate, DateOnly? UntilDate, TimeOnly OpensAt, TimeOnly ClosesAt, bool StudentAttendanceEnabled,
    bool CatechistAttendanceEnabled, IReadOnlyList<WeeklyExceptionDto> Exceptions);
public sealed record OpsPeriod(Guid YearId, Guid ClassId, DateOnly FromDate, DateOnly UntilDate);
public sealed record ListWeeklySlots(Guid ActorId, Guid YearId, Guid ClassId) : IRequest<AndroidItems<WeeklySlotDto>>;
public sealed record SaveWeeklySlot(Guid ActorId, Guid? SlotId, WeeklySlotInput Input) : IRequest<WeeklySlotDto>;
public sealed record SaveWeeklyException(Guid ActorId, Guid SlotId, DateOnly Date, WeeklyExceptionInput Input) : IRequest<WeeklyExceptionDto>;
public sealed record GenerateOpsSessions(Guid ActorId, OpsPeriod Period) : IRequest<AndroidItems<AndroidAttendanceSession>>;
public sealed record ListOpsSessions(Guid ActorId, OpsPeriod Period) : IRequest<AndroidItems<AndroidAttendanceSession>>;

public interface IOpsCalendar
{
    Task<AndroidItems<WeeklySlotDto>> ListSlotsAsync(ListWeeklySlots request, CancellationToken ct);
    Task<WeeklySlotDto> SaveSlotAsync(SaveWeeklySlot request, CancellationToken ct);
    Task<WeeklyExceptionDto> SaveExceptionAsync(SaveWeeklyException request, CancellationToken ct);
    Task<AndroidItems<AndroidAttendanceSession>> GenerateAsync(GenerateOpsSessions request, CancellationToken ct);
    Task<AndroidItems<AndroidAttendanceSession>> ListSessionsAsync(ListOpsSessions request, CancellationToken ct);
}

internal sealed class OpsCalendarHandler(IOpsCalendar calendar) :
    IRequestHandler<ListWeeklySlots, AndroidItems<WeeklySlotDto>>, IRequestHandler<SaveWeeklySlot, WeeklySlotDto>,
    IRequestHandler<SaveWeeklyException, WeeklyExceptionDto>, IRequestHandler<GenerateOpsSessions, AndroidItems<AndroidAttendanceSession>>,
    IRequestHandler<ListOpsSessions, AndroidItems<AndroidAttendanceSession>>
{
    public Task<AndroidItems<WeeklySlotDto>> Handle(ListWeeklySlots request, CancellationToken ct) => calendar.ListSlotsAsync(request, ct);
    public Task<WeeklySlotDto> Handle(SaveWeeklySlot request, CancellationToken ct) => calendar.SaveSlotAsync(request, ct);
    public Task<WeeklyExceptionDto> Handle(SaveWeeklyException request, CancellationToken ct) => calendar.SaveExceptionAsync(request, ct);
    public Task<AndroidItems<AndroidAttendanceSession>> Handle(GenerateOpsSessions request, CancellationToken ct) => calendar.GenerateAsync(request, ct);
    public Task<AndroidItems<AndroidAttendanceSession>> Handle(ListOpsSessions request, CancellationToken ct) => calendar.ListSessionsAsync(request, ct);
}
