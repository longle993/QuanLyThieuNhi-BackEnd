using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.AccountCommand;
using QuanLyThieuNhi.Application.Commands.AccountCommand.CreateAccount;
using QuanLyThieuNhi.Application.Exceptions;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Application.Queries.Account;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Models.Requests;

namespace QuanLyThieuNhi.Controllers
{
    [Authorize(Roles=AppRoles.Admin)]
    public class AccountController : BaseController
    {
        [HttpGet("{id:guid}")]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status200OK)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApiResult<object>>> GetById(Guid id, CancellationToken ct)
        {
            var account = await SendAsync(new GetAccountByIdQuery(id), ct);

            if (account is null)
            {
                return NotFound(ApiResult<AccountDto>.Failure([new ApiResultError(
                    ApiResultErrorCodes.NotFound, "Không tìm thấy tài khoản"
                    )]));

            }

            return Ok(ApiResult<AccountDto>.Success(account));
        }

        [HttpPost]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status201Created)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<ApiResult<object>>> CreateAccount([FromBody] RequestCreateAccountDto request, CancellationToken ct)
        {
            var command = new CreateAccountCommand(request.UserName, request.Password, request.ConfirmPassword, request.Email, request.PhoneNumber);
            try
            {
                var id = await SendAsync(command, ct);
                return CreatedAtAction(nameof(GetById), new { id }, ApiResult<object>.Success(new { id }));
            }
            catch (ValidationException exception)
            {
                var errors = exception.Errors.Select(error =>
                    new ApiResultError(ApiResultErrorCodes.ModelValidation, error.ErrorMessage));
                return BadRequest(ApiResult<object>.Failure(errors.ToArray()));
            }
            catch (AccountCreationException exception)
            {
                var result = ApiResult<object>.Failure(exception.Errors);
                if (exception.Errors.Any(error => error.Code == nameof(ApiResultErrorCodes.Conflict)))
                    return Conflict(result);

                return BadRequest(result);
            }
        }
    }
}
