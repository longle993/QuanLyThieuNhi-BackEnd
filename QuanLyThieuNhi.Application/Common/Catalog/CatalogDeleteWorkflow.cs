using MediatR;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Domain.Exceptions;

namespace QuanLyThieuNhi.Application.Common.Catalog;

internal sealed class CatalogDeleteWorkflow(ICatalogDeleteDependencies dependencies, IUnitOfWork unitOfWork, ISender sender)
{
    public Task<CatalogDeletePreview> PreviewAsync(CatalogKind kind, Guid[] ids, CancellationToken ct)
    {
        ValidateIds(ids);
        return dependencies.PreviewAsync(kind, ids, ct);
    }

    public Task DeleteAsync(CatalogKind kind, Guid[] ids, Func<Guid, IRequest> deleteRequest,
        CancellationToken ct, string? missingEntityName = null)
    {
        ValidateIds(ids);
        return unitOfWork.SaveSerializableAsync(async token =>
        {
            var preview = await dependencies.PreviewAsync(kind, ids, token);
            if (missingEntityName is not null &&
                preview.Items.FirstOrDefault(item => !item.Exists) is { } missing)
                throw new NotFoundException(missingEntityName, missing.Id);

            if (!preview.CanDelete)
                throw new AndroidFailure(409, "CATALOG_DELETE_BLOCKED",
                    "Dữ liệu đã thay đổi hoặc có liên kết cần giữ. Hãy kiểm tra lại danh sách xóa.");
            foreach (var id in ids.Order())
                await sender.Send(deleteRequest(id), token);
        }, ct);
    }

    private static void ValidateIds(Guid[] ids)
    {
        if (ids.Length is < 1 or > 50 || ids.Contains(Guid.Empty) || ids.Distinct().Count() != ids.Length)
            throw AndroidFailure.Validation("Chọn từ 1 đến 50 bản ghi khác nhau.");
    }
}
