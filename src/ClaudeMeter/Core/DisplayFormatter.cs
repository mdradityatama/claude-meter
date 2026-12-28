using System.Globalization;

namespace ClaudeMeter.Core;

public enum UsageLevel
{
    Unknown,
    Green,
    Yellow,
    Red,
    Error,
}

internal sealed record IconFace(string Text, UsageLevel Level);

/// <summary>One account as the runtime sees it; formatted into rows by <see cref="DisplayFormatter"/>.</summary>
internal sealed record AccountView(
    AccountKey Key, string Email, string? Plan, bool IsActive, bool IsSaved, UsageState Usage, LoginInfo Login,
    SwitchStage? Switching, bool SwitchedHere, string? CaptureWarning, DateTimeOffset? LoginExpiresAt);

internal enum RowAction
{
    Active,
    Switch,
    Switching,
    LoginExpired,
}

/// <param name="Countdown">Time left until the reset; the panel shows this or <paramref name="ResetDate"/>.</param>
/// <param name="Inferred">The window reset after the data was fetched: shown as ≈0%.</param>
/// <param name="Pace">Where <paramref name="Fraction"/> would be now with an even spend until the reset; null if unknown.</param>
internal sealed record BarModel(
    string Label, string Percent, string Countdown, string ResetDate, double Fraction, UsageLevel Level, bool Inferred, double? Pace);

internal sealed record AccountRowModel(
    AccountKey Key, string Email, string? Plan, bool IsActive, RowAction Action,
    BarModel FiveHour, BarModel SevenDay, string Status, Tone StatusTone, string Login, Tone LoginTone);

internal sealed record SettingsRowModel(AccountKey Key, string Email, string Sub, Tone SubTone, bool IsActive);

/// <summary>Turns usage and account state into the tray icon face and the panel's row models.</summary>
internal static class DisplayFormatter
{
    private const string Unknown = "—";

    /// <summary>Usage may run this many points ahead of the pace before it counts as fast.</summary>
    private const int PaceMargin = 10;

    private static readonly TimeSpan FiveHours = TimeSpan.FromHours(5);
    private static readonly TimeSpan SevenDays = TimeSpan.FromDays(7);

    /// <summary>Based on the displayed (rounded) percentage so number and color always agree.</summary>
    public static UsageLevel LevelFor(int percent) =>
        percent >= 80 ? UsageLevel.Red
        : percent >= 50 ? UsageLevel.Yellow
        : UsageLevel.Green;

    /// <summary>
    /// With a known <paramref name="pace"/> the level tells how fast the allowance goes: red at the limit, yellow
    /// when usage runs more than <see cref="PaceMargin"/> points ahead of the pace, else green. The fixed margin
    /// also keeps the first minutes of a window quiet. Without a pace the number alone decides.
    /// </summary>
    public static UsageLevel LevelFor(int percent, double? pace) =>
        percent >= 100 ? UsageLevel.Red
        : pace is not double even ? LevelFor(percent)
        : percent > even * 100 + PaceMargin ? UsageLevel.Yellow
        : UsageLevel.Green;

    /// <summary>
    /// The share of the window that has passed (0–1): where usage would be now if the allowance were spent evenly
    /// until the reset. Null without a reset time.
    /// </summary>
    public static double? Pace(DateTimeOffset? resetsAt, TimeSpan window, DateTimeOffset now) =>
        resetsAt is { } at ? Math.Clamp(1 - (at - now) / window, 0, 1) : null;

    /// <summary>The 5-hour usage of the active account, colored like its bar in the panel.</summary>
    public static IconFace Icon(UsageState state, DateTimeOffset now)
    {
        if (state.Status is UsageStatus.TokenExpired or UsageStatus.NoCredentials
            || (state.Status == UsageStatus.Error && state.Snapshot is null))
            return new IconFace("!", UsageLevel.Error);

        var window = state.Snapshot?.FiveHour;
        if (Round(window?.Utilization) is not int percent)
            return new IconFace(Unknown, UsageLevel.Unknown);

        return percent >= 100
            ? new IconFace("F", UsageLevel.Red)
            : new IconFace(percent.ToString(CultureInfo.InvariantCulture), LevelFor(percent, Pace(window!.ResetsAt, FiveHours, now)));
    }

    /// <param name="culture">Gives the month names of reset dates.</param>
    public static AccountRowModel AccountRow(AccountView view, TimeZoneInfo zone, DateTimeOffset now, CultureInfo culture)
    {
        var usage = view.Usage;
        var action = view.Switching is not null ? RowAction.Switching
            : view.IsActive ? RowAction.Active
            : view.Login.Expired ? RowAction.LoginExpired
            : RowAction.Switch;

        var (status, tone) = view switch
        {
            { Switching: SwitchStage.WaitingForLock } => ("Waiting for Claude Code's lock…", Tone.Muted),
            { Switching: not null } => ("Switching…", Tone.Muted),
            { Login.Expired: true } => ("Run /login in Claude Code with this account", Tone.Critical),
            { CaptureWarning: { } warning } => (warning, Tone.Caution),
            _ => UsageStatusLine(view, zone, now),
        };

        return new AccountRowModel(
            view.Key, view.Email, PlanBadge(view.Plan), view.IsActive, action,
            Bar("5h", usage.Snapshot?.FiveHour, FiveHours, usage.LastUpdated, zone, now, culture),
            Bar("7d", usage.Snapshot?.SevenDay, SevenDays, usage.LastUpdated, zone, now, culture),
            status, tone,
            view.Login.Expired ? "" : view.Login.Text, view.Login.Tone);
    }

    public static SettingsRowModel SettingsRow(AccountView view, TimeZoneInfo zone, DateTimeOffset now)
    {
        var parts = new List<string>();
        if (PlanBadge(view.Plan) is { } plan)
            parts.Add(plan);
        if (view.IsActive)
            parts.Add("active");

        var date = view.LoginExpiresAt is { } at ? TimeZoneInfo.ConvertTime(at, zone).ToString("d MMM", CultureInfo.InvariantCulture) : null;
        parts.Add(view.Login switch
        {
            { Expired: true } => "login expired",
            { Tone: Tone.Caution } when date is not null => $"login expires {date}",
            _ when date is not null => $"login valid until {date}",
            _ => view.Login.Text.ToLowerInvariant(),
        });

        return new SettingsRowModel(view.Key, view.Email, string.Join(" · ", parts.Where(p => p.Length > 0)), view.Login.Tone, view.IsActive);
    }

    public static string? PlanBadge(string? subscriptionType) => string.IsNullOrEmpty(subscriptionType)
        ? null
        : CultureInfo.InvariantCulture.TextInfo.ToTitleCase(subscriptionType.Replace("claude_", "").Replace('_', ' '));

    public static string Age(TimeSpan age) => age switch
    {
        _ when age < TimeSpan.FromMinutes(1) => "just now",
        _ when age < TimeSpan.FromHours(1) => $"{(int)age.TotalMinutes} min ago",
        _ when age < TimeSpan.FromHours(48) => $"{(int)age.TotalHours} h ago",
        _ => $"{(int)age.TotalDays} days ago",
    };

    private static (string, Tone) UsageStatusLine(AccountView view, TimeZoneInfo zone, DateTimeOffset now)
    {
        var usage = view.Usage;
        var age = usage.LastUpdated is { } at ? Age(now - at) : null;
        return usage.Status switch
        {
            UsageStatus.Ok => ($"Live · updated {FormatTime(usage.LastUpdated, zone, now)}", Tone.Muted),
            UsageStatus.Loading => ("Loading…", Tone.Muted),
            UsageStatus.TokenExpired when view.IsActive => view.SwitchedHere
                ? ("Token expired, open Claude Code. If it asks you to log in, run /login with this account", Tone.Caution)
                : ("Token expired, open Claude Code", Tone.Caution),
            UsageStatus.NoCredentials => ("No credentials, sign in to Claude Code", Tone.Caution),
            UsageStatus.NotLive or UsageStatus.TokenExpired => (age is null ? "Not live" : $"Last known {age}", Tone.Muted),
            _ when usage.Snapshot is not null && age is not null => ($"{ErrorLabel(usage.Error)} · last known {age}", Tone.Muted),
            _ => (Capitalize(usage.Error ?? "error"), Tone.Muted),
        };
    }

    private static string ErrorLabel(string? error) =>
        error is "network error" or "timeout" ? "Offline" : Capitalize(error ?? "error");

    /// <summary>A reset that passed after the data was fetched is shown as ≈0% with "reset".</summary>
    private static BarModel Bar(
        string label, UsageWindow? window, TimeSpan length, DateTimeOffset? fetchedAt, TimeZoneInfo zone, DateTimeOffset now, CultureInfo culture)
    {
        if (window?.ResetsAt is { } resetsAt && resetsAt <= now && (fetchedAt is null || fetchedAt < resetsAt))
            return new BarModel(label, "≈0%", "reset", "reset", 0, UsageLevel.Green, Inferred: true, Pace: null);

        var countdown = window?.ResetsAt is { } at ? Countdown(at - now) : Unknown;
        var date = ResetDate(window?.ResetsAt, zone, now, culture);
        if (Round(window?.Utilization) is not int percent)
            return new BarModel(label, Unknown, countdown, date, 0, UsageLevel.Unknown, false, Pace: null);

        var pace = Pace(window!.ResetsAt, length, now);
        return new BarModel(label, $"{percent}%", countdown, date, Math.Clamp(window.Utilization!.Value / 100, 0, 1), LevelFor(percent, pace), false, pace);
    }

    /// <summary>The two largest units, rounded down: "6d 23h", "4h 12m", "12m", or "&lt;1m".</summary>
    public static string Countdown(TimeSpan left) => left switch
    {
        _ when left < TimeSpan.FromMinutes(1) => "<1m",
        _ when left < TimeSpan.FromHours(1) => $"{left.Minutes}m",
        _ when left < TimeSpan.FromDays(1) => $"{left.Hours}h {left.Minutes}m",
        _ => $"{left.Days}d {left.Hours}h",
    };

    /// <summary>
    /// Local time as "HH:mm" if it falls on today, otherwise "d MMM HH:mm"; "—" if unknown. Only the month name
    /// follows <paramref name="culture"/>, so the order and the 24-hour time stay the same everywhere.
    /// </summary>
    public static string ResetDate(DateTimeOffset? value, TimeZoneInfo zone, DateTimeOffset now, CultureInfo culture)
    {
        if (value is not { } at)
            return Unknown;

        var local = TimeZoneInfo.ConvertTime(at, zone);
        var time = local.ToString("HH:mm", CultureInfo.InvariantCulture);
        return local.Date == TimeZoneInfo.ConvertTime(now, zone).Date ? time : $"{local.ToString("d MMM", culture)} {time}";
    }

    /// <summary>The longest texts the reset column can show, so the panel sizes it once for both views.</summary>
    public static IEnumerable<string> ResetColumnSamples(CultureInfo culture)
    {
        yield return Countdown(new TimeSpan(6, 23, 0, 0));
        yield return Countdown(new TimeSpan(23, 59, 0));

        // Dates format in the culture's own calendar (Persian on fa-IR, Hijri on ar-SA), so the samples take day 28
        // of each of its months; every calendar's months have at least 28 days.
        var calendar = culture.DateTimeFormat.Calendar;
        var year = calendar.GetYear(new DateTime(2026, 1, 1));
        for (var month = 1; month <= calendar.GetMonthsInYear(year); month++)
        {
            var date = calendar.ToDateTime(year, month, 28, 23, 59, 0, 0);
            yield return ResetDate(new DateTimeOffset(date, TimeSpan.Zero), TimeZoneInfo.Utc, DateTimeOffset.MinValue, culture);
        }
    }

    /// <summary>
    /// Time until a countdown text can next change: the nearest minute step of a reset still ahead. At most a
    /// minute, which also keeps the date view's "today" current after midnight.
    /// </summary>
    public static TimeSpan UntilCountdownChanges(IEnumerable<DateTimeOffset?> resets, DateTimeOffset now)
    {
        var wait = TimeSpan.FromMinutes(1);
        foreach (var reset in resets)
        {
            if (reset is { } at && at > now)
            {
                var step = TimeSpan.FromTicks((at - now).Ticks % TimeSpan.TicksPerMinute);
                if (step < wait)
                    wait = step;
            }
        }

        return wait;
    }

    /// <summary>Local time as "HH:mm" if it falls on today, otherwise "ddd HH:mm"; "—" if unknown.</summary>
    public static string FormatTime(DateTimeOffset? value, TimeZoneInfo zone, DateTimeOffset now)
    {
        if (value is not { } at)
            return Unknown;

        var local = TimeZoneInfo.ConvertTime(at, zone);
        var format = local.Date == TimeZoneInfo.ConvertTime(now, zone).Date ? "HH:mm" : "ddd HH:mm";
        return local.ToString(format, CultureInfo.InvariantCulture);
    }

    private static string Capitalize(string text) => char.ToUpperInvariant(text[0]) + text[1..];

    private static int? Round(double? utilization) =>
        utilization is double value ? (int)Math.Round(Math.Max(0, value), MidpointRounding.AwayFromZero) : null;
}
