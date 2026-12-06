using Microsoft.AspNetCore.Mvc;

namespace QuanLyThieuNhi.Models.Requests;

public class CatalogAvatarByIdRequest
{
    [FromRoute(Name = "id")] public Guid Id { get; init; }
}

public class CatalogAvatarRequest : CatalogAvatarByIdRequest
{
    [FromRoute(Name = "personType")] public string? PersonType { get; init; }
}

public sealed class UpdateCatalogAvatarRequest : CatalogAvatarRequest
{
    [FromForm(Name = "file")] public required IFormFile File { get; init; }
}

public class RosterAvatarRequest
{
    [FromRoute(Name = "id")] public Guid Id { get; init; }
    [FromRoute(Name = "personType")] public required string PersonType { get; init; }
    [FromRoute(Name = "personId")] public Guid PersonId { get; init; }
}

public sealed class UpdateRosterAvatarRequest : RosterAvatarRequest
{
    [FromForm(Name = "file")] public required IFormFile File { get; init; }
}
