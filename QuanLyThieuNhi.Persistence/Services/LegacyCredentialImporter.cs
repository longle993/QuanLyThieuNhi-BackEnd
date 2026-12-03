using System.Data;
using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Domain.Entities.Attendance;
using QuanLyThieuNhi.Domain.Enums;

namespace QuanLyThieuNhi.Persistence.Services;

public sealed record LegacyCredentialInput(string PersonType, Guid SourcePersonId, string TokenHash, DateTimeOffset? RevokedAtUtc = null);
public sealed record LegacyPersonMapping(string PersonType, Guid SourcePersonId, Guid TargetPersonId);
public sealed record LegacyCredentialImport(IReadOnlyList<LegacyCredentialInput> Credentials, IReadOnlyList<LegacyPersonMapping> Mappings);
public sealed record LegacyCredentialReport(int Imported, int Revoked, int MissingMapping, int Conflict, int AlreadyImported);

public sealed class LegacyCredentialImporter(AppDbContext db, TimeProvider timeProvider)
{
    public async Task<LegacyCredentialReport> ImportAsync(LegacyCredentialImport input, bool apply, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await AttendanceTransactions.LockAsync(db, "legacy-checkin-import", ct);
        var mappings = input.Mappings.Where(x => ValidType(x.PersonType) && x.SourcePersonId != Guid.Empty && x.TargetPersonId != Guid.Empty)
            .ToLookup(x => (x.PersonType, x.SourcePersonId), x => x.TargetPersonId);
        var credentials = input.Credentials.ToLookup(x => x.TokenHash?.ToUpperInvariant() ?? "", StringComparer.Ordinal);
        var hashes = credentials.Select(x => x.Key).Where(ValidHash).ToArray();
        var existing = await db.LegacyCheckInCredentials.Where(x => hashes.Contains(x.TokenHash))
            .ToDictionaryAsync(x => x.TokenHash, ct);
        var ids = input.Mappings.Select(x => x.TargetPersonId).Distinct().ToArray();
        var students = await db.ThieuNhis.Where(x => ids.Contains(x.Id) && x.Status == UserStatus.Active)
            .Select(x => x.Id).ToHashSetAsync(ct);
        var teachers = await db.GiaoLyViens.Where(x => ids.Contains(x.Id) && x.Status == UserStatus.Active)
            .Select(x => x.Id).ToHashSetAsync(ct);

        var imported = 0;
        var revoked = 0;
        var missing = 0;
        var conflict = 0;
        var already = 0;
        foreach (var entries in credentials)
        {
            ct.ThrowIfCancellationRequested();
            var hash = entries.Key;
            var links = entries.Select(x => (x.PersonType, x.SourcePersonId)).Distinct().ToArray();
            if (!ValidHash(hash) || links.Length != 1 || !ValidType(links[0].PersonType))
            {
                conflict += entries.Count();
                continue;
            }
            var (personType, source) = links[0];
            var state = personType == nameof(AttendancePersonType.Student) ? AttendancePersonType.Student : AttendancePersonType.Catechist;
            var targets = mappings[(personType, source)].Distinct().ToArray();
            var isRevoked = entries.Any(x => x.RevokedAtUtc is not null);
            existing.TryGetValue(hash, out var saved);

            if (isRevoked)
            {
                if (saved is not null && saved.PersonType != state)
                {
                    conflict += entries.Count();
                    continue;
                }
                if (apply && saved is { RevokedAtUtc: null })
                    saved.RevokedAtUtc = entries.Where(x => x.RevokedAtUtc.HasValue).Min(x => x.RevokedAtUtc);
                revoked += entries.Count();
                continue;
            }
            if (targets.Length == 0 || (targets.Length == 1 &&
                !(state == AttendancePersonType.Student ? students : teachers).Contains(targets[0])))
            {
                missing += entries.Count();
                continue;
            }
            if (targets.Length != 1 || (saved is not null && (saved.PersonType != state || saved.PersonId != targets[0])))
            {
                conflict += entries.Count();
                continue;
            }
            if (saved?.RevokedAtUtc is not null)
            {
                revoked += entries.Count();
                continue;
            }
            if (saved is not null)
            {
                already += entries.Count();
                continue;
            }

            if (apply)
                db.LegacyCheckInCredentials.Add(new LegacyCheckInCredential
                {
                    TokenHash = hash, PersonType = state, PersonId = targets[0], ImportedAtUtc = timeProvider.GetUtcNow()
                });
            imported++;
            already += entries.Count() - 1;
        }
        if (apply)
        {
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }

        return new(imported, revoked, missing, conflict, already);
    }

    private static bool ValidHash(string value) => value.Length == 64 && value.All(char.IsAsciiHexDigit);
    private static bool ValidType(string value) => value is nameof(AttendancePersonType.Student) or nameof(AttendancePersonType.Catechist);
}
