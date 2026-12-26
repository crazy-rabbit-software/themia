using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-24630]..[S-24632] What a new card's size keeps to, over every kind in every style, with its title bar and without.</summary>
public sealed class NaturalSizeTests
{
    /// <summary>The cards that are one bar by themselves, or in a style of their own: a meter's Bar style is known by its config.</summary>
    private static readonly string[] Bars = ["volume", "brightness", "focusSession", "pomodoro", "countdown", "recycleBin", "screenTime Bar", "screenTimeApps Split", "drive Bars"];

    /// <summary>A new card of every kind that is resized, in every style, its title bar shown and hidden.</summary>
    private static IEnumerable<(string Name, WidgetConfig Config, SizeDip Natural, double Band)> NewCards()
    {
        foreach (var kind in ModuleCatalog.Widgets.Select(w => w.Id))
        {
            int?[] styles = WidgetStyles.For(kind) is { Count: > 0 } offered ? [.. offered.Select(s => (int?)s.Value)] : [null];
            foreach (var style in styles)
            {
                foreach (var hidden in new[] { false, true })
                {
                    var config = WidgetConfig.CreateDefault(kind);
                    if (style is { } value)
                    {
                        WidgetStyles.Set(config, value);
                    }

                    if (hidden && config is not IHeaded)
                    {
                        continue;
                    }

                    if (config is IHeaded headed)
                    {
                        headed.Head.Place = hidden ? HeadPlace.Hidden : HeadPlace.Top;
                    }

                    var name = style is { } v ? $"{kind} {WidgetStyles.For(kind).First(s => s.Value == v).Name}" : kind.Value;
                    yield return (name, config, SizeFit.Of(config).Natural, hidden ? 0 : HeadLayout.NaturalBand);
                }
            }
        }
    }

    [Fact]
    public void S24630_a_bar_is_slim_on_a_new_card()
    {
        var seen = new HashSet<string>();
        foreach (var (name, config, natural, band) in NewCards())
        {
            var named = Bars.FirstOrDefault(b => b.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (named is null && config is not IMeterStyle { Style: MeterStyle.Bar })
            {
                continue;
            }

            seen.Add(named ?? name);
            var bar = LevelLayout.Fit(new MeterRoom(natural.Width, natural.Height, band), button: false).Bar;
            Assert.True(bar.Height is >= FamilySpace.S2 and <= FamilySpace.S4, $"{name} starts at {natural.Width} x {natural.Height}: its bar is {bar.Height} high");
        }

        Assert.All(Bars, b => Assert.Contains(b, seen));
        Assert.True(seen.Count > Bars.Length + 8, string.Join(", ", seen));
    }

    [Fact]
    public void S24631_no_picture_of_a_reading_starts_large()
    {
        foreach (var (name, config, natural, band) in NewCards().Where(c => c.Config is IMeterStyle and not IMetricStyle))
        {
            var most = ((IMeterStyle)config).Style == MeterStyle.Gauge && natural.Width > 160 ? 100 : 130;
            Assert.True(natural.Height - band <= most - HeadLayout.NaturalBand, $"{name} starts at {natural.Width} x {natural.Height}");
        }
    }

    [Fact]
    public void S24632_a_new_list_is_a_list_and_not_one_item_alone()
    {
        foreach (var (name, config, natural, _) in NewCards().Where(c => c.Config is IItemListLayout))
        {
            Assert.True(HeadForms.IsList(natural.Width, natural.Height), $"{name} starts at {natural.Width} x {natural.Height}: a smaller one draws one item");
        }
    }
}
