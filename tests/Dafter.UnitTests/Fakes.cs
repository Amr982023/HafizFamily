using Microsoft.Extensions.Caching.Distributed;

namespace Dafter.UnitTests;

/// <summary>An in-memory distributed cache that can be told to fail on demand.</summary>
public sealed class FakeDistributedCache : IDistributedCache
{
    private readonly Dictionary<string, byte[]> _store = new();

    public bool FailReads { get; set; }
    public bool FailWrites { get; set; }

    public byte[]? Get(string key) => _store.GetValueOrDefault(key);

    public Task<byte[]?> GetAsync(string key, CancellationToken token = default) =>
        FailReads ? throw new InvalidOperationException("cache is down") : Task.FromResult(Get(key));

    public void Set(string key, byte[] value, DistributedCacheEntryOptions options) => _store[key] = value;

    public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
    {
        if (FailWrites) throw new InvalidOperationException("cache is down");
        Set(key, value, options);
        return Task.CompletedTask;
    }

    public void Refresh(string key) { }

    public Task RefreshAsync(string key, CancellationToken token = default) => Task.CompletedTask;

    public void Remove(string key) => _store.Remove(key);

    public Task RemoveAsync(string key, CancellationToken token = default)
    {
        Remove(key);
        return Task.CompletedTask;
    }
}

/// <summary>A cache that never stores anything: services that only invalidate it do not care.</summary>
public sealed class NoCache : Dafter.Application.Abstractions.ICacheService
{
    public Task<T?> GetOrCreateAsync<T>(string key, Func<CancellationToken, Task<T?>> factory,
        TimeSpan? ttl = null, CancellationToken cancellationToken = default) where T : class =>
        factory(cancellationToken);

    public Task RemoveAsync(string key, CancellationToken ct) => Task.CompletedTask;
}
