using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Enums;

namespace QuanLyThieuNhi.Application.Interfaces;

public interface IPersonQrCodeService
{
    Task<bool> PersonExistsAsync(QrPersonKind kind, Guid personId, CancellationToken ct);
    Task<PersonQrCode?> GetAsync(QrPersonKind kind, Guid personId, CancellationToken ct);
    Task<string?> GetCodeAsync(QrPersonKind kind, Guid personId, CancellationToken ct);
    Task<QrOwner?> FindOwnerAsync(string code, CancellationToken ct);
    void Add(PersonQrCode qrCode);
}
