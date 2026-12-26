using Dafter.Application.Abstractions;
using Dafter.Application.Auth;
using Dafter.Application.Common;
using Dafter.Domain;
using Dafter.Domain.Members;
using Dafter.Domain.Notifications;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Admin;

public sealed record PendingMemberDto(Guid Id, string FullName, string Email, DateTimeOffset CreatedAt, bool EmailVerified);

public sealed record ActiveMemberDto(Guid Id, string FullName, string Email, string Role, DateTimeOffset CreatedAt,
    DateTimeOffset? ActivatedAt);

/// <summary>What the admin dashboard reads: who is waiting at the door, and who is already in.</summary>
public sealed class AdminMembersReader(IAppDbContext db)
{
    /// <summary>Waiting means never let in. Someone who was activated and later stopped is not a request.</summary>
    public async Task<IReadOnlyList<PendingMemberDto>> PendingAsync(CancellationToken ct) =>
        await db.Members.Where(m => m.Status == MemberStatus.Inactive && m.ActivatedAt == null)
            .OrderBy(m => m.CreatedAt)
            .Select(m => new PendingMemberDto(m.Id, m.FullName, m.Email, m.CreatedAt, m.EmailVerifiedAt != null))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ActiveMemberDto>> ActiveAsync(CancellationToken ct) =>
        await db.Members.Where(m => m.Status == MemberStatus.Active)
            .OrderBy(m => m.ActivatedAt ?? m.CreatedAt)
            .Select(m => new ActiveMemberDto(m.Id, m.FullName, m.Email,
                m.Role == MemberRole.Admin ? "Admin" : "Member", m.CreatedAt, m.ActivatedAt))
            .ToListAsync(ct);
}

/// <summary>Whether the request was deleted outright or only stopped.</summary>
public sealed record RemovalResult(bool Removed, bool Deactivated);

/// <summary>
/// Taking a request off the list. A member who wrote nothing is deleted with their session rows; a
/// member who has content is only stopped, because their posts must keep their author.
/// </summary>
public sealed class RemoveMemberHandler(IAppDbContext db)
{
    public async Task<Result<RemovalResult>> HandleAsync(Guid memberId, CancellationToken ct)
    {
        var member = await db.Members.FirstOrDefaultAsync(m => m.Id == memberId, ct);
        if (member is null) return Result<RemovalResult>.Fail("member.not_found", "مفيش عضو بالرقم ده.");
        if (member.Role == MemberRole.Admin)
            return Result<RemovalResult>.Fail("member.admin_immutable", "حساب الأدمن مش بيتشال.");

        await ClearPendingNotificationsAsync(db, memberId, ct);

        if (await HasContentAsync(db, memberId, ct))
        {
            member.Deactivate();
            await db.SaveChangesAsync(ct);
            return Result<RemovalResult>.Ok(new RemovalResult(false, true));
        }

        // Nothing of theirs to keep. Sessions and notifications are not content, so they go with them.
        db.RefreshTokens.RemoveRange(db.RefreshTokens.Where(t => t.MemberId == memberId));
        db.Notifications.RemoveRange(db.Notifications.Where(n => n.MemberId == memberId));
        db.Members.Remove(member);
        await db.SaveChangesAsync(ct);
        return Result<RemovalResult>.Ok(new RemovalResult(true, false));
    }

    public static async Task<bool> HasContentAsync(IAppDbContext db, Guid memberId, CancellationToken ct) =>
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

    /// <summary>The bell entry that said «مستني تفعيل» has no meaning once they are handled.
    /// The rows are staged for removal; the caller saves.</summary>
    public static async Task ClearPendingNotificationsAsync(IAppDbContext db, Guid memberId, CancellationToken ct)
    {
        var rows = await db.Notifications
            .Where(n => n.Kind == NotificationKind.MemberPending && n.TargetId == memberId)
            .ToListAsync(ct);
        if (rows.Count > 0) db.Notifications.RemoveRange(rows);
    }
}

/// <summary>Stopping an active member. The admin account cannot be stopped, and the domain says so.</summary>
public sealed class DeactivateMemberHandler(IAppDbContext db, ICacheService cache)
{
    public async Task<Result<bool>> HandleAsync(Guid memberId, CancellationToken ct)
    {
        var member = await db.Members.FirstOrDefaultAsync(m => m.Id == memberId, ct);
        if (member is null) return Result<bool>.Fail("member.not_found", "مفيش عضو بالرقم ده.");

        try
        {
            member.Deactivate();
        }
        catch (DomainException ex)
        {
            return Result<bool>.Fail(ex.Code, ex.Message);
        }

        await RemoveMemberHandler.ClearPendingNotificationsAsync(db, memberId, ct);
        await db.SaveChangesAsync(ct);
        await cache.RemoveAsync(CacheKeys.MemberProfile(member.Id), ct);
        return Result<bool>.Ok(true);
    }
}
