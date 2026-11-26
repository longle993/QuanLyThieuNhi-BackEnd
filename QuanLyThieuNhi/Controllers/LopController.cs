using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.LopCommand.CreateLop;
using QuanLyThieuNhi.Application.Exceptions;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Application.Queries.Lop;
using QuanLyThieuNhi.Domain.Exceptions;
using FluentValidation;

namespace QuanLyThieuNhi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class LopController : ControllerBase
    {
        private readonly ISender _sender;
        public LopController(ISender sender)
        {
            _sender = sender;
        }

        [HttpGet("{id:guid}")]
        [ProducesResponseType<ApiResult<LopDto>>(StatusCodes.Status200OK)]
        [ProducesResponseType<ApiResult<LopDto>>(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApiResult<LopDto>>> GetById(Guid id, CancellationToken ct)
        {
            try
            {
                var result = await _sender.Send(new GetLopByIdQuery(id), ct);
                return Ok(ApiResult<LopDto?>.Success(result));
            }
            catch(NotFoundException ex)
            {
                return NotFound(ApiResult<LopDto?>.Failure(
                    [new ApiResultError(ApiResultErrorCodes.NotFound, ex.Message)]));
            }
        }

        [HttpPost]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status201Created)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<ApiResult<object>>> Create([FromBody] RequestCreateLopDto request, CancellationToken ct)
        {
            try
            {
                var id = await _sender.Send(new CreateLopCommand(request.PhanNganh, request.TenLop), ct);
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
    }
}
