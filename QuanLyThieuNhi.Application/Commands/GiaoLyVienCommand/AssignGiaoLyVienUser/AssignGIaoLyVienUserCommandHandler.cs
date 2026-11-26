using MediatR;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Application.Commands.GiaoLyVienCommand.AssignGiaoLyVienUser
{
    public record AssignGiaoLyVienUserCommand(Guid GiaoLyVienId, Guid UserId) : IRequest<AssignGiaoLyVienResult>;
    public sealed class AssignGIaoLyVienUserCommandHandler(IAccountService service) : IRequestHandler<AssignGiaoLyVienUserCommand, AssignGiaoLyVienResult>
    {

        Task<AssignGiaoLyVienResult> IRequestHandler<AssignGiaoLyVienUserCommand, AssignGiaoLyVienResult>.Handle(AssignGiaoLyVienUserCommand request, CancellationToken cancellationToken)
        {
            return service.AssignGiaoLyVienAsync(request.UserId, request.GiaoLyVienId, cancellationToken);
        }
    }
}
