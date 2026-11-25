using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Simulation;

/// <summary>Spec 016 AC-16: <see cref="SeededRandom"/>, the game's <see cref="IRandomSource"/>.</summary>
public class SeededRandomTests
{
    [Fact]
    public void AC16_two_SeededRandom_42_give_the_same_100_numbers()
    {
        var first = new SeededRandom(42);
        var second = new SeededRandom(42);

        var a = Enumerable.Range(0, 100).Select(_ => first.Next(1, 5)).ToArray();
        var b = Enumerable.Range(0, 100).Select(_ => second.Next(1, 5)).ToArray();

        Assert.Equal(a, b);
    }

    [Fact]
    public void AC16_1000_draws_from_1_to_5_stay_in_range_and_each_number_appears()
    {
        var random = new SeededRandom(42);
        var draws = Enumerable.Range(0, 1000).Select(_ => random.Next(1, 5)).ToArray();

        var outside = draws.Where(number => number < 1 || number > 5).Distinct().ToArray();
        Assert.True(outside.Length == 0, $"Next(1, 5) gave numbers outside 1 to 5: {string.Join(", ", outside)}.");
        var missing = Enumerable.Range(1, 5).Except(draws).ToArray();
        Assert.True(missing.Length == 0, $"1,000 draws of Next(1, 5) never gave {string.Join(", ", missing)}.");
    }

    [Fact]
    public void AC16_Next_3_3_returns_3()
    {
        Assert.Equal(3, new SeededRandom(42).Next(3, 3));
    }

    [Fact]
    public void AC16_Next_with_min_above_max_throws_ArgumentOutOfRangeException()
    {
        var random = new SeededRandom(42);

        Assert.Throws<ArgumentOutOfRangeException>(() => random.Next(5, 1));
    }

    [Fact]
    public void AC16_SeededRandom_is_an_IRandomSource()
    {
        IRandomSource source = new SeededRandom(7);

        Assert.InRange(source.Next(1, 5), 1, 5);
    }
}
