using MediatR;
using QuanLyThieuNhi.Authorization;
using Microsoft.AspNetCore.Mvc;
using FluentValidation;
using QuanLyThieuNhi.Application.Commands.GiaoLyVienCommand.AddGiaoLyVien;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Application.Exceptions;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Application.Queries.GiaoLyVien;
using QuanLyThieuNhi.Domain.Exceptions;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using Microsoft.AspNetCore.Authorization;
using QuanLyThieuNhi.Application.Commands.GiaoLyVienCommand.AssignGiaoLyVienUser;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Application.Commands.GiaoLyVienCommand.UpdateGiaoLyVien;

namespace QuanLyThieuNhi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class GiaoLyVienController : ControllerBase
    {

        private readonly ISender _sender;
        public GiaoLyVienController(ISender sender)
        {
            _sender = sender;
        }

        [HttpGet("{id:guid}")]
        [ProducesResponseType<ApiResult<GiaoLyVienDto>>(StatusCodes.Status200OK)]
        [ProducesResponseType<ApiResult<GiaoLyVienDto>>(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApiResult<GiaoLyVienDto?>>> GetById(Guid id, CancellationToken ct)
        {
            try
            {
                var giaoLyVien = await _sender.Send(new GetGiaoLyVienByIdQuery(id), ct);
                return Ok(ApiResult<GiaoLyVienDto?>.Success(giaoLyVien));
            }
            catch (NotFoundException)
            {
                return NotFound(ApiResult<GiaoLyVienDto?>.Failure(
                    [new ApiResultError(ApiResultErrorCodes.NotFound, "Không tìm thấy giáo lý viên.")]));
            }
        }

        [HttpPost]
        [Authorize(Policy = GiaoLyVienAuthorization.AdminPolicy)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status201Created)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<ApiResult<object>>> Create([FromBody] RequestCreateGiaoLyVienDto request, CancellationToken cancellationToken)
        {
            var command = new CreateGiaoLyVienCommand(request.TenThanh, request.HoTenDem, request.Ten, request.NgaySinh, request.GioiTinh);
            try
            {
                var id = await _sender.Send(command, cancellationToken);
                return CreatedAtAction(nameof(GetById), new { id }, ApiResult<object>.Success(new { id }));
            }
            catch (AlreadyExistsException exception)
            {
                return Conflict(ApiResult<object>.Failure(
                    [new ApiResultError(ApiResultErrorCodes.Conflict, exception.Message)]));
            }
            catch (ValidationException exception)
            {
                var errors = exception.Errors.Select(error =>
                    new ApiResultError(ApiResultErrorCodes.ModelValidation, error.ErrorMessage));
                return BadRequest(ApiResult<object>.Failure(errors.ToArray()));
            }
        }

        [Authorize(Policy = GiaoLyVienAuthorization.AdminPolicy)]
        [HttpPut("{giaoLyVienId:guid}/user")]
        public async Task<ActionResult<ApiResult<object>>> AssignUser(Guid giaoLyVienId, [FromBody] AssignUserRequest request, CancellationToken ct)
        {
            if (giaoLyVienId == Guid.Empty || request.UserId == Guid.Empty)
            {
                return BadRequest(ApiResult<object>.Failure([new ApiResultError(ApiResultErrorCodes.ModelValidation, "ID không hợp lệ")]));
            }

            var result = await _sender.Send(new AssignGiaoLyVienUserCommand(giaoLyVienId, request.UserId), ct);

            return result switch
            {
                AssignGiaoLyVienResult.Assigned =>
                    Ok(ApiResult<object>.Success(new { giaoLyVienId, userId = request.UserId })),
                AssignGiaoLyVienResult.AccountNotFound =>
                    NotFound(AssignmentError(ApiResultErrorCodes.NotFound, "Không tìm thấy tài khoản.")),
                AssignGiaoLyVienResult.GiaoLyVienNotFound =>
                    NotFound(AssignmentError(ApiResultErrorCodes.NotFound, "Không tìm thấy giáo lý viên.")),
                AssignGiaoLyVienResult.AccountAlreadyLinked =>
                    Conflict(AssignmentError(ApiResultErrorCodes.Conflict, "Tài khoản đã gắn với giáo lý viên khác.")),
                AssignGiaoLyVienResult.GiaoLyVienAlreadyLinked =>
                    Conflict(AssignmentError(ApiResultErrorCodes.Conflict, "Giáo lý viên đã có tài khoản.")),
                AssignGiaoLyVienResult.ConcurrentUpdate =>
                    Conflict(AssignmentError(ApiResultErrorCodes.Conflict, "Tài khoản vừa được cập nhật. Hãy thử lại.")),
                _ => throw new InvalidOperationException("Kết quả gán tài khoản không hợp lệ.")
            };
        }

        [HttpPatch("{id:guid}")]
        [Permission(FunctionIds.GiaoLyVien, ActionIds.Update, allowActiveAdmin: true)]
        public async Task<ActionResult<ApiResult<object>>> Update([FromRoute] Guid id, [FromBody] RequestUpdateGiaoLyVienDto request, CancellationToken ct)
        {
            try
            {
                await _sender.Send(new UpdateGiaoLyVienCommand(id, request.TenThanh, request.HoTenDem, request.Ten, request.NgaySinh, request.GioiTinh), ct);
                return NoContent();
            }
            catch(NotFoundException)
            {
                return NotFound(ApiResult<object>.Failure([new ApiResultError(ApiResultErrorCodes.NotFound, "Không tìm thấy giáo lý viên.")]));
            }
            catch(ValidationException exception)
            {
                var errors = exception.Errors.Select(error =>
                    new ApiResultError(ApiResultErrorCodes.ModelValidation, error.ErrorMessage));
                return BadRequest(ApiResult<object>.Failure(errors.ToArray()));
            }


        }
        private static ApiResult<object> AssignmentError(ApiResultErrorCodes code, string message)
        {
            return ApiResult<object>.Failure([new ApiResultError(code, message)]);
        }
    }

    public sealed record AssignUserRequest(Guid UserId);
}
