using Dafter.Application.Book;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Dafter.Api.Controllers;

[Route("api/book")]
[Authorize]
[EnableRateLimiting("write")]
public sealed class BookController(BookAssembler assembler) : ApiControllerBase
{
    [HttpGet("{year:int}/summary")]
    public async Task<IActionResult> Summary(int year, CancellationToken ct) => Ok(await assembler.SummaryAsync(year, ct));

    [HttpGet("{year:int}.pdf")]
    public async Task<IActionResult> Pdf(int year, CancellationToken ct)
    {
        if (year < 1965 || year > DateTimeOffset.UtcNow.Year + 1) return BadRequest(new { error = "bad_year" });
        var bytes = await assembler.ExportAsync(year, ct);
        return File(bytes, "application/pdf", $"dafter-{year}.pdf");
    }
}
