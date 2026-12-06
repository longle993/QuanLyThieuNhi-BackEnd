using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Application.Models.Dtos;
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
        public Task<ActionResult<ApiResult<IReadOnlyList<LopDto>>>> GetList([Bind(Prefix = "")] RequestGetLopList request, CancellationToken ct) =>
            Handler(request, ct);

        [HttpGet("{id:guid}")]
        [Permission(FunctionIds.Lop, ActionIds.View, allowActiveAdmin: true)]
        [ProducesResponseType<ApiResult<LopDto>>(StatusCodes.Status200OK)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ApiResult<LopDto>>(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public Task<ActionResult<ApiResult<LopDto?>>> GetById([Bind(Prefix = "")] RequestGetLopById request, CancellationToken ct)
            => Handler(request, ct);

        [HttpPost]
        [Permission(FunctionIds.Lop, ActionIds.Create, allowActiveAdmin: true)]
        [ServiceFilter(typeof(CheckInOpsAntiforgery))]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status201Created)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public Task<ActionResult<ApiResult<object>>> Create([FromBody] RequestCreateLopDto request, CancellationToken ct)
            => Handler(request, ct, nameof(GetById));

        [HttpPut("{id:guid}")]
        [Permission(FunctionIds.Lop, ActionIds.Update, allowActiveAdmin: true)]
        [ServiceFilter(typeof(CheckInOpsAntiforgery))]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
        public Task<IActionResult> Update(UpdateLopRequest request, CancellationToken ct)
            => Handler(request, ct);

        [HttpDelete("{id:guid}")]
        [Permission(FunctionIds.Lop, ActionIds.Delete, allowActiveAdmin: true)]
        [ServiceFilter(typeof(CheckInOpsAntiforgery))]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
        public Task<IActionResult> Delete([Bind(Prefix = "")] RequestDeleteLop request, CancellationToken ct) =>
            Handler(request, ct);
    }
}
