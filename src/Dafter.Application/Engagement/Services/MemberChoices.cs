using Dafter.Application.Engagement.Interfaces;
using Dafter.Domain.Common;

namespace Dafter.Application.Engagement;

public sealed class MemberChoices(IUnitOfWork unitOfWork) : IMemberChoices
{
    public async Task<IReadOnlyList<MemberChoice>> ActiveAsync(CancellationToken ct)
    {
        var inside = await unitOfWork.Members.ListInsideAsync(ct);
        return inside
            .OrderBy(m => m.FullName)
            .Select(m => new MemberChoice(m.Id, m.FullName, m.BirthDate))
            .ToList();
    }
}
