using Microsoft.AspNetCore.Mvc;

namespace QuanLyThieuNhi.Models.Requests;

public sealed record DeleteCatalogRecordsRequest(Guid[] Ids);

public abstract class CatalogDeleteRequest
{
    [FromBody]
    public required DeleteCatalogRecordsRequest Body { get; init; }
}
