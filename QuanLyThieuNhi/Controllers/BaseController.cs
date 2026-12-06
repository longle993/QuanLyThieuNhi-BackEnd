using MediatR;
using System.Security.Claims;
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

        // Endpoints that return the MediatR response directly keep their existing HTTP payload.
        protected Task<TResponse> Handler<TResponse>(IRequest<TResponse> request, CancellationToken ct) =>
            SendAsync(request, ct);

        protected Task<TResponse> Handler<TResponse>(IRawApiRequest<TResponse> request, CancellationToken ct) =>
            SendAsync(request.ToRequest(), ct);

        protected Task<TResponse> Handler<TResponse>(IActorApiRequest<TResponse> request, CancellationToken ct) =>
            SendAsync(request.ToRequest(Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!)), ct);

        protected Task Handler(IRequest request, CancellationToken ct) => SendAsync(request, ct);

        protected async Task<ActionResult<ApiResult<TData>>> Handler<TData>(
            IApiRequest<TData> request, CancellationToken ct, Func<TData, ActionResult<ApiResult<TData>>> mapResult)
        {
            var data = await SendAsync(request.ToRequest(), ct);
            return mapResult(data);
        }

        protected Task<IActionResult> Handler(IApiRequest request, CancellationToken ct) =>
            NoContentAfter(request.ToRequest(), ct);

        protected async Task<IActionResult> NoContentAfter(IRequest request, CancellationToken ct)
        {
            await SendAsync(request, ct);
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
