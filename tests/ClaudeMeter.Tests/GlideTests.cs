using ClaudeMeter.Core;

namespace ClaudeMeter.Tests;

public class GlideTests
{
    [Theory]
    [InlineData(-1.0, 0.2)]
    [InlineData(0.0, 0.2)]
    [InlineData(0.5, 0.725)] // seven eighths of the way: ease-out cubic
    [InlineData(1.0, 0.8)]
    [InlineData(2.0, 0.8)]
    public void Position_eases_out_from_start_to_end_and_stays_inside(double progress, double expected)
    {
        Assert.Equal(expected, new Glide(0.2, 0.8).At(progress), 12);
    }

    [Fact]
    public void Position_ends_exactly_on_the_target()
    {
        Assert.Equal(0.42, new Glide(0, 0.42).At(1));
    }

    [Fact]
    public void Position_also_runs_downwards()
    {
        Assert.Equal(0.275, new Glide(0.8, 0.2).At(0.5), 12);
    }

    [Theory]
    [InlineData(0.50, 0.50, false)]
    [InlineData(0.50, 0.505, false)]
    [InlineData(0.50, 0.52, true)]
    [InlineData(0.52, 0.50, true)]
    public void Moves_from_one_point_of_a_bar(double from, double to, bool moves)
    {
        Assert.Equal(moves, new Glide(from, to).Moves);
    }
}
