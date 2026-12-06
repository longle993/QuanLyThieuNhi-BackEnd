using MediatR;
using QuanLyThieuNhi.Application.Commands.GiaoLyVienCommand.DeleteGiaoLyVien;
using QuanLyThieuNhi.Application.Common.Catalog;

namespace QuanLyThieuNhi.Application.Commands.GiaoLyVienCommand;

public sealed record PreviewGiaoLyVienDeleteCommand(Guid[] Ids) : IRequest<CatalogDeletePreview>;
public sealed record DeleteGiaoLyVienCatalogCommand(Guid[] Ids) : IRequest;

internal sealed class GiaoLyVienCatalogDeleteHandler(CatalogDeleteWorkflow workflow)
    : IRequestHandler<PreviewGiaoLyVienDeleteCommand, CatalogDeletePreview>, IRequestHandler<DeleteGiaoLyVienCatalogCommand>
{
    public Task<CatalogDeletePreview> Handle(PreviewGiaoLyVienDeleteCommand request, CancellationToken ct) =>
        workflow.PreviewAsync(CatalogKind.Catechists, request.Ids, ct);

    public Task Handle(DeleteGiaoLyVienCatalogCommand request, CancellationToken ct) =>
        workflow.DeleteAsync(CatalogKind.Catechists, request.Ids, id => new DeleteGiaoLyVienCommand(id), ct);
}
