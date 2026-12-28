namespace ClaudeMeter.Core;

/// <summary>A bar position on its way from one value to another (both 0–1); the panel samples it once per frame.</summary>
internal readonly record struct Glide(double From, double To)
{
    /// <summary>A move under one point of a bar is not worth animating.</summary>
    private const double Step = 0.01;

    public bool Moves => Math.Abs(To - From) >= Step;

    /// <summary>The position at <paramref name="progress"/> (0–1, clamped): fast at first, then settling (ease-out cubic).</summary>
    public double At(double progress)
    {
        var left = 1 - Math.Clamp(progress, 0, 1);
        return To - (To - From) * left * left * left;
    }
}
