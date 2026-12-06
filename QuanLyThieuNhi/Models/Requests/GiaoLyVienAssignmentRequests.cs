using MediatR;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Commands.GiaoLyVienCommand;
using QuanLyThieuNhi.Application.Queries.Android;
using QuanLyThieuNhi.Models.Interfaces;

namespace QuanLyThieuNhi.Models.Requests;

public sealed class LoadOpsAssignmentsRequest : IActorApiRequest<AndroidItems<AndroidAssignment>>
{
    [FromQuery(Name = "yearId")]
    public Guid YearId { get; init; }

    [FromQuery(Name = "classId")]
    public Guid ClassId { get; init; }

    public IRequest<AndroidItems<AndroidAssignment>> ToRequest(Guid actorId) => new LoadOpsAssignments(actorId, YearId, ClassId);
}

public sealed class CreateGiaoLyVienAssignmentRequest : IActorApiRequest<AndroidAssignment>
{
    [FromBody]
    public required OpsAssignmentInput Body { get; init; }

    public IRequest<AndroidAssignment> ToRequest(Guid actorId) => new SaveOpsAssignment(actorId, null, Body);
}

public sealed class UpdateGiaoLyVienAssignmentRequest : IActorApiRequest<AndroidAssignment>
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    [FromBody]
    public required OpsAssignmentInput Body { get; init; }

    public IRequest<AndroidAssignment> ToRequest(Guid actorId) => new SaveOpsAssignment(actorId, Id, Body);
}
