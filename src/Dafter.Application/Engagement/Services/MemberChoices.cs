using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Feed;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Engagement;

public sealed class MemberChoices(IAppDbContext db)
{
    public async Task<IReadOnlyList<MemberChoice>> ActiveAsync(CancellationToken ct) =>
        await db.Members.Where(m => m.Status == Domain.Members.MemberStatus.Active)
            .OrderBy(m => m.FullName)
            .Select(m => new MemberChoice(m.Id, m.FullName, m.BirthDate))
            .ToListAsync(ct);
}
