using System.Text.Json;
using System.Text.Json.Nodes;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Tasks;
using Themia.Core.Widgets;
using static Themia.Core.Storage.StateUpgrade;

namespace Themia.Core.Storage;

/// <summary>
/// [S-24711] A settings file Themia 1 exported (<c>themia-settings.json</c>, its versions 1 to 3), turned into a state document of
/// this build, with what goes to the stores beside it (<see cref="ThemiaOneData"/>). Only an import reads one
/// (<see cref="SettingsTransfer.Read"/>). What it makes is judged by <see cref="StateDocument.Parse"/> like any other document, so
/// nothing gets in here that a restart would refuse.
/// <para>
/// Pinned by a file Themia 1's own export code wrote (<c>tests/Themia.Modules.Tests/Fixtures/themia-1-settings.json</c>). The
/// widgets are <see cref="ThemiaOneWidgets"/>'.
/// </para>
/// </summary>
internal static class ThemiaOneImport
{
    /// <summary>The most views and widgets of a view taken: a file with more is no one's desktop.</summary>
    private const int Most = 500;

    /// <summary>What Themia 1 stood its boxes on before it kept fractions, where the file does not say.</summary>
    private static readonly GridSpace OldCells = new(12, 8);

    /// <summary>Whether <paramref name="document"/> is an export of Themia 1. Never true of a document of this app, which has views.</summary>
    public static bool Is(JsonNode? document)
        => document is JsonObject root && !root.ContainsKey("views") && Number(root, "version") is 1 or 2 or 3
            && root["screens"] is JsonArray && root["layouts"] is JsonObject;

    /// <summary>The document as this build writes one, what goes to the other stores, and a line for each thing that was not taken.</summary>
    public static (JsonObject Document, ThemiaOneData Data, List<string> Notes) Convert(JsonObject from, ThemiaOnePlaces? places)
    {
        var notes = new List<string> { $"a settings file of Themia {Text(from, "appVersion") ?? "1"} (version {Number(from, "version")}) taken over" };
        var widgets = new ThemiaOneWidgets(places, ThemiaOneFolder.Notes(places?.OldData), notes);

        var views = new List<(JsonObject View, List<Old> Widgets)>();
        foreach (var screen in Objects(from["screens"]).Take(Most))
        {
            var id = Text(screen, "id");
            if (string.IsNullOrWhiteSpace(id) || id.StartsWith("demo-", StringComparison.Ordinal) || views.Any(v => Text(v.View, "id") == id))
            {
                notes.Add($"the view '{id}' was skipped: a demo view, one with no id or one there already");
                continue;
            }

            var view = new JsonObject { ["id"] = id, ["name"] = Text(screen, "name") ?? string.Empty };
            if (ThemiaOneIcons.Glyph(Text(screen, "icon")) is { } glyph)
            {
                view["icon"] = glyph;
            }

            views.Add((view, Widgets(from["layouts"]?[id == "default" ? "widget-layout" : $"widget-layout-{id}"] as JsonObject)));
        }

        var screens = FindScreens([.. views.Select(v => v.Widgets.Select(w => w.Rect).OfType<FracRect>().ToList())]);
        for (var i = 0; i < views.Count; i++)
        {
            Fill(views[i].View, views[i].Widgets, screens[i], widgets);
        }

        var ids = views.Select(v => Text(v.View, "id")!).ToHashSet(StringComparer.Ordinal);
        var design = Design(from);
        var document = new JsonObject
        {
            ["schemaVersion"] = AppState.CurrentSchemaVersion,
            ["views"] = new JsonArray([.. views.Select(v => (JsonNode?)v.View)]),
            ["activeViewId"] = views.Count > 0 ? Text(views[0].View, "id") : null,
            ["design"] = Look(design),
            ["preferences"] = Preferences(design, widgets),
        };
        if (Text(from, "defaultScreenForNewDisplays") is { } fallback && ids.Contains(fallback))
        {
            document["defaultViewForNewDisplays"] = fallback;
        }

        Displays(from, design, ids, document);

        // The lists of an old widget's own settings beside the pool's; the pool's word stands for an id both have.
        var dropped = 0;
        var lists = Element(from["todoLocalLists"]) is { } raw ? LocalTaskLists.Parse(raw, ref dropped) : [];
        if (dropped > 0)
        {
            notes.Add($"{dropped} unreadable task list entries were left out");
        }

        return (document, widgets.Data([.. lists]) with { ScreenTime = ThemiaOneFolder.ScreenTime(places?.OldData) }, notes);
    }

    internal static JsonElement? Element(JsonNode? node)
    {
        if (node is null)
        {
            return null;
        }

        using var parsed = JsonDocument.Parse(node.ToJsonString());
        return parsed.RootElement.Clone();
    }

    // ---- The views ---------------------------------------------------------------------------------------------------

    /// <summary>A widget as the file has it; its box in fractions of the desktop without the taskbar, null where it cannot be read.</summary>
    private sealed record Old(string Id, string Type, string? Parent, FracRect? Rect, JsonObject Config);

    private static List<Old> Widgets(JsonObject? layout)
    {
        var read = new List<Old>();
        foreach (var widget in Objects(layout?["widgets"]).Take(Most))
        {
            if (Text(widget, "type") is { Length: > 0 } type)
            {
                read.Add(new Old(Text(widget, "id") ?? string.Empty, type, Text(widget, "parentId"), Rect(widget, layout!), widget["config"] as JsonObject ?? []));
            }
        }

        return read;
    }

    /// <summary>The box: fractions, or in a file from before them cells counted from 1 of the layout's own coarse grid.</summary>
    private static FracRect? Rect(JsonObject widget, JsonObject layout)
    {
        if (Number(widget, "x") is { } x && Number(widget, "y") is { } y && Number(widget, "w") is { } w && Number(widget, "h") is { } h)
        {
            return Sane(new FracRect(x, y, w, h));
        }

        if (Number(widget, "col") is not { } col || Number(widget, "row") is not { } row)
        {
            return null;
        }

        var columns = Number(layout, "cols") is >= 1 and var c ? c : OldCells.Cols;
        var rows = Number(layout, "rows") is >= 1 and var r ? r : OldCells.Rows;
        return Sane(new FracRect((col - 1) / columns, (row - 1) / rows, (Number(widget, "colSpan") ?? 1) / columns, (Number(widget, "rowSpan") ?? 1) / rows));
    }

    /// <summary>Kept on the desktop, as Themia 1 clamped one; null for a box of no size.</summary>
    private static FracRect? Sane(FracRect rect)
    {
        if (rect.W <= 0 || rect.H <= 0)
        {
            return null;
        }

        var (w, h) = (Math.Min(1, rect.W), Math.Min(1, rect.H));
        return new FracRect(Math.Clamp(rect.X, 0, 1 - w), Math.Clamp(rect.Y, 0, 1 - h), w, h);
    }

    private static void Fill(JsonObject view, List<Old> old, (GridSpace Grid, GridSpace Area) on, ThemiaOneWidgets widgets)
    {
        var placed = new List<ThemiaOneWidget>();
        var containers = old.Where(w => ThemiaOneWidgets.IsContainer(w.Type)).GroupBy(w => w.Id).ToDictionary(g => g.Key, g => g.First());
        foreach (var widget in old)
        {
            var box = Box(widget.Rect);

            // [S-24713] What a stack or tabs held shares its place out; what lay in a group stands where it stood.
            if (widget.Parent is { } parent && containers.TryGetValue(parent, out var container) && container.Type != "group")
            {
                var beside = old.Where(w => w.Parent == parent).ToList();
                box = ThemiaOneWidgets.Split(Box(container.Rect), beside.Count)[beside.IndexOf(widget)];
            }

            var above = widget.Type == "group"
                ? old.Where(w => w.Parent == widget.Id).Select(w => Box(w.Rect)?.Y).Min()
                : null;
            placed.AddRange(widgets.Convert(widget.Id, widget.Type, widget.Config, box, above));
        }

        var items = new JsonArray();
        var boxes = new JsonArray();
        foreach (var (id, config, box, transparent) in placed)
        {
            var item = new JsonObject { ["id"] = id, ["config"] = config };
            if (transparent)
            {
                item["background"] = new JsonObject { ["kind"] = nameof(FillKind.Transparent) };
            }

            items.Add((JsonNode)item);
            if (box is { } at)
            {
                boxes.Add((JsonNode)new JsonObject { ["id"] = id, ["column"] = at.X, ["row"] = at.Y, ["columns"] = at.W, ["rows"] = at.H });
            }
        }

        view["widgets"] = items;
        view["arrangement"] = new JsonObject { ["grid"] = Cells(on.Grid.Cols, on.Grid.Rows), ["area"] = Cells(on.Area.Cols, on.Area.Rows), ["boxes"] = boxes };

        // Every edge to its nearest line, so two boxes that shared an edge still do.
        CellBox? Box(FracRect? rect)
        {
            if (rect is not { } r)
            {
                return null;
            }

            var (left, top) = (Math.Min(on.Area.Col(r.X), on.Area.Cols - 1), Math.Min(on.Area.Row(r.Y), on.Area.Rows - 1));
            return new CellBox(left, top, Math.Max(1, Math.Min(on.Area.Col(r.Right), on.Area.Cols) - left), Math.Max(1, Math.Min(on.Area.Row(r.Bottom), on.Area.Rows) - top));
        }
    }

    // ---- The screen ----------------------------------------------------------------------------------------------------

    /// <summary>
    /// [S-24712] The grid each view was laid on and the part of it over the taskbar. Themia 1 did not write its screen, but a box
    /// it snapped stands on lines 10 DIPs apart, counted over the desktop without the taskbar: the common screen most edges stand on
    /// the lines of is it, for views as good on several the one most views may be of, then the more common.
    /// A view laid without snapping says nothing and is given the usual one. A wrong pick costs less than a cell a box.
    /// </summary>
    private static List<(GridSpace Grid, GridSpace Area)> FindScreens(IReadOnlyList<List<FracRect>> views)
    {
        var known = GridFinder.Known.Value
            .SelectMany(s => GridFinder.Taskbars.Append(0).Select(bar => (Screen: s, Work: new GridSpace(Lines(s.W), Lines(s.H - bar)), Bar: bar)))
            .ToList();
        var best = views.Select(boxes =>
        {
            var across = boxes.SelectMany(b => (double[])[b.X, b.Right]).Where(Tells).ToList();
            var down = boxes.SelectMany(b => (double[])[b.Y, b.Bottom]).Where(Tells).ToList();
            var scored = known.Select((k, i) => (Index: i, Score: On(across, k.Work.Cols) + On(down, k.Work.Rows))).ToList();
            var most = scored.Max(s => s.Score);
            return most == 0 ? [] : scored.Where(s => s.Score == most).Select(s => s.Index).ToList();
        }).ToList();

        var tally = best.SelectMany(b => b).GroupBy(i => i).ToDictionary(g => g.Key, g => g.Count());
        var usual = tally.Count == 0 ? 0 : tally.OrderByDescending(t => t.Value).ThenBy(t => t.Key).First().Key;
        return [.. best.Select(b =>
        {
            var (screen, _, bar) = known[b.Count == 0 ? usual : b.OrderByDescending(i => tally[i]).ThenBy(i => i).First()];
            var grid = screen.Grid;
            return (grid, new GridSpace(grid.Cols, Math.Max(1, GridSpace.Down((screen.H - bar) / screen.H * grid.Rows))));
        })];

        static int Lines(double dips) => Math.Max(1, (int)Math.Round(dips / 10));
        static bool Tells(double edge) => edge is > 1e-9 and < 1 - 1e-9;
        static int On(List<double> edges, int lines) => edges.Count(e => Math.Abs((e * lines) - Math.Round(e * lines)) <= 1e-6);
    }

    // ---- The look and the preferences ------------------------------------------------------------------------------------

    /// <summary>The design; a version 2 file kept some of it on its first view, the app-wide one's word first.</summary>
    private static JsonObject Design(JsonObject from)
    {
        var design = from["globalDesign"] as JsonObject ?? [];
        if ((from["screenDesigns"] as JsonObject)?.FirstOrDefault().Value is JsonObject first)
        {
            foreach (var (key, value) in first.Where(p => !design.ContainsKey(p.Key)).ToList())
            {
                design[key] = value?.DeepClone();
            }
        }

        return design;
    }

    /// <summary>
    /// [S-24715] What the user chose of the look. What stands at Themia 1's own default is nobody's choice and is left to
    /// this build's, but the theme, which is what the desktop looked like.
    /// </summary>
    private static JsonObject Look(JsonObject from)
    {
        var theme = Text(from, "theme") switch { "light" => AppTheme.Light, "system" => AppTheme.System, _ => AppTheme.Dark };
        bool? dark = theme switch { AppTheme.Dark => true, AppTheme.Light => false, _ => null };
        var look = new JsonObject { ["theme"] = theme.ToString() };

        if (Text(from, "fontFamily")?.Trim() is { Length: > 0 } font && font != "system")
        {
            look["fontFamily"] = font switch { "sans" => "Arial", "serif" => "Georgia", "mono" => "Cascadia Mono", _ => font };
        }

        Take("fontScale", "fontScale", 1);
        Take("cornerRadius", "cornerRadiusPx", 8);
        if (Flag(from, "reduceEffects") == true)
        {
            look["blurBehind"] = false;
        }

        if (OneColour(Text(from, "primaryColor"), dark, text: false) is { } accent)
        {
            look["accentColours"] = Node(accent);
        }

        var opacity = Number(from, "widgetBgOpacity") ?? 0.9;
        var card = OneColour(Text(from, "widgetBgColor"), dark, text: false);
        if (card is not null || Math.Abs(opacity - 0.9) > 0.001)
        {
            look["background"] = new JsonObject
            {
                ["kind"] = nameof(FillKind.Colour),
                ["colours"] = Node(card ?? new ColourPair("#FFFFFF", "#1E1E1E")),
                ["opacity"] = Math.Clamp(opacity, 0, 1),
            };
        }

        if (Number(from, "widgetBorderWidth") is > 0 and var width)
        {
            look["borderWidthPx"] = width;
            look["borderStyle"] = Named<WidgetBorderStyle>(Text(from, "widgetBorderStyle"))?.ToString() ?? nameof(WidgetBorderStyle.Solid);
            look["borderOpacity"] = Math.Clamp(Number(from, "widgetBorderOpacity") ?? 1, 0, 1);
            if (OneColour(Text(from, "widgetBorderColor"), dark, text: true) is { } border)
            {
                look["borderColours"] = Node(border);
            }
        }

        foreach (var (was, now) in ((string, string)[])[("widgetStartupAnimation", "introAnimation"), ("widgetTransitionAnimation", "transitionAnimation"), ("widgetUnlockAnimation", "unlockAnimation")])
        {
            // Older files have a switch here: on was the scale.
            var style = Flag(from, was) is { } on ? (on ? IntroAnimation.Scale : IntroAnimation.None) : Named<IntroAnimation>(Text(from, was));
            if (style is { } animation)
            {
                look[now] = animation.ToString();
            }

            Take(was + "Ms", now + "Ms", 500);
        }

        return look;

        void Take(string was, string now, double unchosen)
        {
            if (Number(from, was) is { } value && Math.Abs(value - unchosen) > 0.001)
            {
                look[now] = value;
            }
        }
    }

    /// <summary>[S-24715] The language, and what each clock, calendar and weather had of its own and is one word for the app now: the first one's.</summary>
    private static JsonObject Preferences(JsonObject design, ThemiaOneWidgets widgets)
    {
        var region = new JsonObject();
        if (widgets.Clock is { } clock)
        {
            region["clock"] = clock.ToString();
        }

        if (widgets.WeekStart is { } week)
        {
            region["weekStart"] = week.ToString();
        }

        if (widgets.Temperature is { } temperature)
        {
            region["temperature"] = temperature.ToString();
        }

        var preferences = new JsonObject { ["region"] = region };
        AppLanguage? language = Text(design, "language") switch
        {
            "en" => AppLanguage.English,
            "de" => AppLanguage.German,
            "es" => AppLanguage.Spanish,
            "fr" => AppLanguage.French,
            "it" => AppLanguage.Italian,
            "pt" => AppLanguage.Portuguese,
            "pl" => AppLanguage.Polish,
            "ja" => AppLanguage.Japanese,
            "zh" => AppLanguage.Chinese,
            _ => null,
        };
        if (language is { } spoken)
        {
            preferences["language"] = spoken.ToString();
        }

        return preferences;
    }

    /// <summary>
    /// [S-24716] Which view each display showed, the views its bar offered and the size of everything. Themia 1 knew a display by its
    /// device path, as this app does in lower case; the ordinals of its older files (<c>\\.\DISPLAY1</c>) name no display for good.
    /// </summary>
    private static void Displays(JsonObject from, JsonObject design, HashSet<string> views, JsonObject document)
    {
        var (shown, bars, scales) = (new JsonObject(), new JsonObject(), new JsonObject());
        foreach (var (path, view) in from["monitorScreenMap"] as JsonObject ?? [])
        {
            if (DisplayIdentity.Resolve(path, string.Empty) is { Resolved: true } display && view is JsonValue v && v.TryGetValue<string>(out var id) && views.Contains(id))
            {
                shown[display.Id] = id;
                if (Number(design, "uiScale") is { } scale && Math.Abs(scale - 1) > 0.001)
                {
                    scales[display.Id] = scale;
                }
            }
        }

        foreach (var (path, list) in from["monitorVisibleScreensMap"] as JsonObject ?? [])
        {
            var offered = (list as JsonArray ?? []).OfType<JsonValue>().Select(v => v.TryGetValue<string>(out var id) ? id : null).OfType<string>().Where(views.Contains).Distinct().ToList();
            if (DisplayIdentity.Resolve(path, string.Empty) is { Resolved: true } display && offered.Count > 0 && offered.Count < views.Count)
            {
                bars[display.Id] = new JsonObject { ["visibleViews"] = List(offered) };
            }
        }

        document["monitorViews"] = shown;
        document["viewBars"] = bars;
        document["monitorScales"] = scales;
    }

    /// <summary>A member of a closed set by its name in Themia 1, which wrote them small; null for no member.</summary>
    internal static T? Named<T>(string? name)
        where T : struct, Enum
        => name is { Length: > 0 } && char.IsLetter(name[0]) && Enum.TryParse<T>(name, ignoreCase: true, out var value) && Enum.IsDefined(value) ? value : null;
}
