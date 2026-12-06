using MediatR;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.GhiDanhCommand;
using QuanLyThieuNhi.Models.Interfaces;

namespace QuanLyThieuNhi.Models.Requests;

public sealed class TransferOpsStudentRequest : IActorApiRequest<OpsTransferResult>
{
    [FromBody]
    public required OpsTransferInput Body { get; init; }

    public IRequest<OpsTransferResult> ToRequest(Guid actorId) => new TransferOpsStudent(actorId, Body);
}
