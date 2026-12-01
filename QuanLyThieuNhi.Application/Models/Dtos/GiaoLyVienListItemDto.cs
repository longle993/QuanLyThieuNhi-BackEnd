using QuanLyThieuNhi.Domain.Enums;

namespace QuanLyThieuNhi.Application.Models.Dtos;

public sealed record GiaoLyVienListItemDto(
    Guid Id, string TenThanh, string HoTenDem, string Ten, DateOnly NgaySinh, Gender GioiTinh)
    : GiaoLyVienDto(TenThanh, HoTenDem, Ten, NgaySinh, GioiTinh);
