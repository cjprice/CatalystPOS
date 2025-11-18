namespace CatalystPOS.Utilities;

public static class CacheKeyHelper
{
    public static string GetVersionKey(string entityType)
    {
        return $"{entityType}:version";
    }

    public static string GetCacheKey(string entityType, string version, params object[] parameters)
    {
        var paramString = parameters.Length > 0 
            ? ":" + string.Join(":", parameters.Select(p => p?.ToString() ?? "null"))
            : "";
        return $"{entityType}:v{version}{paramString}";
    }

    public static string GetEmployeeCacheKey(string entityType, long employeeId, string? suffix = null)
    {
        var suffixPart = suffix != null ? $":{suffix}" : "";
        return $"{entityType}:employee:{employeeId}{suffixPart}";
    }
}

