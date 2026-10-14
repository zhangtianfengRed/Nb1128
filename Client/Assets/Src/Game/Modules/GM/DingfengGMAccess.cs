using System;
using System.Globalization;

/// <summary>Product-scoped convenience gate, not a server-side security boundary.</summary>
public static class DingfengGMAccess
{
    private static bool opening;
    public static bool IsProduct(string appId) => string.Equals(appId, AdBuildRuntimeConfig.DingfengAppId, StringComparison.Ordinal);
    public static bool IsCurrentProduct => IsProduct(AdBuildRuntimeConfig.GetWeChatAppId()) || IsProduct(AdBuildRuntimeConfig.GetAppId());
    public static bool CanOpen => !IsCurrentProduct || opening;

    public static string Password(DateTimeOffset now)
    {
        string value = "litbro-gm-v1|" + now.ToOffset(TimeSpan.FromHours(8)).ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        uint hash = 2166136261;
        foreach (char c in value) hash = unchecked((hash ^ c) * 16777619);
        return (hash % 100000000).ToString("D8", CultureInfo.InvariantCulture);
    }

    public static bool IsValid(string password, DateTimeOffset now)
    {
        if (password == null || password.Length != 8) return false;
        foreach (char c in password) if (c < '0' || c > '9') return false;
        return string.Equals(password, Password(now), StringComparison.Ordinal);
    }

    public static bool OpenWithPassword(string password, DateTimeOffset now)
    {
        if (!IsCurrentProduct || !IsValid(password, now)) return false;
        opening = true;
        try { PanelMgr.Instance.ShowPanel<GMPanel>(PanelId.GM); }
        finally { opening = false; }
        return true;
    }
}

/// <summary>Five completed taps in three unscaled seconds; invalid input breaks the sequence.</summary>
public sealed class DingfengGMTapSequence
{
    private int count;
    private double start;
    private double last;
    public void Reset() { count = 0; }
    public bool Tap(bool valid, double now)
    {
        if (!valid) { Reset(); return false; }
        if (count == 0 || now < last || now - start > 3.0) { count = 0; start = now; }
        last = now;
        if (++count < 5) return false;
        Reset();
        return true;
    }
}
