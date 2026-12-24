using Dafter.Infrastructure.Caching;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging.Abstractions;

namespace Dafter.UnitTests;

public sealed class ResilientCacheTests
{
    private sealed record Payload(string Value);

    private static ResilientCacheService Create(FakeDistributedCache cache) =>
        new(cache, NullLogger<ResilientCacheService>.Instance);

    [Fact]
    public async Task A_dead_cache_falls_through_to_the_database()
    {
        var cache = new FakeDistributedCache { FailReads = true, FailWrites = true };
        var service = Create(cache);
        var calls = 0;

        var value = await service.GetOrCreateAsync("k", _ => { calls++; return Task.FromResult<Payload?>(new Payload("db")); });

        Assert.Equal("db", value!.Value);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task A_miss_reads_the_database_then_the_hit_is_served_from_cache()
    {
        var cache = new FakeDistributedCache();
        var service = Create(cache);
        var calls = 0;

        await service.GetOrCreateAsync("k", _ => { calls++; return Task.FromResult<Payload?>(new Payload("db")); });
        var second = await service.GetOrCreateAsync("k", _ => { calls++; return Task.FromResult<Payload?>(new Payload("db")); });

        Assert.Equal(1, calls);
        Assert.Equal("db", second!.Value);
    }

    [Fact]
    public async Task A_null_result_is_never_cached()
    {
        var cache = new FakeDistributedCache();
        var service = Create(cache);
        var calls = 0;

        await service.GetOrCreateAsync<Payload>("missing", _ => { calls++; return Task.FromResult<Payload?>(null); });
        await service.GetOrCreateAsync<Payload>("missing", _ => { calls++; return Task.FromResult<Payload?>(null); });

        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task A_corrupt_payload_is_treated_as_a_miss()
    {
        var cache = new FakeDistributedCache();
        await cache.SetAsync("k", System.Text.Encoding.UTF8.GetBytes("{not json"), new DistributedCacheEntryOptions());
        var service = Create(cache);

        var value = await service.GetOrCreateAsync("k", _ => Task.FromResult<Payload?>(new Payload("db")));
        Assert.Equal("db", value!.Value);
    }
}
