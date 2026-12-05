using FluentValidation;
using MediatR;

namespace QuanLyThieuNhi.Application.Queries.CheckInOps;

public sealed record DashboardLayout(IReadOnlyList<string> Widgets);
public sealed record ReadDashboardLayout(Guid UserId) : IRequest<DashboardLayout>;
public sealed record SaveDashboardLayout(Guid UserId, string[] Widgets) : IRequest<DashboardLayout>;

public interface IDashboardLayoutStore
{
    Task<DashboardLayout> ReadAsync(Guid userId, CancellationToken ct);
    Task<DashboardLayout> SaveAsync(Guid userId, string[] widgets, CancellationToken ct);
}

internal sealed class DashboardLayoutHandler(IDashboardLayoutStore store) :
    IRequestHandler<ReadDashboardLayout, DashboardLayout>, IRequestHandler<SaveDashboardLayout, DashboardLayout>
{
    public Task<DashboardLayout> Handle(ReadDashboardLayout request, CancellationToken ct) => store.ReadAsync(request.UserId, ct);
    public Task<DashboardLayout> Handle(SaveDashboardLayout request, CancellationToken ct) => store.SaveAsync(request.UserId, request.Widgets, ct);
}

public sealed class SaveDashboardLayoutValidator : AbstractValidator<SaveDashboardLayout>
{
    public SaveDashboardLayoutValidator()
    {
        RuleFor(x => x.Widgets).Cascade(CascadeMode.Stop).NotEmpty()
            .Must(widgets => widgets.Length <= 3 &&
                widgets.All(x => x is "summary" or "selection" or "shortcuts") &&
                widgets.Distinct(StringComparer.Ordinal).Count() == widgets.Length)
            .WithMessage("Danh sách mục tổng quan không hợp lệ.");
    }
}
