using QuanLyThieuNhi.Domain.Enums;

namespace QuanLyThieuNhi.Application.Models.Dtos;

public sealed record QrOwner(QrPersonKind Kind, Guid PersonId);

public sealed record QrClassDto(Guid NamHocId, Guid LopId, string TenLop, PhanNganh PhanNganh);

public sealed record QrScanDto(
    string Loai, Guid Id, string TenThanh, string HoTenDem, string Ten, QrClassDto? Lop);
