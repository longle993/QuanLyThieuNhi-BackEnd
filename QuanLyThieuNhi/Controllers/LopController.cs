using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.LopCommand.CreateLop;
using QuanLyThieuNhi.Application.Exceptions;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Application.Queries.Lop;
using QuanLyThieuNhi.Domain.Exceptions;
using FluentValidation;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Models.Requests;

namespace QuanLyThieuNhi.Controllers
{
    public partial class LopController : BaseController
    {
        [HttpGet]
        [Permission(FunctionIds.Lop, ActionIds.View, allowActiveAdmin: true)]
        [ProducesResponseType<ApiResult<IReadOnlyList<LopDto>>>(StatusCodes.Status200OK)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public Task<ActionResult<ApiResult<IReadOnlyList<LopDto>>>> GetList([FromQuery] Guid? namHocId, CancellationToken ct)
            => Handler(new RequestGetLopList(namHocId), ct);

        [HttpGet("{id:guid}")]
        [Permission(FunctionIds.Lop, ActionIds.View, allowActiveAdmin: true)]
        [ProducesResponseType<ApiResult<LopDto>>(StatusCodes.Status200OK)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ApiResult<LopDto>>(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<ApiResult<LopDto>>> GetById(Guid id, CancellationToken ct)
        {
            try
            {
                var result = await SendAsync(new GetLopByIdQuery(id), ct);
                return Ok(ApiResult<LopDto?>.Success(result));
            }
            catch(NotFoundException ex)
            {
                return NotFound(ApiResult<LopDto?>.Failure(
                    [new ApiResultError(ApiResultErrorCodes.NotFound, ex.Message)]));
            }
        }

        [HttpPost]
        [Permission(FunctionIds.Lop, ActionIds.Create, allowActiveAdmin: true)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status201Created)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<ApiResult<object>>> Create([FromBody] RequestCreateLopDto request, CancellationToken ct)
        {
            try
            {
                var id = await SendAsync(new CreateLopCommand(request.PhanNganh, request.TenLop, request.NamHocId), ct);
                return CreatedAtAction(nameof(GetById), new { id }, ApiResult<object>.Success(new {id}));
            }
            catch(ValidationException exception)
            {
                var errors = exception.Errors.Select(error =>
                    new ApiResultError(ApiResultErrorCodes.ModelValidation, error.ErrorMessage));
                return BadRequest(ApiResult<object>.Failure(errors.ToArray()));
            }
            catch (AlreadyExistsException exception)
            {
                return Conflict(ApiResult<object>.Failure(
                    [new ApiResultError(ApiResultErrorCodes.Conflict, exception.Message)]));
            }

        }

        [HttpPut("{id:guid}")]
        [Permission(FunctionIds.Lop, ActionIds.Update, allowActiveAdmin: true)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
        public Task<IActionResult> Update([FromRoute] Guid id, [FromBody] UpdateLopBody body, CancellationToken ct)
            => Handler(new RequestUpdateLop(id, body), ct);

        [HttpDelete("{id:guid}")]
        [Permission(FunctionIds.Lop, ActionIds.Delete, allowActiveAdmin: true)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
        public Task<IActionResult> Delete([FromRoute] Guid id, CancellationToken ct)
            => Handler(new RequestDeleteLop(id), ct);
    }
}
