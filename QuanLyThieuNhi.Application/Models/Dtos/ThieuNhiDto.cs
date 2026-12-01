using QuanLyThieuNhi.Domain.Enums;

namespace QuanLyThieuNhi.Application.Models.Dtos;

public sealed record ThieuNhiDto(
    Guid Id, string TenThanh, string HoTenDem, string Ten, DateOnly NgaySinh,
    Gender GioiTinh, Guid? LopId, string SoDienThoaiPhuHuynh);
