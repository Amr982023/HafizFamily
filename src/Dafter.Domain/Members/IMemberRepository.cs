using Dafter.Domain.Members;

namespace Dafter.Domain.Members;

/// <summary>
/// Members, beyond the generic CRUD: the two lists the admin dashboard reads, and the one question
/// that decides whether a request can be deleted or only stopped.
/// </summary>
public interface IMemberRepository : Common.IRepository<Member>
{
    Task<Member?> FindByEmailAsync(string email, CancellationToken ct);

    Task<string?> FindNameAsync(Guid memberId, CancellationToken ct);

    Task<IReadOnlyList<Member>> ListWaitingAsync(CancellationToken ct);

    Task<IReadOnlyList<Member>> ListInsideAsync(CancellationToken ct);

    /// <summary>True when the member wrote anything at all, anywhere in the notebook.</summary>
    Task<bool> HasWrittenAnythingAsync(Guid memberId, CancellationToken ct);

    void RemoveSessions(Guid memberId);

    /// <summary>Clears the «waiting for activation» bell entries for a member who has been handled.</summary>
    void ClearPendingNotifications(Guid memberId);
}
