using System;
using System.Globalization;

namespace AgentProfiles.Windows;

public static class Format
{
    /// <summary>"85% left", or "15% used" when Settings says so.</summary>
    public static string Share(double? left, bool showUsed) =>
        left is not { } value ? "—"
        : showUsed ? L10n.Tr("{0}% used", Math.Round(100 - value))
        : L10n.Tr("{0}% left", Math.Round(value));

    /// <summary>The compact form for tabs and the tray icon: "85%".</summary>
    public static string Percent(double? left) => left is { } value ? $"{Math.Round(value)}%" : "—";

    public static string? Reset(DateTimeOffset? at)
    {
        if (at is not { } date) return null;
        var left = date - DateTimeOffset.Now;
        if (left <= TimeSpan.Zero) return L10n.Tr("Resets now");
        return L10n.Tr("Resets in {0}", Duration(left));
    }

    public static string Duration(TimeSpan span)
    {
        if (span.TotalDays >= 1) return L10n.Tr("{0}d {1}h", (int)span.TotalDays, span.Hours);
        if (span.TotalHours >= 1) return L10n.Tr("{0}h {1}m", (int)span.TotalHours, span.Minutes);
        return L10n.Tr("{0}m", Math.Max(1, (int)Math.Ceiling(span.TotalMinutes)));
    }

    public static string Updated(DateTimeOffset? at)
    {
        if (at is not { } date) return "";
        var age = DateTimeOffset.Now - date;
        return age < TimeSpan.FromMinutes(1) ? L10n.Tr("Updated just now") : L10n.Tr("Updated {0} ago", Duration(age));
    }

    public static string Dollars(double value) => value.ToString("$0.00", CultureInfo.InvariantCulture);

    public static string Tokens(long tokens) => tokens switch
    {
        >= 1_000_000 => L10n.Tr("{0:0.0}M tokens", tokens / 1_000_000.0),
        >= 1_000 => L10n.Tr("{0:0.0}K tokens", tokens / 1_000.0),
        _ => L10n.Tr("{0} tokens", tokens),
    };
}
