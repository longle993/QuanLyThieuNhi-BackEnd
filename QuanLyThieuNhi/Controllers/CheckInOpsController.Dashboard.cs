using MediatR;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Queries.CheckInOps;
using QuanLyThieuNhi.Models.Interfaces;

namespace QuanLyThieuNhi.Controllers;

public sealed partial class CheckInOpsController
{
    [HttpGet("dashboard-layout")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public Task<DashboardLayout> ReadLayout(CancellationToken ct) =>
        SendAsync(new DashboardRequest(ActorId, null).ToRequest(), ct);

    [HttpPut("dashboard-layout")]
    public Task<DashboardLayout> SaveLayout(DashboardBody body, CancellationToken ct) =>
        SendAsync(new DashboardRequest(ActorId, body).ToRequest(), ct);

    public sealed record DashboardBody(string[] Widgets);

    private sealed record DashboardRequest(Guid UserId, DashboardBody? Body) : IApiRequest<DashboardLayout>
    {
        public IRequest<DashboardLayout> ToRequest() => Body is null
            ? new ReadDashboardLayout(UserId)
            : new SaveDashboardLayout(UserId, Body.Widgets);
    }
}
