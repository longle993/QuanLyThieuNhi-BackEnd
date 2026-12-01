using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Enums;

namespace QuanLyThieuNhi.Persistence.Services;

public sealed class PersonQrCodeService(AppDbContext context) : IPersonQrCodeService
{
    public Task<bool> PersonExistsAsync(QrPersonKind kind, Guid personId, CancellationToken ct) => kind switch
    {
        QrPersonKind.GiaoLyVien => context.GiaoLyViens.AnyAsync(person => person.Id == personId, ct),
        QrPersonKind.ThieuNhi => context.ThieuNhis.AnyAsync(person => person.Id == personId, ct),
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    public Task<PersonQrCode?> GetAsync(QrPersonKind kind, Guid personId, CancellationToken ct) =>
        ForOwner(kind, personId).SingleOrDefaultAsync(ct);

    public Task<string?> GetCodeAsync(QrPersonKind kind, Guid personId, CancellationToken ct) =>
        ForOwner(kind, personId).AsNoTracking().Select(x => x.Code).SingleOrDefaultAsync(ct);

    public Task<QrOwner?> FindOwnerAsync(string code, CancellationToken ct) =>
        context.PersonQrCodes.AsNoTracking().Where(x => x.Code == code)
            .Select(x => x.GiaoLyVienId.HasValue
                ? new QrOwner(QrPersonKind.GiaoLyVien, x.GiaoLyVienId.Value)
                : new QrOwner(QrPersonKind.ThieuNhi, x.ThieuNhiId!.Value))
            .SingleOrDefaultAsync(ct);

    public void Add(PersonQrCode qrCode) => context.PersonQrCodes.Add(qrCode);

    private IQueryable<PersonQrCode> ForOwner(QrPersonKind kind, Guid personId) => kind switch
    {
        QrPersonKind.GiaoLyVien => context.PersonQrCodes.Where(x => x.GiaoLyVienId == personId),
        QrPersonKind.ThieuNhi => context.PersonQrCodes.Where(x => x.ThieuNhiId == personId),
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };
}
