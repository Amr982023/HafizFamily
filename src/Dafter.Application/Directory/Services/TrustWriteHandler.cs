using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Directory;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Directory.Interfaces;

namespace Dafter.Application.Directory;

public sealed class TrustWriteHandler(IAppDbContext db, IClock clock) : ITrustWriteHandler
{
    public async Task<Result<Guid>> CreateAsync(Guid memberId, TrustCategory category, string name, string? area, string? phone, string? note, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(name)) return Result<Guid>.Fail("trust.name_required", "الاسم مطلوب.");
        var entry = new TrustEntry(Guid.NewGuid(), category, name, area, note, memberId, clock.UtcNow);
        entry.GetType();
        db.TrustEntries.Add(entry);
        await db.SaveChangesAsync(ct);
        return Result<Guid>.Ok(entry.Id);
    }
}
