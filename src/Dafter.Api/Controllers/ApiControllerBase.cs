using System.Security.Claims;
using Dafter.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace Dafter.Api.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected Guid MemberId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;

    protected bool IsAdmin => User.IsInRole("Admin");

    protected IActionResult FromResult<T>(Result<T> result, int failureStatus = StatusCodes.Status400BadRequest) =>
        result.Match<IActionResult>(
            value => Ok(value),
            error => Problem(statusCode: failureStatus, title: error.Code, detail: error.Message));

    protected IActionResult CreatedFrom<T>(Result<T> result, string route) =>
        result.Match<IActionResult>(
            value => Created(route, value),
            error => Problem(statusCode: StatusCodes.Status400BadRequest, title: error.Code, detail: error.Message));
}
