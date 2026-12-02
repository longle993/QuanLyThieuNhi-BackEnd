using MediatR;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Models.Interfaces;

namespace QuanLyThieuNhi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public abstract partial class BaseController : ControllerBase
    {
        private ISender Sender => HttpContext.RequestServices.GetRequiredService<ISender>();

        protected Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken)
        {
            return Sender.Send(request, cancellationToken);
        }

        protected Task SendAsync(IRequest request, CancellationToken cancellationToken)
        {
            return Sender.Send(request, cancellationToken);
        }

        protected Task<IActionResult> Handler(IApiRequest request) => Handler(request, HttpContext.RequestAborted);

        protected Task<ActionResult<ApiResult<TData>>> Handler<TData>(IApiRequest<TData> request) =>
            Handler(request, HttpContext.RequestAborted);

        protected Task<ActionResult<ApiResult<object>>> Handler(IApiRequest<Guid> request, string getByIdAction) =>
            Handler(request, HttpContext.RequestAborted, getByIdAction);

        protected async Task<ActionResult<ApiResult<TData>>> Handler<TData>(
            IApiRequest<TData> request, Func<TData, ActionResult<ApiResult<TData>>> mapResult)
        {
            var data = await SendAsync(request.ToRequest(), HttpContext.RequestAborted);
            return mapResult(data);
        }

        protected async Task<IActionResult> Handler(IApiRequest request, CancellationToken ct)
        {
            await SendAsync(request.ToRequest(), ct);
            return NoContent();
        }

        protected async Task<ActionResult<ApiResult<TData>>> Handler<TData>(IApiRequest<TData> request, CancellationToken ct)
        {
            var data = await SendAsync(request.ToRequest(), ct);
            return Ok(ApiResult<TData>.Success(data));
        }

        protected async Task<ActionResult<ApiResult<object>>> Handler(IApiRequest<Guid> request, CancellationToken ct, string getByIdAction)
        {
            var id = await SendAsync(request.ToRequest(), ct);
            return CreatedAtAction(getByIdAction, new { id }, ApiResult<object>.Success(new { id }));
        }

        protected async Task<ActionResult<ApiResult<object>>> Handler<TData>(
            IApiRequest<TData> request, CancellationToken ct,
            Func<TData, ActionResult<ApiResult<object>>> mapResult)
        {
            var data = await SendAsync(request.ToRequest(), ct);
            return mapResult(data);
        }
    }
}
