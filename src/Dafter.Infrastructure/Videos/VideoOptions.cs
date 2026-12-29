namespace Dafter.Infrastructure.Videos;

/// <summary>
/// Where videos live. They are far too big for the image database, so they sit on the server's own
/// disk: a folder beside the application, kept out of the published output.
/// </summary>
public sealed class VideoOptions
{
    public const string Section = "Video";

    /// <summary>Relative paths sit beside the application; an absolute path is used as it is.</summary>
    public string Folder { get; set; } = "App_Data/videos";

    /// <summary>The largest upload accepted, in bytes. IIS has its own ceiling above this one.</summary>
    public long MaxBytes { get; set; } = 100L * 1024 * 1024;

    /// <summary>How long the pass a player uses to fetch one video stays good.</summary>
    public int TicketMinutes { get; set; } = 120;
}
