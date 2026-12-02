using System.Globalization;
using FluentValidation;
using MediatR;
using QuanLyThieuNhi.Application.Exceptions;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Domain.Entities.UserEntities;

namespace QuanLyThieuNhi.Application.Commands.LichDiemDanhCommand;

#region Command
public sealed record CreateLichDiemDanhCommand(DateOnly Ngay, TimeOnly GioTu, TimeOnly GioDen,
    bool IsGiaoLyVien, bool IsThieuNhi) : IRequest<Guid>;

public sealed record CreateLichDiemDanhBulkCommand(DateOnly NgayTu, DateOnly NgayDen, IReadOnlyList<DayOfWeek> Thu,
    TimeOnly GioTu, TimeOnly GioDen, bool IsGiaoLyVien, bool IsThieuNhi) : IRequest<IReadOnlyList<Guid>>
{
    internal IEnumerable<DateOnly> SelectedDates()
    {
        var weekdays = Thu.ToHashSet();
        return Enumerable.Range(NgayTu.DayNumber, NgayDen.DayNumber - NgayTu.DayNumber + 1)
            .Select(DateOnly.FromDayNumber)
            .Where(date => weekdays.Contains(date.DayOfWeek));
    }
}
#endregion

#region Validator
public sealed class CreateLichDiemDanhCommandValidator : AbstractValidator<CreateLichDiemDanhCommand>
{
    public CreateLichDiemDanhCommandValidator()
    {
        RuleFor(x => x.GioDen).GreaterThan(x => x.GioTu);
        RuleFor(x => x).Must(x => x.IsGiaoLyVien || x.IsThieuNhi).WithMessage("Phải chọn ít nhất một đối tượng.");
    }
}

public sealed class CreateLichDiemDanhBulkCommandValidator : AbstractValidator<CreateLichDiemDanhBulkCommand>
{
    public CreateLichDiemDanhBulkCommandValidator()
    {
        RuleFor(x => x.GioDen).GreaterThan(x => x.GioTu);
        RuleFor(x => x).Must(x => x.IsGiaoLyVien || x.IsThieuNhi).WithMessage("Phải chọn ít nhất một đối tượng.");
        RuleFor(x => x.Thu).NotEmpty();
        RuleForEach(x => x.Thu).IsInEnum();
        RuleFor(x => x.NgayDen)
            .Must((x, ngayDen) => ngayDen >= x.NgayTu)
            .WithMessage("Ngày kết thúc phải từ ngày bắt đầu trở đi.");
        RuleFor(x => x.Thu)
            .Must((x, _) => x.SelectedDates().Any())
            .When(x => x.Thu is { Count: > 0 }
                && x.NgayDen >= x.NgayTu)
            .WithMessage("Khoảng ngày không có ngày nào thuộc các thứ đã chọn.");
    }
}
#endregion

#region Handler
internal sealed partial class LichDiemDanhCommandHandler(ILichDiemDanhService service, IUnitOfWork unitOfWork) :
    IRequestHandler<CreateLichDiemDanhCommand, Guid>,
    IRequestHandler<CreateLichDiemDanhBulkCommand, IReadOnlyList<Guid>>
{
    public async Task<Guid> Handle(CreateLichDiemDanhCommand request, CancellationToken ct)
    {
        var ids = await CreateAsync([request.Ngay], request.GioTu, request.GioDen, request.IsGiaoLyVien, request.IsThieuNhi, ct);
        return ids[0];
    }

    public Task<IReadOnlyList<Guid>> Handle(CreateLichDiemDanhBulkCommand request, CancellationToken ct) =>
        CreateAsync(request.SelectedDates().ToArray(), request.GioTu, request.GioDen,
            request.IsGiaoLyVien, request.IsThieuNhi, ct);

    private async Task<IReadOnlyList<Guid>> CreateAsync(DateOnly[] dates, TimeOnly gioTu, TimeOnly gioDen,
        bool isGiaoLyVien, bool isThieuNhi, CancellationToken ct)
    {
        var ids = new List<Guid>(dates.Length);
        await unitOfWork.SaveSerializableAsync(async token =>
        {
            await EnsureNoOverlapAsync(dates, gioTu, gioDen, null, token);
            var utcNow = DateTime.UtcNow;
            foreach (var date in dates)
            {
                var item = LichDiemDanh.Create(date, gioTu, gioDen, isGiaoLyVien, isThieuNhi, utcNow);
                service.Add(item);
                ids.Add(item.Id);
            }
        }, ct);
        return ids;
    }

    private async Task EnsureNoOverlapAsync(DateOnly[] dates, TimeOnly gioTu, TimeOnly gioDen,
        Guid? excludedId, CancellationToken ct)
    {
        // Keep each predicate's date parameters below SQL Server's limit.
        foreach (var batch in dates.Chunk(1000))
        {
            var conflict = await service.GetFirstOrDefaultAsync(item => batch.Contains(item.Ngay)
                && item.GioTu < gioDen && gioTu < item.GioDen
                && (excludedId == null || item.Id != excludedId), ct);
            if (conflict is null)
            {
                continue;
            }

            throw new ResourceConflictException(string.Create(CultureInfo.InvariantCulture,
                $"Trùng lịch điểm danh ngày {conflict.Ngay:yyyy-MM-dd}, từ {conflict.GioTu:HH:mm:ss.FFFFFFF} đến {conflict.GioDen:HH:mm:ss.FFFFFFF}."));
        }
    }
}
#endregion