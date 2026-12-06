using System.Text.Json.Serialization;

namespace QuanLyThieuNhi.Application.Common.Catalog;

public enum CatalogKind { Years, Classes, Students, Catechists }
public sealed record CatalogDeleteItem(Guid Id, string Name, string? Reason)
{
    [JsonIgnore]
    public bool Exists { get; init; } = true;
}
public sealed record CatalogDeletePreview(IReadOnlyList<CatalogDeleteItem> Items)
{
    public bool CanDelete => Items.All(item => item.Reason is null);
}

public interface ICatalogDeleteDependencies
{
    Task<CatalogDeletePreview> PreviewAsync(CatalogKind kind, Guid[] ids, CancellationToken ct);
}
