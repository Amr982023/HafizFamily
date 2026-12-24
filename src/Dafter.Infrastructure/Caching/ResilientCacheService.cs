using System.Collections.Concurrent;
using System.Text.Json;
using Dafter.Application.Abstractions;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;

namespace Dafter.Infrastructure.Caching;

/// <summary>
/// Cache in front of the hot reads, with the database as the only source of truth.
/// A dead cache, a broken payload or a miss all fall straight through to the factory;
/// nothing here is allowed to surface as an error, and nothing is cached that came back null.
/// </summary>
public sealed class ResilientCacheService(IDistributedCache cache, ILogger<ResilientCacheService> logger) : ICacheService
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> Locks = new();
    private static readonly TimeSpan DefaultTtl = TimeSpan.FromMinutes(5);

    public async Task<T?> GetOrCreateAsync<T>(string key, Func<CancellationToken, Task<T?>> factory,
        TimeSpan? ttl = null, CancellationToken cancellationToken = default) where T : class
    {
        var cached = await TryReadAsync<T>(key, cancellationToken);
        if (cached is not null) return cached;

        var gate = Locks.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken);
        try
        {
            cached = await TryReadAsync<T>(key, cancellationToken);
            if (cached is not null) return cached;

            var value = await factory(cancellationToken);
            if (value is not null) await TryWriteAsync(key, value, ttl ?? DefaultTtl, cancellationToken);
            return value;
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            await cache.RemoveAsync(key, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Cache remove failed for {Key}; the database stays authoritative.", key);
        }
    }

    private async Task<T?> TryReadAsync<T>(string key, CancellationToken cancellationToken) where T : class
    {
        try
        {
            var payload = await cache.GetStringAsync(key, cancellationToken);
            return string.IsNullOrEmpty(payload) ? null : JsonSerializer.Deserialize<T>(payload);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Cache read failed for {Key}; falling through to the database.", key);
            return null;
        }
    }

    private async Task TryWriteAsync<T>(string key, T value, TimeSpan ttl, CancellationToken cancellationToken) where T : class
    {
        try
        {
            await cache.SetStringAsync(key, JsonSerializer.Serialize(value), new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = ttl
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Cache write failed for {Key}; the response is still served.", key);
        }
    }
}
