using CatalystPOS.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace CatalystPOS.Services;

public class SettingsService
{
    private readonly AppDbContext _db;
    private readonly IMemoryCache _cache;

    public SettingsService(AppDbContext db, IMemoryCache cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<string?> GetValueAsync(string key)
    {
        var cacheKey = $"setting:{key}";
        if (_cache.TryGetValue(cacheKey, out string? cachedValue))
        {
            return cachedValue;
        }

        var setting = await _db.Settings
            .FirstOrDefaultAsync(s => s.Key == key);
        var value = setting?.Value;
        
        _cache.Set(cacheKey, value, TimeSpan.FromMinutes(5));
        return value;
    }

    public async Task<int> GetIntValueAsync(string key, int defaultValue = 0)
    {
        var value = await GetValueAsync(key);
        if (int.TryParse(value, out var intValue))
        {
            return intValue;
        }
        return defaultValue;
    }

    public async Task SetValueAsync(string key, string value)
    {
        var setting = await _db.Settings
            .FirstOrDefaultAsync(s => s.Key == key);

        if (setting == null)
        {
            setting = new Setting
            {
                Key = key,
                Value = value,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            _db.Settings.Add(setting);
        }
        else
        {
            setting.Value = value;
            setting.UpdatedAt = DateTimeOffset.UtcNow;
        }

        await _db.SaveChangesAsync();
        
        _cache.Remove($"setting:{key}");
        _cache.Remove("settings:all");
    }

    public async Task SetIntValueAsync(string key, int value)
    {
        await SetValueAsync(key, value.ToString());
    }

    public async Task<Dictionary<string, string>> GetAllAsync()
    {
        const string cacheKey = "settings:all";
        if (_cache.TryGetValue(cacheKey, out Dictionary<string, string>? cachedSettings))
        {
            return cachedSettings!;
        }

        var settings = await _db.Settings.ToListAsync();
        var result = settings.ToDictionary(s => s.Key, s => s.Value);
        
        _cache.Set(cacheKey, result, TimeSpan.FromMinutes(5));
        return result;
    }
}

