using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Application.Directory.Interfaces;
using Dafter.Domain.Common;
using Dafter.Domain.Directory;

namespace Dafter.Application.Directory;

public sealed class TrustWriteHandler(IUnitOfWork unitOfWork, IClock clock) : ITrustWriteHandler
{
    public async Task<Result<Guid>> CreateAsync(Guid memberId, TrustCategory category, string name, string? area, string? phone, string? note, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(name)) return Result<Guid>.Fail("trust.name_required", "الاسم مطلوب.");
        var entry = new TrustEntry(Guid.NewGuid(), category, name, area, note, memberId, clock.UtcNow);
        await unitOfWork.Directory.AddAsync(entry, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<Guid>.Ok(entry.Id);
    }
}
