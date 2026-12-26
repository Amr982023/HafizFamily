using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain;
using Dafter.Domain.Auth;
using Dafter.Domain.Members;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Auth.Interfaces;

public interface IRefreshHandler
{
    Task<Result<AuthResponse>> HandleAsync(string refreshToken, CancellationToken ct);
}
