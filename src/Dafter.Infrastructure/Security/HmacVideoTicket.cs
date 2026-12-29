using System.Security.Cryptography;
using System.Text;
using Dafter.Application.Abstractions;
using Dafter.Application.Videos.Interfaces;
using Microsoft.Extensions.Options;

namespace Dafter.Infrastructure.Security;

/// <summary>
/// The pass a player carries in the address of one video. It names the video and an expiry and is
/// signed with the login signing key, so it cannot be edited into another video and it stops working
/// on its own. A player cannot send the login header, and this is the smallest thing that lets it
/// fetch a video without making the video public.
/// </summary>
public sealed class HmacVideoTicket(IOptions<JwtOptions> options, IClock clock) : IVideoTicket
{
    private readonly byte[] _key = Encoding.UTF8.GetBytes(
        string.IsNullOrWhiteSpace(options.Value.SigningKey) ? new string('x', 64) : options.Value.SigningKey);

    public string Create(Guid videoId, DateTimeOffset expiresAt)
    {
        var stamp = expiresAt.ToUnixTimeSeconds();
        return $"{stamp}.{Sign(videoId, stamp)}";
    }

    public bool Matches(Guid videoId, string? ticket, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(ticket)) return false;

        var parts = ticket.Split('.', 2);
        if (parts.Length != 2 || !long.TryParse(parts[0], out var stamp)) return false;
        if (DateTimeOffset.FromUnixTimeSeconds(stamp) <= now) return false;

        var expected = Encoding.UTF8.GetBytes(Sign(videoId, stamp));
        var given = Encoding.UTF8.GetBytes(parts[1]);
        return expected.Length == given.Length && CryptographicOperations.FixedTimeEquals(expected, given);
    }

    private string Sign(Guid videoId, long stamp)
    {
        var payload = Encoding.UTF8.GetBytes($"{videoId:N}.{stamp}");
        return Convert.ToBase64String(HMACSHA256.HashData(_key, payload))
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }
}
