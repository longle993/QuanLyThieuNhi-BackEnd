using MediatR;
using QuanLyThieuNhi.Application.Common.Catalog;
using QuanLyThieuNhi.Domain.Entities.UserEntities;

namespace QuanLyThieuNhi.Application.Commands.NamHocCommand;

public sealed record PreviewNamHocDeleteCommand(Guid[] Ids) : IRequest<CatalogDeletePreview>;
public sealed record DeleteNamHocCatalogCommand(Guid[] Ids, bool MissingAsNotFound = false) : IRequest;

internal sealed class NamHocCatalogDeleteHandler(CatalogDeleteWorkflow workflow)
    : IRequestHandler<PreviewNamHocDeleteCommand, CatalogDeletePreview>, IRequestHandler<DeleteNamHocCatalogCommand>
{
    public Task<CatalogDeletePreview> Handle(PreviewNamHocDeleteCommand request, CancellationToken ct) =>
        workflow.PreviewAsync(CatalogKind.Years, request.Ids, ct);

    public Task Handle(DeleteNamHocCatalogCommand request, CancellationToken ct) =>
        workflow.DeleteAsync(CatalogKind.Years, request.Ids, id => new DeleteNamHocCommand(id), ct, request.MissingAsNotFound ? nameof(NamHoc) : null);
}
