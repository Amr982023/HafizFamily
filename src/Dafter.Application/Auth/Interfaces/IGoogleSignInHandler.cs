using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain;
using Dafter.Domain.Auth;
using Dafter.Domain.Members;

namespace Dafter.Application.Auth.Interfaces;

public interface IGoogleSignInHandler
{
    Task<Result<GoogleSignInOutcome>> HandleAsync(GoogleSignInRequest request, CancellationToken ct);
}
