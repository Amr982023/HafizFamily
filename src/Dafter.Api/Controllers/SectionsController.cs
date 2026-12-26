using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using Dafter.Application.Sections.Interfaces;

namespace Dafter.Api.Controllers;

[Route("api/sections")]
[Authorize]
public sealed class SectionsController(ISectionsService sections) : ApiControllerBase
{
    /// <summary>The years a section holds, newest first, for the shared filter row.</summary>
    [HttpGet("{section}/years")]
    public async Task<IActionResult> Years(string section, CancellationToken ct) =>
        Ok(await sections.YearsAsync(section, ct));
}
