namespace CatalystPOS.Utilities;

public static class DateTimeFormatter
{
    public static string FormatTimeAgo(DateTimeOffset dateTime, bool shortFormat = false)
    {
        var timeSpan = DateTimeOffset.UtcNow - dateTime;
        
        if (shortFormat)
        {
            if (timeSpan.TotalMinutes < 1) return "Just now";
            if (timeSpan.TotalMinutes < 60) return $"{(int)timeSpan.TotalMinutes}m ago";
            if (timeSpan.TotalHours < 24) return $"{(int)timeSpan.TotalHours}h ago";
            if (timeSpan.TotalDays < 7) return $"{(int)timeSpan.TotalDays}d ago";
            return dateTime.ToString("MMM d");
        }
        else
        {
            if (timeSpan.TotalMinutes < 1) return "just now";
            if (timeSpan.TotalMinutes < 60) return $"{(int)timeSpan.TotalMinutes} min ago";
            if (timeSpan.TotalHours < 24) return $"{(int)timeSpan.TotalHours} hour{(timeSpan.TotalHours >= 2 ? "s" : "")} ago";
            if (timeSpan.TotalDays < 7) return $"{(int)timeSpan.TotalDays} day{(timeSpan.TotalDays >= 2 ? "s" : "")} ago";
            return dateTime.ToString("MMM d, yyyy h:mm tt");
        }
    }

    public static string FormatTimestamp(DateTimeOffset dateTime, bool includeDate = true)
    {
        var now = DateTimeOffset.UtcNow;
        var localTime = dateTime.ToLocalTime();
        var localNow = now.ToLocalTime();
        
        var timeStr = localTime.ToString("h:mm tt");
        
        if (!includeDate)
        {
            return timeStr;
        }
        
        if (localTime.Date == localNow.Date)
        {
            return "Today at " + timeStr;
        }
        else if (localTime.Date == localNow.Date.AddDays(-1))
        {
            return "Yesterday at " + timeStr;
        }
        else
        {
            return localTime.ToString("MMM d") + " at " + timeStr;
        }
    }

    public static string FormatRelativeTime(DateTimeOffset dateTime)
    {
        var now = DateTimeOffset.UtcNow;
        var localTime = dateTime.ToLocalTime();
        var localNow = now.ToLocalTime();
        
        var timeStr = localTime.ToString("h:mmtt").ToLower();
        
        if (localTime.Date == localNow.Date)
        {
            return timeStr + " Today";
        }
        else if (localTime.Date == localNow.Date.AddDays(-1))
        {
            return timeStr + " Yesterday";
        }
        else
        {
            return timeStr + " " + localTime.ToString("MMM d");
        }
    }
}

