using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Memories;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Memories.Interfaces;

namespace Dafter.Application.Memories;

public sealed class AddVoiceStoryHandler(IAppDbContext db, IClock clock) : IAddVoiceStoryHandler
{
    public async Task<Result<Guid>> HandleAsync(Guid speakerId, string weekKey, string title, Guid audioId, int durationSeconds, CancellationToken ct)
    {
        if (durationSeconds <= 0 || durationSeconds > 900) return Result<Guid>.Fail("story.bad_duration", "التسجيل لازم يكون أقل من ١٥ دقيقة.");
        if (await db.VoiceStories.AnyAsync(s => s.WeekKey == weekKey, ct))
            return Result<Guid>.Fail("story.exists", "في حكاية للأسبوع ده بالفعل.");

        var story = new VoiceStory(Guid.NewGuid(), weekKey, title, speakerId, audioId, durationSeconds, clock.UtcNow);
        db.VoiceStories.Add(story);
        await db.SaveChangesAsync(ct);
        return Result<Guid>.Ok(story.Id);
    }
}
