using Dafter.Domain.Members;
using Dafter.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Infrastructure.Members;

/// <summary>Members, and the questions the admin dashboard asks about them.</summary>
public sealed class MemberRepository(AppDbContext db) : GenericRepository<Member>(db), IMemberRepository
{
    public Task<Member?> FindByEmailAsync(string email, CancellationToken ct) =>
        db.Members.FirstOrDefaultAsync(m => m.Email == email, ct);

    public Task<string?> FindNameAsync(Guid memberId, CancellationToken ct) =>
        db.Members.Where(m => m.Id == memberId).Select(m => m.FullName).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<Member>> ListWaitingAsync(CancellationToken ct) =>
        await db.Members.AsNoTracking()
            .Where(m => m.Status == MemberStatus.Inactive && m.ActivatedAt == null)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Member>> ListInsideAsync(CancellationToken ct) =>
        await db.Members.AsNoTracking()
            .Where(m => m.Status == MemberStatus.Active)
            .OrderBy(m => m.ActivatedAt ?? m.CreatedAt)
            .ToListAsync(ct);

    public async Task<bool> HasWrittenAnythingAsync(Guid memberId, CancellationToken ct) =>
        await db.Posts.AnyAsync(p => p.AuthorId == memberId, ct)
        || await db.Comments.AnyAsync(c => c.AuthorId == memberId, ct)
        || await db.Reactions.AnyAsync(r => r.MemberId == memberId, ct)
        || await db.Dishes.AnyAsync(d => d.OwnerId == memberId, ct)
        || await db.DishVotes.AnyAsync(v => v.MemberId == memberId, ct)
        || await db.Memories.AnyAsync(m => m.CreatedById == memberId, ct)
        || await db.GuessGames.AnyAsync(g => g.CreatedById == memberId, ct)
        || await db.Guesses.AnyAsync(g => g.MemberId == memberId, ct)
        || await db.VoiceStories.AnyAsync(s => s.SpeakerId == memberId, ct)
        || await db.Messages.AnyAsync(m => m.AuthorId == memberId, ct)
        || await db.MessageReactions.AnyAsync(r => r.MemberId == memberId, ct)
        || await db.Events.AnyAsync(e => e.CreatedById == memberId, ct)
        || await db.Rsvps.AnyAsync(r => r.MemberId == memberId, ct)
        || await db.TrustEntries.AnyAsync(t => t.UsedByMemberId == memberId, ct)
        || await db.MarketItems.AnyAsync(i => i.OwnerId == memberId, ct)
        || await db.People.AnyAsync(p => p.MemberId == memberId, ct)
        || await db.TreeSuggestions.AnyAsync(s => s.MemberId == memberId, ct);

    public void RemoveSessions(Guid memberId) =>
        db.RefreshTokens.RemoveRange(db.RefreshTokens.Where(t => t.MemberId == memberId));

    public void ClearPendingNotifications(Guid memberId) =>
        db.Notifications.RemoveRange(db.Notifications
            .Where(n => n.Kind == Dafter.Domain.Notifications.NotificationKind.MemberPending && n.TargetId == memberId));
}
