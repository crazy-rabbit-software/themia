using System.Text.Json.Nodes;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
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
    /// The row a kind's list stands in <paramref name="density"/>, as its descriptor states it: its natural height
    /// under the head (and over an add row) by the rows a new card stands, Folder's List style its rows' own.
    /// </summary>
    private static double RowOf(WidgetDescriptor kind, ItemDensity density)
    {
        var config = kind.CreateDefault();
        ((IListDensity)config).Density = density;
        if (config is WeatherForecastConfig forecast)
        {
            // A new forecast is a table: its List holds the density, five days on a new card.
            forecast.Style = ForecastStyle.List;
            var days = kind.Sizing(config);
            return (days.Natural.Height - HeadLayout.NaturalBand) / WeatherForecastConfig.DefaultDays;
        }

        if (config is IHoldsDesktopItems fence)
        {
            // [S-19960] A fence's List: six rows naturally.
            fence.Style = ItemStyle.List;
            var held = kind.Sizing(config);
            return (held.Natural.Height - HeadLayout.NaturalBand) / 6;
        }

        Assert.True(((IListDensity)config).OffersDensity, $"{kind.Id} in {density} offers no density");
        if (config is FileListConfig files)
        {
            return ItemSize.Optimal(FolderLayout.RowOf(files), Grid);
        }

        var rows = Assert.IsAssignableFrom<IKitRows>(config);

        // [S-19929] No rows to set: a new card stands its items, tasks and habits over an add row, habits under their columns' titles, a drive or adapter list over its
        // graph ([S-22168]).
        var sizing = kind.Sizing(config);
        var beside = kind.Id.Value switch { "tasks" => 30, "habitTracker" => 50, "drives" or "networkAdapters" => ItemLayout.GraphLeast, _ => 0 };
        return (sizing.Natural.Height - HeadLayout.NaturalBand - beside) / rows.Rows;
    }

    [Fact]
    public void S17470_WR19_at_one_density_every_lists_row_has_one_height()
    {
        var kinds = Kinds();
        Assert.Equal(
            ["bluetooth", "calendarAgenda", "clipboard", "contacts", "deviceBatteries", "drives", "email", "fence", "fileQuery", "folder", "habitTracker", "meetings", "networkAdapters", "notifications", "recentFiles", "rss", "tasks", "topProcesses", "weatherForecast"],
            kinds.Select(k => k.Id.Value));

        foreach (var density in Enum.GetValues<ItemDensity>())
        {
            // The one place: the row's height per density.
            var row = ItemSize.Optimal(ItemLayout.RowNatural(density), Grid);
            foreach (var kind in kinds.Where(k => ((IListDensity)k.CreateDefault()).Densities.Contains(density)))
            {
                Assert.True(row == RowOf(kind, density), $"{kind.Id} in {density}: a row of {RowOf(kind, density)}, the density's is {row}");
            }
        }

        Assert.Equal((60.0, 40.0, 30.0), (ItemSize.Optimal(ItemLayout.RowNatural(ItemDensity.Regular), Grid), ItemSize.Optimal(ItemLayout.RowNatural(ItemDensity.Dense), Grid), ItemSize.Optimal(ItemLayout.RowNatural(ItemDensity.Compact), Grid)));
    }

    [Theory]
    [InlineData("weatherForecast", ItemDensity.Regular)]
    [InlineData("calendarAgenda", ItemDensity.Dense)]
    [InlineData("rss", ItemDensity.Regular)]
    [InlineData("email", ItemDensity.Dense)]
    [InlineData("notifications", ItemDensity.Dense)]
    [InlineData("contacts", ItemDensity.Dense)]
    [InlineData("recentFiles", ItemDensity.Dense)]
    [InlineData("fileQuery", ItemDensity.Dense)]
    [InlineData("meetings", ItemDensity.Regular)]
    [InlineData("clipboard", ItemDensity.Compact)]
    [InlineData("tasks", ItemDensity.Compact)]
    [InlineData("habitTracker", ItemDensity.Compact)]
    [InlineData("folder", ItemDensity.Compact)]
    [InlineData("bluetooth", ItemDensity.Dense)]
    [InlineData("deviceBatteries", ItemDensity.Regular)]
    [InlineData("drives", ItemDensity.Regular)]
    [InlineData("networkAdapters", ItemDensity.Dense)]
    [InlineData("topProcesses", ItemDensity.Dense)]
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
