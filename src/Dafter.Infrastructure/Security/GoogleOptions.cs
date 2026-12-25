namespace Dafter.Infrastructure.Security;

/// <summary>
/// The Google OAuth client this site signs in with. Only the client id is needed: the
/// frontend gets an ID token from Google Identity Services and the API checks that the
/// token was minted for this client. There is no server-side secret in this flow.
/// </summary>
public sealed class GoogleOptions
{
    public const string Section = "Google";
    public const string Scheme = "Google";

    public string ClientId { get; set; } = string.Empty;
}
