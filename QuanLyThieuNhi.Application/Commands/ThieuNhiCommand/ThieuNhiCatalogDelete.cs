using MediatR;
using QuanLyThieuNhi.Application.Common.Catalog;

namespace QuanLyThieuNhi.Application.Commands.ThieuNhiCommand;

public sealed record PreviewThieuNhiDeleteCommand(Guid[] Ids) : IRequest<CatalogDeletePreview>;
public sealed record DeleteThieuNhiCatalogCommand(Guid[] Ids) : IRequest;

internal sealed class ThieuNhiCatalogDeleteHandler(CatalogDeleteWorkflow workflow)
    : IRequestHandler<PreviewThieuNhiDeleteCommand, CatalogDeletePreview>, IRequestHandler<DeleteThieuNhiCatalogCommand>
{
    public Task<CatalogDeletePreview> Handle(PreviewThieuNhiDeleteCommand request, CancellationToken ct) =>
        workflow.PreviewAsync(CatalogKind.Students, request.Ids, ct);

    public Task Handle(DeleteThieuNhiCatalogCommand request, CancellationToken ct) =>
        workflow.DeleteAsync(CatalogKind.Students, request.Ids, id => new DeleteThieuNhiCommand(id), ct);
}
