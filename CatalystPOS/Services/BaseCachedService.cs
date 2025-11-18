using Microsoft.Extensions.Caching.Memory;

namespace CatalystPOS.Services;

public abstract class BaseCachedService
{
    protected readonly IMemoryCache _cache;

    protected BaseCachedService(IMemoryCache cache)
    {
        _cache = cache;
    }

    protected void InvalidateVersionCache(string cacheKey)
    {
        _cache.Set(cacheKey, DateTimeOffset.UtcNow.Ticks);
    }

    protected long GetOrCreateVersion(string versionKey)
    {
        return _cache.GetOrCreate(versionKey, _ => DateTimeOffset.UtcNow.Ticks);
    }
}

