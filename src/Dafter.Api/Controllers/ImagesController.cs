using System.Security.Claims;
using Dafter.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dafter.Api.Controllers;

[ApiController]
[Route("api/images")]
[Authorize]
public sealed class ImagesController(IImageProcessor processor, IImageStore store) : ControllerBase
{
    private const long MaxBytes = 15 * 1024 * 1024;
    private static readonly string[] Allowed = ["image/jpeg", "image/png", "image/webp", "image/heic", "image/heif"];

    [HttpPost]
    [RequestSizeLimit(MaxBytes)]
    public async Task<IActionResult> Upload(IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0) return BadRequest(new { error = "empty_file" });
        if (file.Length > MaxBytes) return BadRequest(new { error = "file_too_large" });
        if (!Allowed.Contains(file.ContentType, StringComparer.OrdinalIgnoreCase)) return BadRequest(new { error = "unsupported_type" });
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var ownerId)) return Unauthorized();

        await using var stream = file.OpenReadStream();
        var processed = await processor.ProcessAsync(stream, ct);
        var id = await store.SaveAsync(ownerId, processed, ct);

        return Created($"/api/images/{id}", new { id, processed.Width, processed.Height });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, [FromQuery] bool thumb = false, CancellationToken ct = default)
    {
        var image = await store.ReadAsync(id, thumb, ct);
        if (image is null) return NotFound();
        Response.Headers.CacheControl = "private, max-age=31536000, immutable";
        return File(image.Bytes, image.ContentType);
    }
}
