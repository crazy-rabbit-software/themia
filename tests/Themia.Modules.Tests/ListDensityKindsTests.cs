using System.Text.Json.Nodes;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-17470] [S-17330] Every list whose rows come in the densities, over the real kinds: at one density every list's row has
/// one height and one lead (WR-19, owner 2026-12-08: "a lot of the widgets that have the same underlying kind have a different
/// size in the preview you just gave me, this should not be."), and each starts in its kind's density (owner 2026-12-08: "the
/// feed widget is too spacious, i want you to create a dense version for it that you can also use for other widgets").
/// </summary>
public sealed class ListDensityKindsTests
{
    private static readonly ItemGrid Grid = ItemGrid.Default();

    /// <summary>Every kind whose new config holds a list density, by id.</summary>
    private static IReadOnlyList<WidgetDescriptor> Kinds()
        => [.. ModuleCatalog.Widgets.Where(w => w.CreateDefault() is IListDensity).OrderBy(w => w.Id.Value, StringComparer.Ordinal)];

    /// <summary>
    /// The row a kind's list stands in <paramref name="density"/>, as its descriptor states it: what one more row adds to its
    /// natural height (a search band or an add row stands in both), Folder's List style its rows' own.
    /// </summary>
    private static double RowOf(WidgetDescriptor kind, ItemDensity density)
    {
        var config = kind.CreateDefault();
        ((IListDensity)config).Density = density;
        if (config is WeatherForecastConfig forecast)
        {
            // A new forecast is a table: its List holds the density, five days on a new card.
            forecast.Style = ForecastStyle.List;
            return kind.Sizing(config).Natural.Height / WeatherForecastConfig.DefaultDays;
        }

        if (config is IHoldsDesktopItems fence)
        {
            // [S-19960] A fence's List: six rows naturally, one at its least.
            fence.Style = ItemStyle.List;
            var held = kind.Sizing(config);
            return (held.Natural.Height - held.Min.Height) / 5;
        }

        Assert.True(((IListDensity)config).OffersDensity, $"{kind.Id} in {density} offers no density");
        if (config is FolderConfig folder)
        {
            return ItemSize.Optimal(FolderLayout.RowOf(folder), Grid);
        }

        var rows = Assert.IsAssignableFrom<IKitRows>(config);
        if (rows is ICardRows card)
        {
            // [S-19929] No rows to set: a new card stands its items, the least card one.
            var sizing = kind.Sizing(config);
            return (sizing.Natural.Height - sizing.Min.Height) / (card.NaturalItems - 1);
        }

        rows.Rows = 1;
        var one = kind.Sizing(config).Natural.Height;
        rows.Rows = 2;
        return kind.Sizing(config).Natural.Height - one;
    }

    [Fact]
    public void S17470_WR19_at_one_density_every_lists_row_has_one_height_and_one_lead()
    {
        var kinds = Kinds();
        Assert.Equal(
            ["bluetooth", "clipboard", "contacts", "deviceBatteries", "drives", "email", "fence", "folder", "meetings", "networkAdapters", "notifications", "recentFiles", "rss", "tasks", "topProcesses", "weatherForecast"],
            kinds.Select(k => k.Id.Value));

        foreach (var density in Enum.GetValues<ItemDensity>())
        {
            // The one place: the row's height and its lead per density, the kit's faces drawing from it.
            var row = ItemSize.Optimal(ItemLayout.RowNatural(density), Grid);
            Assert.Equal(ItemLayout.LeadSide(density), KitItemFace.LeadSide(density));
            foreach (var kind in kinds)
            {
                Assert.True(row == RowOf(kind, density), $"{kind.Id} in {density}: a row of {RowOf(kind, density)}, the density's is {row}");
            }
        }

        Assert.Equal((60.0, 40.0, 30.0), (ItemSize.Optimal(ItemLayout.RowNatural(ItemDensity.Regular), Grid), ItemSize.Optimal(ItemLayout.RowNatural(ItemDensity.Dense), Grid), ItemSize.Optimal(ItemLayout.RowNatural(ItemDensity.Compact), Grid)));
        Assert.Equal((36.0, 24.0, 16.0), (ItemLayout.LeadSide(ItemDensity.Regular), ItemLayout.LeadSide(ItemDensity.Dense), ItemLayout.LeadSide(ItemDensity.Compact)));
    }

    [Theory]
    [InlineData("weatherForecast", ItemDensity.Regular)]
    [InlineData("rss", ItemDensity.Dense)]
    [InlineData("email", ItemDensity.Dense)]
    [InlineData("notifications", ItemDensity.Dense)]
    [InlineData("contacts", ItemDensity.Dense)]
    [InlineData("recentFiles", ItemDensity.Dense)]
    [InlineData("meetings", ItemDensity.Regular)]
    [InlineData("clipboard", ItemDensity.Compact)]
    [InlineData("tasks", ItemDensity.Compact)]
    [InlineData("folder", ItemDensity.Compact)]
    [InlineData("bluetooth", ItemDensity.Regular)]
    [InlineData("deviceBatteries", ItemDensity.Regular)]
    [InlineData("drives", ItemDensity.Regular)]
    [InlineData("networkAdapters", ItemDensity.Regular)]
    [InlineData("topProcesses", ItemDensity.Regular)]
    [InlineData("fence", ItemDensity.Compact)]
    public void S17470_a_list_starts_in_its_kinds_density_and_a_stored_one_stays(string kindId, ItemDensity starts)
    {
        var kind = new WidgetId(kindId);
        Assert.Equal(starts, ((IListDensity)ModuleCatalog.Of(kind).CreateDefault()).Density);

        // A list that stored no density (and, where the style holds it, no style) gets its kind's.
        var bare = StateWith(kind, null, document =>
        {
            document.Remove("density");
            document.Remove("style");
        });
        Assert.Equal(starts, DensityOf(StateDocument.Parse(bare.ToJsonString()), kind));

        // A stored density stays what it was, Regular and Compact as before the Dense row came.
        foreach (var stored in Enum.GetValues<ItemDensity>())
        {
            var document = StateWith(kind, stored, _ => { });
            var parsed = StateDocument.Parse(document.ToJsonString());
            Assert.DoesNotContain(parsed.Repairs, r => r.Contains("density", StringComparison.OrdinalIgnoreCase));
            Assert.Equal(stored, DensityOf(parsed, kind));
        }
    }

    /// <summary>A state with one <paramref name="kind"/> in <paramref name="density"/> (null: its default), its config's JSON edited.</summary>
    private static JsonNode StateWith(WidgetId kind, ItemDensity? density, Action<JsonObject> edit)
    {
        var state = AppState.CreateDefault();
        var widget = WidgetInstance.Create(kind, new FracRect(0.1, 0.1, 0.2, 0.2));
        if (density is { } d)
        {
            ((IListDensity)widget.Config).Density = d;
        }

        widget.Id = "dense-under-test";
        state.Views[0].Add(widget);
        var document = JsonNode.Parse(SettingsTransfer.Serialize(state))!;
        var config = document["views"]![0]!["widgets"]!.AsArray().First(w => w!["id"]!.GetValue<string>() == widget.Id)!["config"]!.AsObject();
        edit(config);
        return document;
    }

    private static ItemDensity DensityOf(ParseResult parsed, WidgetId kind)
    {
        Assert.NotNull(parsed.State);
        return ((IListDensity)parsed.State!.Views[0].Widgets.First(w => w.Id == "dense-under-test" && w.Kind == kind).Config).Density;
    }
}
