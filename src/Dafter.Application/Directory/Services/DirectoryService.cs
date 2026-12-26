using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Application.Directory.Interfaces;
using Dafter.Domain.Common;
using Dafter.Domain.Directory;

namespace Dafter.Application.Directory;

public sealed class DirectoryService(IUnitOfWork unitOfWork, IClock clock) : IDirectoryService
{
    public async Task<IReadOnlyList<TrustEntryDto>> TrustAsync(string? category, CancellationToken ct)
    {
        TrustCategory? parsed = null;
        if (!string.IsNullOrWhiteSpace(category) && Enum.TryParse<TrustCategory>(category, true, out var wanted))
            parsed = wanted;

        var rows = await unitOfWork.Directory.TrustAsync(parsed, ct);
        return rows.Select(t => new TrustEntryDto(t.Id, t.Category.ToString(), t.Name, t.Area, t.Phone, t.Note,
            t.UsedByName, t.CreatedAt)).ToList();
    }

    /// <summary>Opt-in only, with your own row always visible so you can see what you saved.</summary>
    public async Task<IReadOnlyList<NumberDto>> NumbersAsync(Guid viewerId, bool isAdmin, Guid? memberId, CancellationToken ct)
    {
        var rows = await unitOfWork.Directory.NumbersAsync(viewerId, isAdmin, memberId, ct);
        return rows.Select(m => new NumberDto(m.MemberId, m.FullName, m.Phone, m.Branch, m.OptedIn)).ToList();
    }

    /// <summary>Coarse by design: a city, never an address.</summary>
    public async Task<IReadOnlyList<MapPinDto>> MapAsync(CancellationToken ct)
    {
        var rows = await unitOfWork.Directory.MapAsync(ct);
        return rows.Select(m => new MapPinDto(m.MemberId, m.FullName, m.City, m.Branch)).ToList();
    }

    public async Task<Result<Guid>> AddTrustAsync(Guid memberId, TrustCategory category, string name, string? area, string? phone, string? note, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(name)) return Result<Guid>.Fail("trust.name_required", "الاسم مطلوب.");
        var entry = new TrustEntry(Guid.NewGuid(), category, name, area, note, memberId, clock.UtcNow);
        await unitOfWork.Directory.AddAsync(entry, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<Guid>.Ok(entry.Id);
    }
}
