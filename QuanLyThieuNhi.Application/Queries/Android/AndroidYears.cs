using MediatR;

namespace QuanLyThieuNhi.Application.Queries.Android;

public sealed record AndroidYear(Guid Id, string Name, DateOnly StartDate, DateOnly EndDate, bool IsActive);
public sealed record AndroidItems<T>(IReadOnlyList<T> Items);
public sealed record AndroidYears(Guid ActorId) : IRequest<AndroidItems<AndroidYear>>;

public interface IAndroidYears
{
    Task<IReadOnlyList<AndroidYear>> ListAsync(Guid actorId, CancellationToken ct);
}

internal sealed class AndroidYearsHandler(IAndroidYears years) : IRequestHandler<AndroidYears, AndroidItems<AndroidYear>>
{
    public async Task<AndroidItems<AndroidYear>> Handle(AndroidYears request, CancellationToken ct) =>
        new(await years.ListAsync(request.ActorId, ct));
}
