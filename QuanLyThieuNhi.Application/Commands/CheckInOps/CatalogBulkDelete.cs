using MediatR;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Commands.GiaoLyVienCommand.DeleteGiaoLyVien;
using QuanLyThieuNhi.Application.Commands.LopCommand.DeleteLop;
using QuanLyThieuNhi.Application.Commands.NamHocCommand;
using QuanLyThieuNhi.Application.Commands.ThieuNhiCommand;
using QuanLyThieuNhi.Application.Interfaces;

namespace QuanLyThieuNhi.Application.Commands.CheckInOps;

public enum CatalogKind { Years, Classes, Students, Catechists }
public sealed record CatalogDeleteItem(Guid Id, string Name, string? Reason);
public sealed record CatalogDeletePreview(IReadOnlyList<CatalogDeleteItem> Items)
{
    public bool CanDelete => Items.All(item => item.Reason is null);
}

public sealed record PreviewCatalogDelete(CatalogKind Kind, Guid[] Ids) : IRequest<CatalogDeletePreview>;
public sealed record DeleteCatalogItems(CatalogKind Kind, Guid[] Ids) : IRequest;

public interface ICatalogDeleteDependencies
{
    Task<CatalogDeletePreview> PreviewAsync(CatalogKind kind, Guid[] ids, CancellationToken ct);
}

internal sealed class CatalogBulkDeleteHandler(ICatalogDeleteDependencies dependencies, IUnitOfWork unitOfWork, ISender sender)
    : IRequestHandler<PreviewCatalogDelete, CatalogDeletePreview>, IRequestHandler<DeleteCatalogItems>
{
    public Task<CatalogDeletePreview> Handle(PreviewCatalogDelete request, CancellationToken ct)
    {
        Validate(request.Ids);
        return dependencies.PreviewAsync(request.Kind, request.Ids, ct);
    }

    public async Task Handle(DeleteCatalogItems request, CancellationToken ct)
    {
        Validate(request.Ids);
        await unitOfWork.SaveSerializableAsync(async token =>
        {
            var preview = await dependencies.PreviewAsync(request.Kind, request.Ids, token);
            if (!preview.CanDelete)
                throw new AndroidFailure(409, "CATALOG_DELETE_BLOCKED",
                    "Dữ liệu đã thay đổi hoặc có liên kết cần giữ. Hãy kiểm tra lại danh sách xóa.");
            foreach (var id in request.Ids.Order())
                await sender.Send(ToDeleteRequest(request.Kind, id), token);
        }, ct);
    }

    private static void Validate(Guid[] ids)
    {
        if (ids.Length is < 1 or > 50 || ids.Contains(Guid.Empty) || ids.Distinct().Count() != ids.Length)
            throw new AndroidFailure(400, "VALIDATION_ERROR", "Chọn từ 1 đến 50 bản ghi khác nhau.");
    }

    private static IRequest ToDeleteRequest(CatalogKind kind, Guid id) => kind switch
    {
        CatalogKind.Years => new DeleteNamHocCommand(id),
        CatalogKind.Classes => new DeleteLopCommand(id),
        CatalogKind.Students => new DeleteThieuNhiCommand(id),
        CatalogKind.Catechists => new DeleteGiaoLyVienCommand(id),
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };
}
