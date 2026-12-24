using MaskPlaceholders.Masks;
using MaskPlaceholders.Plugins;

namespace MaskPlaceholders.Tests;

public class CatalogTests
{
    private static readonly IReadOnlyList<Mask> All = MaskCatalog.All;

    /// <summary>A saved game keeps the FormIDs, and the scripts count on the numbers that the base game gives to the busts.</summary>
    [Fact]
    public void The_order_never_changes() => Assert.Equal(
        ["Volsung", "Vokun", "Otar", "Morokei", "Rahgot", "Nahkriin", "Hevnoraak", "Krosis", "Konahrik"],
        All.Select(m => m.Name));

    [Fact]
    public void Each_bust_is_there_once()
    {
        Assert.Distinct(All.Select(m => m.Trigger));
        Assert.Distinct(All.Select(m => m.Priest?.Reference));
        Assert.Null(All[^1].Priest);
    }

    /// <summary>The build checks the fields of the priest in the game: the text has to come from them.</summary>
    [Fact]
    public void Each_hint_tells_what_the_build_has_checked() => Assert.All(All.Where(m => m.Priest is not null), m =>
    {
        var priest = m.Priest!;
        Assert.StartsWith($"{m.Name}\n\nPlace: {priest.Place}", m.Hint, StringComparison.Ordinal);
        Assert.Contains(priest.From is var (wind, town) ? $", {wind.Name()} of {town}\n" : $"{priest.Place}\n", m.Hint, StringComparison.Ordinal);
        Assert.Equal(priest.Quest is not null, m.Hint.Contains("\nQuest: ", StringComparison.Ordinal));
        Assert.Contains(priest.Quest?.Name ?? string.Empty, m.Hint, StringComparison.Ordinal);
    });

    /// <summary>Papyrus reads a percent sign as the place of a number.</summary>
    [Fact]
    public void A_hint_fits_in_a_message_of_the_game() => Assert.All(All, m =>
    {
        Assert.DoesNotContain('%', m.Hint);
        Assert.All(m.Hint, c => Assert.True(c is '\n' or (>= ' ' and <= '~'), $"{m.Name}: {c}"));
        Assert.InRange(m.Hint.Length, 1, 400);
    });

    /// <summary>His temple is out of reach once the player has left it.</summary>
    [Fact]
    public void The_hint_of_the_mask_that_can_be_missed_says_so() =>
        Assert.Contains("only once", All.Single(m => m.Name == "Nahkriin").Hint, StringComparison.Ordinal);

    [Theory]
    [InlineData(1, 0, "east")]
    [InlineData(1, 1, "north-east")]
    [InlineData(0, 5, "north")]
    [InlineData(-9, 1, "west")]
    [InlineData(-1, -1, "south-west")]
    [InlineData(1, -1, "south-east")]
    [InlineData(-9, -1, "west")]
    public void A_direction_is_the_nearest_of_eight(float x, float y, string expected) => Assert.Equal(expected, Winds.Towards(x, y).Name());

    [Fact]
    public void Form_ids_are_unique_and_in_the_light_range()
    {
        var ids = Enumerable.Range(0, FormIds.MostMasks)
            .SelectMany(i => new[] { FormIds.GlassBase(i), FormIds.GlassReference(i), FormIds.Hint(i) })
            .Concat([FormIds.Sanctuary, FormIds.ShowHints, FormIds.Room, FormIds.Watcher, FormIds.AlreadyFoundMessage, FormIds.Menu])
            .ToList();

        Assert.Distinct(ids);
        Assert.All(ids, id => Assert.InRange(id, FormIds.Min, FormIds.Max));
        Assert.True(All.Count <= FormIds.MostMasks);
        Assert.Throws<ArgumentOutOfRangeException>(() => FormIds.Hint(FormIds.MostMasks));
    }
}
