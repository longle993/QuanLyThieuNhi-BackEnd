using MediatR;
using QuanLyThieuNhi.Application.Commands.LopCommand.DeleteLop;
using QuanLyThieuNhi.Application.Common.Catalog;
using QuanLyThieuNhi.Domain.Entities.UserEntities;

namespace QuanLyThieuNhi.Application.Commands.LopCommand;

public sealed record PreviewLopDeleteCommand(Guid[] Ids) : IRequest<CatalogDeletePreview>;
public sealed record DeleteLopCatalogCommand(Guid[] Ids, bool MissingAsNotFound = false) : IRequest;

internal sealed class LopCatalogDeleteHandler(CatalogDeleteWorkflow workflow)
    : IRequestHandler<PreviewLopDeleteCommand, CatalogDeletePreview>, IRequestHandler<DeleteLopCatalogCommand>
{
    public Task<CatalogDeletePreview> Handle(PreviewLopDeleteCommand request, CancellationToken ct) =>
        workflow.PreviewAsync(CatalogKind.Classes, request.Ids, ct);

    public Task Handle(DeleteLopCatalogCommand request, CancellationToken ct) =>
        workflow.DeleteAsync(CatalogKind.Classes, request.Ids, id => new DeleteLopCommand(id), ct, request.MissingAsNotFound ? nameof(Lop) : null);
}
