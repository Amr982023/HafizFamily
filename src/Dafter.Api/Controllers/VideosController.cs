using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

using Dafter.Application.Abstractions;
using Dafter.Application.Videos.Interfaces;
using Dafter.Infrastructure.Videos;

namespace Dafter.Api.Controllers;

[ApiController]
[Route("api/videos")]
public sealed class VideosController(IVideoService videos, IVideoTicket tickets, IClock clock, IOptions<VideoOptions> options)
    : ControllerBase
{
    private static readonly string[] Allowed = ["video/mp4", "video/webm", "video/quicktime", "video/x-m4v"];

    /// <summary>
    /// A video arrives whole and is kept as it arrived. The ceiling is a configuration value because
    /// the server that hosts this has its own limit above it, and both have to allow the same file.
    /// </summary>
    [HttpPost]
    [Authorize]
    [RequestSizeLimit(104_857_600)]
    public async Task<IActionResult> Upload(IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0) return BadRequest(new { error = "empty_file" });
        if (file.Length > options.Value.MaxBytes) return BadRequest(new { error = "video_too_large" });
        if (!Allowed.Contains(file.ContentType, StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { error = "unsupported_type" });
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var ownerId)) return Unauthorized();

        try
        {
            await using var stream = file.OpenReadStream();
            var stored = await videos.UploadAsync(ownerId, stream, file.ContentType, ct);
            return Created($"/api/videos/{stored.Id}", new { id = stored.Id, stored.Bytes });
        }
        catch (InvalidDataException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// The address the player should use. A player cannot send the login header, so it carries a
    /// short-lived pass in the address instead; the pass names this one video and expires on its own.
    /// </summary>
    [HttpGet("{id:guid}/ticket")]
    [Authorize]
    public IActionResult Ticket(Guid id)
    {
        var expiresAt = clock.UtcNow.AddMinutes(options.Value.TicketMinutes);
        var pass = tickets.Create(id, expiresAt);
        return Ok(new { url = $"/api/videos/{id}?t={Uri.EscapeDataString(pass)}", expiresAt });
    }

    /// <summary>
    /// The video itself, checked against the pass rather than the login header. Range requests are
    /// on, so a phone starts playing without downloading the whole file and seeking works.
    /// </summary>
    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> Play(Guid id, [FromQuery] string? t, CancellationToken ct)
    {
        if (!tickets.Matches(id, t, clock.UtcNow)) return Unauthorized();

        var file = await videos.OpenAsync(id, ct);
        if (file is null) return NotFound();

        Response.Headers.CacheControl = "private, max-age=3600";
        return PhysicalFile(file.Path, file.ContentType, enableRangeProcessing: true);
    }
}
