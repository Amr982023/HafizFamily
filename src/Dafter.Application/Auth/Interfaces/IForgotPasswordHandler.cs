using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain;
using Dafter.Domain.Auth;
using Dafter.Domain.Members;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Auth.Interfaces;

public interface IForgotPasswordHandler
{
    Task<Result<string>> HandleAsync(ForgotPasswordRequest request, string? ip, CancellationToken ct);
}
