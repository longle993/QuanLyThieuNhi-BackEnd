using Microsoft.AspNetCore.Mvc;

namespace QuanLyThieuNhi.Models.Requests;

public abstract class AttendanceClassCatalogRequest
{
    [FromQuery(Name = "yearId")] public Guid YearId { get; init; }
    [FromQuery(Name = "classId")] public Guid ClassId { get; init; }
    [FromQuery(Name = "onDate")] public DateOnly? OnDate { get; init; }
}
