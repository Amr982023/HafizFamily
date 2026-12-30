using Dafter.Application.Abstractions;
using Microsoft.Extensions.Options;

namespace Dafter.Infrastructure.Videos;

/// <summary>
/// The videos on disk: one file per id, the extension carrying the type. The upload is kept as it
/// arrived, because re-encoding a video needs a tool this application does not have, and the browser
/// plays mp4 and webm as they come out of a phone.
/// </summary>
public sealed class FileVideoStore(IOptions<VideoOptions> options) : IVideoStore
{
    private static readonly Dictionary<string, string> ByType = new(StringComparer.OrdinalIgnoreCase)
    {
        ["video/mp4"] = ".mp4",
        ["video/webm"] = ".webm",
        ["video/quicktime"] = ".mov",
        ["video/x-m4v"] = ".m4v"
    };

    private readonly VideoOptions _options = options.Value;

    public async Task<StoredVideo> SaveAsync(Guid ownerId, Stream source, string contentType, CancellationToken cancellationToken = default)
    {
        if (!ByType.TryGetValue(contentType ?? string.Empty, out var extension))
            throw new InvalidDataException("unsupported_video_type");

        var folder = Folder();
        System.IO.Directory.CreateDirectory(folder);

        var id = Guid.NewGuid();
        var path = Path.Combine(folder, $"{id:N}{extension}");

        long written = 0;
        var tooLarge = false;
        try
        {
            await using var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
            var buffer = new byte[81920];
            int read;
            while ((read = await source.ReadAsync(buffer, cancellationToken)) > 0)
            {
                written += read;
                // The ceiling is checked here as well as at the door, so a stream that lies about
                // its length cannot fill the disk.
                if (written > _options.MaxBytes)
                {
                    tooLarge = true;
                    break;
                }
                await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            }
        }
        catch
        {
            Delete(path);
            throw;
        }

        if (tooLarge)
        {
            Delete(path);
            throw new InvalidDataException("video_too_large");
        }

        if (written == 0)
        {
            Delete(path);
            throw new InvalidDataException("empty_file");
        }

        return new StoredVideo(id, written, contentType!);
    }

    public Task<VideoFile?> OpenAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var folder = Folder();
        foreach (var (type, extension) in ByType)
        {
            var file = new FileInfo(Path.Combine(folder, $"{id:N}{extension}"));
            if (file.Exists) return Task.FromResult<VideoFile?>(new VideoFile(file.FullName, type, file.Length, file.LastWriteTimeUtc));
        }
        return Task.FromResult<VideoFile?>(null);
    }

    private static void Delete(string path)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch (IOException)
        {
            // A file that cannot be removed now is an orphan on disk, not a reason to fail the upload.
        }
    }

    /// <summary>A relative folder is read from the application's own directory, which the published
    /// output never contains, so a deploy cannot delete videos it does not ship.</summary>
    private string Folder() =>
        Path.IsPathRooted(_options.Folder)
            ? _options.Folder
            : Path.Combine(AppContext.BaseDirectory, _options.Folder);
}
