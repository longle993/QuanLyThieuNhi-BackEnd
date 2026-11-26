using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Persistence.Identity;

namespace QuanLyThieuNhi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController(SignInManager<ApplicationUser> signInManager) : ControllerBase
    {
        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<ActionResult<ApiResult<object>>> Login(LoginRequest request)
        {
            var result = await signInManager.PasswordSignInAsync(request.UserName, request.Password, isPersistent: false, lockoutOnFailure: true);
            if (!result.Succeeded)
            {
                return Unauthorized(ApiResult<object>.Failure(
                    [new ApiResultError(ApiResultErrorCodes.Unauthorize,
                    "Tài khoản hoặc mật khẩu không đúng")]));
            }

            return Ok(ApiResult<object>.Success(new { userName = request.UserName }));
        }

    }
    public sealed record LoginRequest(string UserName, string Password);
}
