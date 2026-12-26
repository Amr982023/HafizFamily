using Dafter.Application.Calendar;
using Dafter.Domain.Calendar;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using Dafter.Application.Calendar.Interfaces;

namespace Dafter.Api.Controllers;

[Route("api/calendar")]
[Authorize]
public sealed class CalendarController(ICalendarReader reader, IEventWriteHandler write) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Month([FromQuery] int? year = null, [FromQuery] int? month = null,
        [FromQuery] int? day = null, [FromQuery] Guid? memberId = null, CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;
        return Ok(await reader.MonthAsync(MemberId, year ?? now.Year, month ?? now.Month, day, memberId, ct));
    }

    [HttpGet("upcoming")]
    public async Task<IActionResult> Upcoming(CancellationToken ct) => Ok(await reader.UpcomingAsync(MemberId, ct));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] EventRequest request, CancellationToken ct) =>
        CreatedFrom(await write.CreateAsync(MemberId, request.Title, request.StartsAt, request.Place, request.Kind, ct), "/api/calendar");

    [HttpPost("{id:guid}/rsvp")]
    public async Task<IActionResult> Rsvp(Guid id, [FromBody] RsvpRequest request, CancellationToken ct) =>
        FromResult(await write.RsvpAsync(MemberId, id, request.Answer, request.Headcount, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct) =>
        FromResult(await write.CancelAsync(MemberId, IsAdmin, id, ct));
}

public sealed record EventRequest(string Title, DateTimeOffset StartsAt, string? Place, EventKind Kind);
public sealed record RsvpRequest(RsvpAnswer Answer, int Headcount);
