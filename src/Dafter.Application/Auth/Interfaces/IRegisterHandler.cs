using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain;
using Dafter.Domain.Auth;
using Dafter.Domain.Members;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Auth.Interfaces;

public interface IRegisterHandler
{
    Task<Result<RegisterResponse>> HandleAsync(RegisterRequest request, string? ip, CancellationToken ct);
}
