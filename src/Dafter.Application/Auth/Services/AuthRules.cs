using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain;
using Dafter.Domain.Auth;
using Dafter.Domain.Members;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Auth;

internal static class AuthRules
{
    public const int MinPasswordLength = 8;
    public static readonly TimeSpan OtpLifetime = TimeSpan.FromMinutes(10);

    public static Error? ValidateEmail(string email) =>
        string.IsNullOrWhiteSpace(email) || !email.Contains('@') || email.Length > 254
            ? Error.Of("auth.invalid_email", "Enter a valid email address.")
            : null;

    public static Error? ValidatePassword(string password) =>
        string.IsNullOrWhiteSpace(password) || password.Length < MinPasswordLength
            ? Error.Of("auth.weak_password", $"The password must be at least {MinPasswordLength} characters.")
            : null;

    public static string Normalize(string email) => email.Trim().ToLowerInvariant();

    public static MemberProfile ToProfile(Member m) =>
        new(m.Id, m.FullName, m.Email, m.Phone, m.Role, m.Status, m.IsEmailVerified, m.CreatedAt);
}
