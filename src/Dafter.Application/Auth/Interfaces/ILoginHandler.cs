using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain;
using Dafter.Domain.Auth;
using Dafter.Domain.Members;

namespace Dafter.Application.Auth.Interfaces;

public interface ILoginHandler
{
    Task<Result<AuthResponse>> HandleAsync(LoginRequest request, CancellationToken ct);
}
