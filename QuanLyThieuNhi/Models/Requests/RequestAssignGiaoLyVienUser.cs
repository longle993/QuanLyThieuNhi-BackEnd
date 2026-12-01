using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.GiaoLyVienCommand.AssignGiaoLyVienUser;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Models.Interfaces;

namespace QuanLyThieuNhi.Models.Requests;

/// <summary>Dữ liệu để gán tài khoản cho giáo lý viên.</summary>
public sealed record RequestAssignGiaoLyVienUser
    : IApiRequest<AssignGiaoLyVienResult>, IValidatableObject
{
    [FromRoute(Name = "giaoLyVienId")]
    public Guid GiaoLyVienId { get; init; }

    [FromBody]
    public required AssignUserRequest Body { get; init; }

    public IRequest<AssignGiaoLyVienResult> ToRequest() =>
        new AssignGiaoLyVienUserCommand(GiaoLyVienId, Body.UserId);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (GiaoLyVienId == Guid.Empty || Body.UserId == Guid.Empty)
        {
            yield return new ValidationResult("ID không hợp lệ");
        }
    }
}

/// <summary>JSON body chứa ID tài khoản cần gán.</summary>
public sealed record AssignUserRequest(Guid UserId);
