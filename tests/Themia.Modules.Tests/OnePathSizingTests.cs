using System.Text.RegularExpressions;
using Themia.Core.Widgets;
using Themia.Tests;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-11800] [S-20600] [S-20602] One way to size a widget: a kind states the size a new card gets, the user makes it any other,
/// and what a box leaves out is its base's forms (<see cref="FormFit"/>), data in the SDK with tests. The older ways (a legacy
/// sizing, the seven tiers, the disclosure ladder, the size classes of the box, the whole-item steps, and the ranges, kept axes
/// and shapes a kind once held its card to) are gone, and these guards keep them gone.
/// <para>
/// A source guard rather than a drawn one: the view's visual tree needs WinUI and a window, which this host does not have; the
/// size matrix (<c>--render widget Kind out.png --sizes matrix</c>) draws a kind in every shape for the look. What the guard
/// holds is the vocabulary of the older ways: none of it exists, and no source (a module, the SDK, the host, a test) names it.
/// </para>
/// </summary>
public sealed partial class OnePathSizingTests
{
    /// <summary>
    /// The names of the old way. A name here is gone from the code: the legacy sizing and its floor,
    /// the tiers, the ladder and its rungs, the area's classes and breakpoints, the rules that chose by
    /// them (a row's lines by the tier, a number's ceiling by the area, a tile's glyph by the box, the
    /// detail face's plan) and the kit's ladder.
    /// </summary>
    [GeneratedRegex(@"\b(IsLegacy|LegacyFloor|WidgetSizing\.Legacy|WidgetTiers|WidgetTier|RangeTiers|Disclosure|TakeRows|WholeRows|SecondLines|SizeClass|AreaShape|WidthClass|HeightClass|WidthBreakpoints|HeightBreakpoints|KitLadder|RowRules\.Lines|RowRules\.CellIcon|ReadoutRules\.Ceiling|GlyphStep|DetailShape|DetailFace\.Plan|GaugeReading|RoomyPreviewFromWidth|FlatShedsBelow|SideShedsBelow)\b")]
    private static partial Regex OldWay();

    /// <summary>
    /// [S-14500] The names of the whole-item steps (owner, 2026-11-20: "the widgets should not have the size increments
    /// anymore but should be incrementable in steps of one"): an axis that steps by its items, the parts counted in whole
    /// cells for it, a config a resize stored, and the heights checked for them. Every axis takes every grid cell; no
    /// count follows a resize.
    /// </summary>
    [GeneratedRegex(@"\b(SizeSteps|WholeCells|InCells|HeightSteps|WidthSteps|WithHeightSteps|WithWidthSteps|SizeSets|ConfigFor|CheckedSteps|FollowsConfig|HeightStepsFor|MonthLineSteps|MostRowSteps)\b")]
    private static partial Regex WholeItemSteps();

    /// <summary>
    /// [S-20600] The names of what held a card to a range or a shape (WR-156, owner, 2026-12-23: "make every widgets by rule
    /// resizable in every direction"): a kept height or width, a face's shape, a kind's own least and most, the relaxed range.
    /// </summary>
    [GeneratedRegex(@"\b(WidgetSizing\.(Range|Floor|LeastScaled)|LeastScaled|KeepsWidth|KeepsShape|ScalesAsOne|ScalesDown|ScalesDownTo|MostHeight|StretchRoom|FaceShape|SizeStretch|HeightFollow|ThinGivingWay|HoldsMessage)\b")]
    private static partial Regex HeldSizes();

    /// <summary>[S-14810] The items' stretch, gone with the owner's fixed size: its names (the rule, its pieces, the spare rows).</summary>
    [GeneratedRegex(@"\b(ItemStretch|StretchItem|SpareRows|WholeLineCap|OptimalStretch\w*)\b")]
    private static partial Regex ItemStretchNames();

    /// <summary>Every C# source of the repository: src and tests, build output left out, this guard too.</summary>
    private static IEnumerable<string> Sources()
    {
        static bool Kept(string file)
        {
            var parts = Path.GetRelativePath(RepoFiles.Root, file).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return !parts.Any(p => p is "bin" or "obj" or "artifacts") && !file.EndsWith(nameof(OnePathSizingTests) + ".cs", StringComparison.Ordinal);
        }

        return RepoFiles.Sources("src").Concat(RepoFiles.Sources("tests")).Where(Kept);
    }

    /// <summary>Every place a source names one of <paramref name="names"/>.</summary>
    private static List<string> Named(Regex names)
    {
        var found = new List<string>();
        foreach (var file in Sources())
        {
            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                foreach (Match match in names.Matches(lines[i]))
                {
                    found.Add($"{Path.GetRelativePath(RepoFiles.Root, file).Replace('\\', '/')}:{i + 1}: {match.Value}");
                }
            }
        }

        return found;
    }

    [Fact]
    public void S11800_no_source_names_the_old_way_of_sizing()
    {
        var found = Named(OldWay());
        Assert.True(found.Count == 0, "The old way of sizing is named again ([S-11800]):\n" + string.Join("\n", found));
    }

    [Fact]
    public void S20600_no_source_names_what_held_a_card_to_a_range_or_a_shape()
    {
        var found = Named(HeldSizes());
        Assert.True(found.Count == 0, "A card is held to a range or a shape again ([S-20600]):\n" + string.Join("\n", found));
    }

    [Fact]
    public void S14500_no_source_names_the_whole_item_steps()
    {
        var found = Named(WholeItemSteps());
        Assert.True(found.Count == 0, "The whole-item steps are named again ([S-14500]):\n" + string.Join("\n", found));
    }

    [Fact]
    public void S14810_no_source_names_the_items_stretch()
    {
        // Owner, 2026-11-20: "the widget items should actually have a fixed size. then when you change the height of a widget
        // the items should not grow or shrink to fit all the way from the top to the bottom".
        var found = Named(ItemStretchNames());
        Assert.True(found.Count == 0, "The items' stretch is named again ([S-14810]):\n" + string.Join("\n", found));
    }
}
