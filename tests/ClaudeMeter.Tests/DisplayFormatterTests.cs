using System.Globalization;
using ClaudeMeter.Core;

namespace ClaudeMeter.Tests;

public class DisplayFormatterTests
{
    // UTC+7, no DST. 2026-09-29 is a Tuesday.
    private static readonly TimeZoneInfo Local = TimeZoneInfo.CreateCustomTimeZone("test+7", TimeSpan.FromHours(7), "test+7", "test+7");
    private static readonly DateTimeOffset Now = new(2026, 9, 29, 2, 0, 0, TimeSpan.Zero); // Tue 09:00 local

    private static UsageState Ok(double? fiveHour) =>
        new(UsageStatus.Ok, new UsageSnapshot(new UsageWindow(fiveHour, null), null), Now, null);

    [Theory]
    [InlineData(0, UsageLevel.Green)]
    [InlineData(49, UsageLevel.Green)]
    [InlineData(50, UsageLevel.Yellow)]
    [InlineData(79, UsageLevel.Yellow)]
    [InlineData(80, UsageLevel.Red)]
    [InlineData(99, UsageLevel.Red)]
    public void Level_boundaries(int percent, UsageLevel expected)
    {
        Assert.Equal(expected, DisplayFormatter.LevelFor(percent));
    }

    [Theory]
    [InlineData(0.0, "0", UsageLevel.Green)]
    [InlineData(49.4, "49", UsageLevel.Green)]
    [InlineData(49.5, "50", UsageLevel.Yellow)]
    [InlineData(79.4, "79", UsageLevel.Yellow)]
    [InlineData(79.5, "80", UsageLevel.Red)]
    [InlineData(99.4, "99", UsageLevel.Red)]
    [InlineData(99.5, "F", UsageLevel.Red)]
    [InlineData(100.0, "F", UsageLevel.Red)]
    [InlineData(130.0, "F", UsageLevel.Red)]
    public void Icon_uses_rounded_five_hour_value(double utilization, string text, UsageLevel level)
    {
        Assert.Equal(new IconFace(text, level), DisplayFormatter.Icon(Ok(utilization), Now));
    }

    [Fact]
    public void Icon_is_dash_when_utilization_unknown()
    {
        Assert.Equal(new IconFace("—", UsageLevel.Unknown), DisplayFormatter.Icon(Ok(null), Now));
        Assert.Equal(new IconFace("—", UsageLevel.Unknown), DisplayFormatter.Icon(new UsageState(UsageStatus.Ok, new UsageSnapshot(null, null), Now, null), Now));
        Assert.Equal(new IconFace("—", UsageLevel.Unknown), DisplayFormatter.Icon(UsageState.Initial, Now));
    }

    [Theory]
    [InlineData(UsageStatus.TokenExpired)]
    [InlineData(UsageStatus.NoCredentials)]
    public void Icon_is_bang_for_auth_problems_even_with_old_data(UsageStatus status)
    {
        Assert.Equal(new IconFace("!", UsageLevel.Error), DisplayFormatter.Icon(Ok(42) with { Status = status }, Now));
    }

    [Fact]
    public void Icon_is_bang_on_error_without_data_and_keeps_number_when_stale()
    {
        Assert.Equal(new IconFace("!", UsageLevel.Error), DisplayFormatter.Icon(UsageState.Initial with { Status = UsageStatus.Error, Error = "network error" }, Now));
        Assert.Equal(new IconFace("42", UsageLevel.Green), DisplayFormatter.Icon(Ok(42) with { Status = UsageStatus.Error, Error = "network error" }, Now));
    }

    [Fact]
    public void Reset_time_is_local_time_only_today_and_weekday_otherwise()
    {
        Assert.Equal("14:30", DisplayFormatter.FormatTime(new DateTimeOffset(2026, 9, 29, 7, 30, 0, TimeSpan.Zero), Local, Now));
        Assert.Equal("Wed 07:00", DisplayFormatter.FormatTime(new DateTimeOffset(2026, 9, 30, 0, 0, 0, TimeSpan.Zero), Local, Now));
        Assert.Equal("—", DisplayFormatter.FormatTime(null, Local, Now));
    }

    [Theory]
    [InlineData(0, "<1m")]
    [InlineData(59, "<1m")]
    [InlineData(60, "1m")]
    [InlineData(59 * 60 + 59, "59m")]
    [InlineData(3600, "1h 0m")]
    [InlineData(4 * 3600 + 12 * 60 + 40, "4h 12m")]
    [InlineData(23 * 3600 + 59 * 60, "23h 59m")]
    [InlineData(24 * 3600, "1d 0h")]
    [InlineData(6 * 86400 + 23 * 3600 + 59 * 60, "6d 23h")]
    public void Countdown_shows_the_two_largest_units_rounded_down(int seconds, string expected)
    {
        Assert.Equal(expected, DisplayFormatter.Countdown(TimeSpan.FromSeconds(seconds)));
    }

    [Fact]
    public void Reset_date_is_local_time_only_today_and_day_month_otherwise()
    {
        var other = new DateTimeOffset(2026, 10, 6, 0, 0, 0, TimeSpan.Zero);
        Assert.Equal("14:30", DisplayFormatter.ResetDate(new DateTimeOffset(2026, 9, 29, 7, 30, 0, TimeSpan.Zero), Local, Now, CultureInfo.InvariantCulture));
        Assert.Equal("6 Oct 07:00", DisplayFormatter.ResetDate(other, Local, Now, CultureInfo.InvariantCulture));
        Assert.Equal("—", DisplayFormatter.ResetDate(null, Local, Now, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Reset_date_month_follows_the_culture_but_time_stays_24_hour()
    {
        var other = new DateTimeOffset(2026, 10, 6, 6, 0, 0, TimeSpan.Zero);
        Assert.Equal("6 Okt 13:00", DisplayFormatter.ResetDate(other, Local, Now, CultureInfo.GetCultureInfo("id-ID")));
        Assert.Equal("6 Oct 13:00", DisplayFormatter.ResetDate(other, Local, Now, CultureInfo.GetCultureInfo("en-US")));
    }

    [Fact]
    public void Reset_column_samples_cover_both_views_and_every_month()
    {
        var samples = DisplayFormatter.ResetColumnSamples(CultureInfo.InvariantCulture).ToList();

        Assert.Contains("6d 23h", samples);
        Assert.Contains("23h 59m", samples);
        Assert.Contains("28 Jan 23:59", samples);
        Assert.Contains("28 Dec 23:59", samples);
    }

    [Fact]
    public void Reset_column_samples_use_the_culture_calendar_for_two_digit_days()
    {
        var persian = CultureInfo.GetCultureInfo("fa-IR");
        var samples = DisplayFormatter.ResetColumnSamples(persian).ToList();

        Assert.Equal(12, samples.Count(text => text.StartsWith("28 ", StringComparison.Ordinal)));
        Assert.Contains("28 اردیبهشت 23:59", samples);
    }

    [Fact]
    public void Next_countdown_change_is_the_nearest_minute_step_of_a_reset_ahead()
    {
        DateTimeOffset?[] resets = [Now.AddHours(4).AddMinutes(12).AddSeconds(30), Now.AddDays(2).AddSeconds(10), null, Now.AddMinutes(-1)];

        Assert.Equal(TimeSpan.FromSeconds(10), DisplayFormatter.UntilCountdownChanges(resets, Now));
    }

    [Fact]
    public void Next_countdown_change_is_now_on_a_minute_step_and_a_minute_without_resets()
    {
        Assert.Equal(TimeSpan.Zero, DisplayFormatter.UntilCountdownChanges([Now.AddMinutes(5)], Now));
        Assert.Equal(TimeSpan.FromMinutes(1), DisplayFormatter.UntilCountdownChanges([null, Now.AddSeconds(-30)], Now));
    }

    [Theory]
    [InlineData(300, 0.0)]
    [InlineData(150, 0.5)]
    [InlineData(0, 1.0)]
    [InlineData(-10, 1.0)] // the reset has passed
    [InlineData(330, 0.0)] // more than a whole window left
    public void Pace_is_the_share_of_the_window_that_has_passed(int minutesLeft, double expected)
    {
        Assert.Equal(expected, DisplayFormatter.Pace(Now.AddMinutes(minutesLeft), TimeSpan.FromHours(5), Now));
    }

    [Fact]
    public void Pace_is_unknown_without_a_reset_time()
    {
        Assert.Null(DisplayFormatter.Pace(null, TimeSpan.FromHours(5), Now));
    }

    [Theory]
    [InlineData(60, 0.5, UsageLevel.Green)] // exactly 10 points over the pace
    [InlineData(61, 0.5, UsageLevel.Yellow)]
    [InlineData(9, 0.03, UsageLevel.Green)] // the first minutes of a window stay quiet
    [InlineData(40, 0.03, UsageLevel.Yellow)]
    [InlineData(85, 0.9, UsageLevel.Green)] // high, but slower than the pace
    [InlineData(99, 0.5, UsageLevel.Yellow)]
    [InlineData(100, 0.99, UsageLevel.Red)]
    public void Level_follows_the_pace_when_it_is_known(int percent, double pace, UsageLevel expected)
    {
        Assert.Equal(expected, DisplayFormatter.LevelFor(percent, pace));
    }

    [Theory]
    [InlineData(10, UsageLevel.Green)]
    [InlineData(60, UsageLevel.Yellow)]
    [InlineData(85, UsageLevel.Red)]
    [InlineData(100, UsageLevel.Red)]
    public void Level_follows_the_number_without_a_pace(int percent, UsageLevel expected)
    {
        Assert.Equal(expected, DisplayFormatter.LevelFor(percent, null));
    }

    [Theory]
    [InlineData(60, 150, "60", UsageLevel.Green)] // half the window gone, 10 points over the pace
    [InlineData(70, 150, "70", UsageLevel.Yellow)]
    [InlineData(85, 15, "85", UsageLevel.Green)] // high, but the reset is 15 minutes away
    [InlineData(100, 15, "F", UsageLevel.Red)]
    public void Icon_color_follows_the_five_hour_pace(double utilization, int minutesLeft, string text, UsageLevel level)
    {
        var state = new UsageState(UsageStatus.Ok, new UsageSnapshot(new UsageWindow(utilization, Now.AddMinutes(minutesLeft)), null), Now, null);

        Assert.Equal(new IconFace(text, level), DisplayFormatter.Icon(state, Now));
    }
}
