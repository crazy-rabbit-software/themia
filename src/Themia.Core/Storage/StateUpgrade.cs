using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Storage;

/// <summary>[S-24566] A drawing an older state file held in its widget.</summary>
/// <param name="Id">Its id in the drawings' store.</param>
/// <param name="Title">The user's name for that scratchpad; null: they gave it none.</param>
/// <param name="Content">The drawing as the store keeps one.</param>
public sealed record KeptDrawing(string Id, string? Title, string Content);

/// <summary>
/// [S-24050] The state file of Themia 1.0.1, the version in the Microsoft Store since 2026-12-07, turned into the shape of
/// this build: the one upgrade step there is. 1.0.1 wrote schema 1; schemas 2 and 3 were never in a release and stay refused.
/// It works on the parsed JSON, before anything else reads it (<see cref="StateDocument.Parse"/>), and touches no file: what
/// it leaves is an ordinary document of <see cref="AppState.CurrentSchemaVersion"/>, which the passes after it clean,
/// read and repair as any other. What is malformed is left as it stands for them to judge.
/// <para>
/// Pinned by a file 1.0.1's own code wrote (<c>tests/Themia.Modules.Tests/Fixtures/state-1.0.1.json</c>). When a released
/// shape changes again, the next step goes after this one and gets a frozen file of its own ([S-1050]).
/// </para>
/// </summary>
internal static class StateUpgrade
{
    /// <summary>[S-24050] The schema number Themia 1.0.1 wrote.</summary>
    public const int Release101 = 1;

    /// <summary>
    /// [S-24050] Turn <paramref name="document"/>, if 1.0.1 wrote it, into the current schema in place. Returns what it did
    /// that a user could notice, one line each, or null for a document of any other version, which it does not touch.
    /// </summary>
    public static List<string>? FromRelease101(JsonNode? document)
    {
        if (document is not JsonObject root || Number(root, "schemaVersion") != Release101)
        {
            return null;
        }

        var notes = new List<string>();
        root["schemaVersion"] = AppState.CurrentSchemaVersion;
        var preferences = root["preferences"] as JsonObject;

        // [S-12950] Locked is what the desktop is now, outside edit mode: the setting is not one any more.
        preferences?.Remove("lockWidgets");

        var views = Objects(root["views"]).ToList();
        foreach (var view in views)
        {
            UpgradeWidgets(view, preferences, notes);
        }

        UpgradeColours(root["design"] as JsonObject, views);

        var grids = GridFinder.Find(views, IconCell(preferences));
        for (var i = 0; i < views.Count; i++)
        {
            Arrange(views[i], grids[i], notes);
        }

        notes.Insert(0, $"a state file of Themia 1.0.1 (schema {Release101}) upgraded to schema {AppState.CurrentSchemaVersion}");
        return notes;
    }

    /// <summary>
    /// [S-24432] The desktop's icon size and layout were one setting of the whole app, in 1.0.1 and in every build until 2026-12-26;
    /// each view has its own now ([S-24430]). A file that still names the one gives it to every view that names none of its own, so
    /// the desktop looks as it did. Works on a file of any schema this build reads (the number did not change with the keys);
    /// returns what it did, or null where the file names neither.
    /// </summary>
    public static string? GiveViewsTheIconLook(JsonNode? document)
    {
        if (document is not JsonObject root || root["preferences"] is not JsonObject preferences)
        {
            return null;
        }

        var given = new List<string>();
        foreach (var (was, now) in ((string, string)[])[("desktopIconSize", "iconSize"), ("desktopIconLayout", "iconLayout")])
        {
            if (!preferences.TryGetPropertyValue(was, out var value))
            {
                continue;
            }

            preferences.Remove(was);
            if (value is null)
            {
                continue;
            }

            foreach (var view in Objects(root["views"]).Where(v => !v.ContainsKey(now)))
            {
                view[now] = value.DeepClone();
            }

            given.Add($"{now} {value.ToJsonString()}");
        }

        return given.Count == 0 ? null : $"the desktop icons' look is each view's own now: every view got {string.Join(", ", given)}";
    }

    /// <summary>
    /// [S-24805] Until 2.2.0 a view showed the desktop icons chosen for it; every view shows them all now ([S-24800]). A display that
    /// shows a view with no icon at all starts with its icons switched off ([S-24803]), so what the user left empty stays empty. The
    /// file says it is of that time by not naming the displays without icons, which every file since does. The keys that went with it
    /// (a view's new icons, the stand-ins of an unplugged display) are taken out. Works on a file of any schema this build reads;
    /// returns what it did, or null.
    /// </summary>
    public static string? HideIconsWhereNoneWere(JsonNode? document)
    {
        if (document is not JsonObject root || root["views"] is not JsonArray || root.ContainsKey(WithoutIcons))
        {
            return null;
        }

        var views = Objects(root["views"]).ToList();
        foreach (var view in views)
        {
            view.Remove("newIcons");
        }

        var desktop = root["desktop"] as JsonObject;
        desktop?.Remove("fallbacks");

        // With nothing known on the desktop there was nothing to leave off a view.
        if (desktop?["known"] is not JsonArray { Count: > 0 })
        {
            return null;
        }

        var bare = views.Where(view => !Objects(view["widgets"]).Any(w => Text(w["config"] as JsonObject, "kind") == "desktopItem"))
            .Select(view => Text(view, "id")).OfType<string>().ToHashSet(StringComparer.Ordinal);
        var displays = (root["monitorViews"] as JsonObject)?.Where(shown => shown.Value is JsonValue value && value.TryGetValue(out string? id) && bare.Contains(id))
            .Select(shown => shown.Key).ToList() ?? [];
        if (displays.Count == 0)
        {
            return null;
        }

        root[WithoutIcons] = new JsonArray([.. displays.Select(id => (JsonNode)id)]);
        return $"every view shows the desktop's icons now: switched off on {displays.Count} display(s) whose view had none";
    }

    private const string WithoutIcons = "displaysWithoutIcons";

    /// <summary>
    /// [S-24566] Until 2026-12-26 a scratchpad's drawing was in its widget's config, in 1.0.1 too; each is a document of its own now ([S-24565]) and the
    /// widget names it. Every drawing, and every scratchpad the user gave a name, leaves its config for the list returned, stroke for stroke as
    /// it is in the file. Its id is made from the widget and what is drawn, so the same file read again (a start that did not get to save) names the same
    /// drawing and never makes a second one. An empty unnamed pad has nothing to keep: its widget starts a drawing as a new one does.
    /// </summary>
    public static IReadOnlyList<KeptDrawing> MoveDrawingsOut(JsonNode? document)
    {
        var kept = new List<KeptDrawing>();
        foreach (var widget in Objects((document as JsonObject)?["views"]).SelectMany(v => Objects(v["widgets"])))
        {
            if (widget["config"] is not JsonObject config || Text(config, "kind") != "scratchpad" || config.ContainsKey("drawingId"))
            {
                continue;
            }

            var body = new JsonObject();
            foreach (var key in (string[])["strokes", "shape", "across"])
            {
                if (config[key] is { } value)
                {
                    config.Remove(key);
                    body[key] = value;
                }
            }

            var title = Text(config["head"] as JsonObject, "title");
            (config["head"] as JsonObject)?.Remove("title");
            var named = !string.IsNullOrWhiteSpace(title);
            if (body["strokes"] is not JsonArray { Count: > 0 } && !named)
            {
                continue;
            }

            var content = body.ToJsonString();
            var id = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{Text(widget, "id")}\n{title}\n{content}")).AsSpan(0, 16));
            config["drawingId"] = id;
            if (kept.All(k => k.Id != id))
            {
                kept.Add(new KeptDrawing(id, named ? title : null, content));
            }
        }

        return kept;
    }

    // ---- The colours ---------------------------------------------------------------------------------------------

    /// <summary>
    /// [S-24346] 1.0.1 held one colour where there is a light and a dark one now ([S-24340]): it goes to the side it was made
    /// for, the mode the user had set, and with Windows' the side its text reads on; the other side then follows it. A
    /// design that was one of the styles gets that style's two sides, so it still is it.
    /// </summary>
    private static void UpgradeColours(JsonObject? design, IEnumerable<JsonObject> views)
    {
        bool? set = Text(design, "theme") switch { "Dark" => true, "Light" => false, _ => null };
        foreach (var holder in views.SelectMany(v => Objects(v["widgets"])).Prepend(design).OfType<JsonObject>())
        {
            foreach (var name in (string[])["background", "itemBackground"])
            {
                if (holder[name] is JsonObject fill)
                {
                    Pair(fill, "colour", "colours", text: false);
                }
            }

            Pair(holder, "itemTextColor", "itemTextColours", text: true);
        }

        if (design is null)
        {
            return;
        }

        Pair(design, "primaryColor", "accentColours", text: false);
        Pair(design, "borderColor", "borderColours", text: true);
        if (set is not { } mode)
        {
            return;
        }

        foreach (var look in DesignPresets.All.Select(p => p.Values).Where(v => v.Background.Kind == FillKind.Colour))
        {
            if (Side(design["background"] as JsonObject, "colours") == look.Background.Colours.Own(mode)
                && Side(design, "accentColours") == look.Accent.Own(mode) && Side(design, "borderColours") == look.Border.Own(mode))
            {
                design["background"]!["colours"] = Node(look.Background.Colours);
                design["accentColours"] = Node(look.Accent);
                design["borderColours"] = Node(look.Border);
            }
        }

        string Side(JsonObject? holder, string key) => Text(holder?[key] as JsonObject, mode ? "dark" : "light") ?? string.Empty;

        // A light colour is a light card, but a dark mode's text.
        void Pair(JsonObject holder, string was, string now, bool text)
        {
            var hex = HexColor.Normalise(Text(holder, was));
            holder.Remove(was);
            if (OneColour(hex, set, text) is { } pair)
            {
                holder[now] = Node(pair);
            }
        }
    }

    /// <summary>
    /// [S-24346] The light and the dark side of one colour: it is the side of the mode it was made for (<paramref name="dark"/>), with
    /// Windows' (null) the side its text reads on, and the other follows it. Null for what is no colour.
    /// </summary>
    internal static ColourPair? OneColour(string? colour, bool? dark, bool text)
        => HexColor.TryParse(colour, out var r, out var g, out var b)
            ? ColourPair.None.With(dark ?? ReadableColour.OfText(new RgbColor(r, g, b), dark: true) >= ReadableColour.Text != text, HexColor.Normalise(colour))
            : null;

    internal static JsonObject Node(ColourPair pair) => new() { ["light"] = pair.Light, ["dark"] = pair.Dark };

    // ---- The views' geometry ---------------------------------------------------------------------------------------

    /// <summary>
    /// [S-24052] 1.0.1 kept a box on each widget, as fractions of the whole monitor; the view now has one arrangement of whole
    /// cells, counted from the corner of the visible desktop ([S-19100], [S-20890]). Every edge goes to its nearest line, so
    /// a box moves by less than a cell and two that shared an edge still do. A widget whose box cannot be read gets none: the
    /// load lays it at its natural size.
    /// </summary>
    private static void Arrange(JsonObject view, (GridSpace Grid, FracRect? Area) on, List<string> notes)
    {
        var (grid, area) = on;
        var boxes = new JsonArray();
        foreach (var widget in Objects(view["widgets"]))
        {
            if (Text(widget, "id") is { } id && RectOf(widget) is { } rect)
            {
                var cells = GridBoxes.Cells(FromCorner(rect, area), grid).Box;
                boxes.Add((JsonNode)new JsonObject { ["id"] = id, ["column"] = cells.X, ["row"] = cells.Y, ["columns"] = cells.W, ["rows"] = cells.H });
            }

            foreach (var key in (string[])["x", "y", "w", "h"])
            {
                widget.Remove(key);
            }
        }

        var arrangement = new JsonObject { ["grid"] = Cells(grid.Cols, grid.Rows) };
        if (area is { } visible)
        {
            arrangement["area"] = Cells(Math.Max(1, GridSpace.Down(visible.W * grid.Cols)), Math.Max(1, GridSpace.Down(visible.H * grid.Rows)));
        }

        arrangement["boxes"] = boxes;
        view["arrangement"] = arrangement;
        view.Remove("workArea");

        view.Remove("desktopIcons");
        notes.Add($"view '{Text(view, "name")}': its {boxes.Count} box(es) put on a grid of {grid.Cols} x {grid.Rows} cells");
    }

    internal static JsonObject Cells(int columns, int rows) => new() { ["columns"] = columns, ["rows"] = rows };

    /// <summary>A box counted from the visible desktop's corner, not the monitor's.</summary>
    private static FracRect FromCorner(FracRect rect, FracRect? area) => area is { } a ? rect with { X = rect.X - a.X, Y = rect.Y - a.Y } : rect;

    /// <summary>The visible part of the monitor a view was laid out on, if the file names a usable one.</summary>
    private static FracRect? AreaOf(JsonObject view)
        => view["workArea"] is JsonObject area && RectOf(area) is { } a && a.X >= 0 && a.Y >= 0 && a.Right <= 1.001 && a.Bottom <= 1.001 ? a : null;

    private static FracRect? RectOf(JsonObject from)
        => Number(from, "x") is { } x && Number(from, "y") is { } y && Number(from, "w") is { } w && Number(from, "h") is { } h
            && Math.Abs(x) <= 8 && Math.Abs(y) <= 8 && w is > 0 and <= 8 && h is > 0 and <= 8
            ? new FracRect(x, y, w, h)
            : null;

    private static SizeDip IconCell(JsonObject? preferences)
        => DesktopCell.Grid(
            Enum.TryParse<DesktopIconSize>(Text(preferences, "desktopIconSize"), out var size) && Enum.IsDefined(size) ? size : DesktopIconSize.Medium,
            Enum.TryParse<DesktopIconLayout>(Text(preferences, "desktopIconLayout"), out var layout) && Enum.IsDefined(layout) ? layout : DesktopIconLayout.Below);

    /// <summary>
    /// [S-24053] Which grid each view was laid on. 1.0.1 did not write the size of the screen, and needed it for nothing but
    /// whole cells: its grid was the screen's DIPs over ten, rounded, each way. The boxes still tell: they stand on its lines.
    /// So every screen there commonly is gets a score: the desktop icons whose size is an icon's there, then the box edges
    /// on its lines, then whether what the visible area leaves out is a taskbar there. A screen nobody lists is found by its
    /// lines alone. Where two are as good the one most of the file's views may have been laid on wins, else the more common. A wrong pick
    /// costs less than a cell a box: a view of another screen's grid is shown scaled ([S-20891]).
    /// </summary>
    internal static class GridFinder
    {
        /// <summary>Monitors in physical pixels, the common ones first.</summary>
        private static readonly (int W, int H)[] Panels =
        [
            (1920, 1080), (2560, 1440), (3840, 2160), (1920, 1200), (2560, 1600), (1366, 768), (2880, 1800), (3440, 1440), (2256, 1504), (2880, 1920),
            (1600, 900), (1680, 1050), (1440, 900), (1280, 720), (1280, 800), (1280, 1024), (1360, 768), (2736, 1824), (3000, 2000), (2496, 1664),
            (3200, 2000), (3200, 1800), (3072, 1920), (3456, 2160), (2240, 1400), (2160, 1440), (2400, 1600), (1920, 1280), (2560, 1080), (3840, 1600),
            (3840, 1080), (5120, 1440), (5120, 2160), (5120, 2880), (3840, 2400), (6016, 3384), (7680, 4320), (1600, 1200), (1024, 768), (2048, 1152),
        ];

        private static readonly double[] Scales = [1, 1.25, 1.5, 1.75, 2, 2.25, 2.5, 3, 3.5];

        /// <summary>The taskbar's height in DIPs: Windows 11's, and 10's.</summary>
        internal static readonly double[] Taskbars = [48, 40];

        internal readonly record struct Screen(double W, double H)
        {
            public GridSpace Grid => new(Math.Max(1, (int)Math.Round(W / 10)), Math.Max(1, (int)Math.Round(H / 10)));
        }

        private readonly record struct Score(int Icons, int Edges, int Taskbar) : IComparable<Score>
        {
            public int CompareTo(Score other) => (Icons, Edges, Taskbar).CompareTo((other.Icons, other.Edges, other.Taskbar));
        }

        internal static readonly Lazy<IReadOnlyList<Screen>> Known = new(() =>
        [
            .. Panels.SelectMany(p => Scales.Select(s => new Screen(p.W / s, p.H / s))).Where(s => s.W >= 640 && s.H >= 480),
            .. Panels.SelectMany(p => Scales.Select(s => new Screen(p.H / s, p.W / s))).Where(s => s.W >= 480 && s.H >= 640),
        ]);

        public static List<(GridSpace Grid, FracRect? Area)> Find(IReadOnlyList<JsonObject> views, SizeDip icon)
        {
            var found = views.Select(v => (Area: AreaOf(v), Best: Best(v, icon))).ToList();
            var tally = found.SelectMany(f => f.Best).GroupBy(g => g).ToDictionary(g => g.Key, g => g.Count());
            var usual = tally.Count == 0 ? Arrangement.DesignGrid : tally.MaxBy(t => t.Value).Key;
            return [.. found.Select(f => (f.Best.Count == 0 ? usual : f.Best.MaxBy(g => tally[g]), f.Area))];
        }

        /// <summary>The grids a view's boxes fit best, in the order the screens are common; none for a view that says nothing.</summary>
        private static List<GridSpace> Best(JsonObject view, SizeDip icon)
        {
            var area = AreaOf(view);
            var (across, down) = (new List<double[]>(), new List<double[]>());
            var icons = new List<FracRect>();
            foreach (var widget in Objects(view["widgets"]))
            {
                if (RectOf(widget) is not { } rect)
                {
                    continue;
                }

                Edges(across, rect.X, rect.Right, area?.X ?? 0, area?.Right ?? 1);
                Edges(down, rect.Y, rect.Bottom, area?.Y ?? 0, area?.Bottom ?? 1);
                if (Text(widget["config"] as JsonObject, "kind") == "desktopItem")
                {
                    icons.Add(rect);
                }
            }

            if (across.Count + down.Count == 0 && area is null)
            {
                return [];
            }

            var screens = Known.Value.ToList();
            foreach (var (w, h) in icons.Select(i => (i.W, i.H)).Distinct())
            {
                // An icon is a known number of cells: its fraction of the screen gives the screen, to the cell it was rounded up by.
                screens.AddRange(from dw in (int[])[0, 1] from dh in (int[])[0, 1]
                                 select new Screen(Math.Round((GridSpace.Up(icon.Width / 10) + dw) / w) * 10, Math.Round((GridSpace.Up(icon.Height / 10) + dh) / h) * 10));
            }

            screens.Add(new Screen(Finest(across) * 10, Finest(down) * 10));
            var scored = screens.Where(s => GridBoxes.IsSane(s.Grid))
                .Select(s => (s.Grid, Score: new Score(icons.Count(i => IsIcon(i, s, icon)), OnLines(across, s.Grid.Cols) + OnLines(down, s.Grid.Rows), Bar(area, s) ? 1 : 0)))
                .ToList();
            var best = scored.Max(s => s.Score);
            return best == default ? [] : [.. scored.Where(s => s.Score.CompareTo(best) == 0).Select(s => s.Grid).Distinct()];
        }

        /// <summary>
        /// The two edges of a box on one axis, each as the fractions it may stand on a line by: from the monitor's corner, or
        /// from the visible area's, where 1.0.1 held a box against it. An edge on the monitor's or the area's own says nothing.
        /// </summary>
        private static void Edges(List<double[]> into, double from, double to, double start, double end)
        {
            foreach (var edge in (double[])[from, to])
            {
                if (!((double[])[0, 1, start, end]).Any(e => Math.Abs(edge - e) < 1e-9))
                {
                    into.Add(start > 0 ? [edge, edge - start] : [edge]);
                }
            }
        }

        private static int OnLines(List<double[]> edges, int lines)
            => edges.Count(e => e.Any(at => Math.Abs((at * lines) - Math.Round(at * lines)) <= 1e-6));

        /// <summary>The fewest lines, of a screen's, the most edges stand on.</summary>
        private static int Finest(List<double[]> edges) => Enumerable.Range(64, 705).MaxBy(n => OnLines(edges, n));

        private static bool IsIcon(FracRect box, Screen screen, SizeDip icon)
        {
            var grid = screen.Grid;
            return Math.Abs((box.W * grid.Cols) - GridSpace.Up(icon.Width / screen.W * grid.Cols)) <= 1e-6
                && Math.Abs((box.H * grid.Rows) - GridSpace.Up(icon.Height / screen.H * grid.Rows)) <= 1e-6;
        }

        /// <summary>Whether what <paramref name="area"/> leaves of <paramref name="screen"/> is one taskbar.</summary>
        private static bool Bar(FracRect? area, Screen screen)
            => area is { } a && Taskbars.Any(t => Math.Abs(((1 - a.W) * screen.W) + ((1 - a.H) * screen.H) - t) < 0.75);
    }

    // ---- The widgets -----------------------------------------------------------------------------------------------

    /// <summary>
    /// [S-24054] [S-24055] The widgets of a view: one of a kind that went becomes the kind that shows the same thing today, and
    /// a setting that was renamed or became another keeps what the user chose. A kind that became a choice of another by a merge the
    /// kinds themselves declare (<see cref="KindMerges"/>) is that pass's, and a kind nothing stands for is dropped by the
    /// load, by name ([S-1900]): the Character and the Divider.
    /// </summary>
    private static void UpgradeWidgets(JsonObject view, JsonObject? preferences, List<string> notes)
    {
        foreach (var widget in Objects(view["widgets"]))
        {
            if (widget["config"] is not JsonObject config || Text(config, "kind") is not { } kind)
            {
                continue;
            }

            if (Successor(kind, config) is { } next)
            {
                widget["config"] = next;
                notes.Add($"{kind} '{Text(widget, "id")}' in view '{Text(view, "name")}' became {Text(next, "kind")}");
                config = next;
                kind = Text(next, "kind")!;
            }

            Settings(kind, config, widget, preferences);
        }
    }

    private static readonly string[] Place = ["latitude", "longitude", "locationName", "useDeviceLocation"];
    private static readonly string[] Calendars = ["accountIds", "calendars", "calendarColors", "showBirthdays"];
    private static readonly string[] Currencies = ["baseCurrency", "quoteCurrency"];
    private static readonly string[] Symbol = ["symbol", "market", "displayName"];

    /// <summary>[S-24054] The config of the kind that stands in for one of <paramref name="kind"/>, with what carries over; null for a kind that is still there, or for another pass.</summary>
    private static JsonObject? Successor(string kind, JsonObject from)
    {
        switch (kind)
        {
            case "batteryCharge": return To("battery", from);
            case "cpuLoad": return To("cpu", from);
            case "cpuCores":
                var cores = To("cpu", from);
                cores["processors"] = true;
                return cores;
            case "gpuLoad": return To("gpu", from, "adapter");
            case "memoryInUse": return To("memory", from);
            case "driveActivity": return To("disk", from, "drive");
            case "exchangeRate": return Rate(from);
            case "exchangeHistory": return Rate(from, "chart");
            case "stockHistory": return To("stock", from, [.. Symbol, "range", "chart", "showExtendedHours"]);
            case "metrics": return Metric(from);
            case "weekPlanner": return To("calendarWeek", from, Calendars);
            case "meetings": return Moved(To("calendarAgenda", from, [.. Calendars, "days"]), "days", "agendaDays");
            case "screenTimeDonut": return With(To("screenTimeApps", from, "period"), "style", "gauge");
            case "screenTimeChart": return With(To("screenTime", from), "style", Text(from, "style") == "calendar" ? "month" : "days");
            case "habitTracker" when Text(from, "style") == "heatmap":
                return With(To("habitHistory", from, "listId", "period", "customMinutes"), "style", Flag(from, "perHabit") == true ? "rows" : "squares");
            case "calendar":
                return Text(from, "style") switch
                {
                    "week" => To("calendarWeek", from, [.. Calendars, "weekFrom"]),
                    "day" => To("calendarDay", from, Calendars),
                    "agenda" => To("calendarAgenda", from, [.. Calendars, "agendaCount", "agendaDays"]),
                    "year" => To("calendarYear", from, [.. Calendars, "yearNumbers"]),
                    _ => null,
                };
            default: return null;
        }
    }

    private static JsonObject Rate(JsonObject from, params string[] more) => With(To("stock", from, [.. Currencies, .. more]), "shows", "exchangeRate");

    /// <summary>
    /// [S-24054] The Metric widget drew any one reading; each has a widget of its own now. The two air indexes and nitrogen
    /// dioxide, which has none, become Air quality, on the scale the index was of; the hours of sun become the daylight.
    /// </summary>
    private static JsonObject? Metric(JsonObject from)
        => Text(from, "metric") switch
        {
            "cpu" => To("cpu", from),
            "gpu" => Moved(To("gpu", from, "gpuAdapter"), "gpuAdapter", "adapter"),
            "memory" => To("memory", from),
            "drive" => To("disk", from, "scope", "drive"),
            "network" => To("network", from, "adapter", "adapterName"),
            "ping" => Text(from, "host") is { Length: > 0 } ? To("ping", from, "host") : To("ping", from),
            "battery" => To("battery", from),
            "temperature" => To("weatherTemperature", from, Place),
            "feelsLike" => To("weatherFeelsLike", from, Place),
            "precipitation" or "snowfall" or "precipitationChance" => To("weatherPrecipitation", from, Place),
            "wind" => To("weatherWind", from, Place),
            "humidity" => To("weatherHumidity", from, Place),
            "pressure" => To("weatherPressure", from, Place),
            "uv" => To("weatherUv", from, Place),
            "cloudCover" => To("weatherCloudCover", from, Place),
            "sunshine" => Number(from, "latitude") is null || Number(from, "longitude") is null
                ? To("daylight", from, "useDeviceLocation")
                : Moved(To("daylight", from, Place), "locationName", "place"),
            "aqi" => With(To("airQuality", from, Place), "scale", "European"),
            "usAqi" => With(To("airQuality", from, Place), "scale", "Us"),
            "no2" => To("airQuality", from, Place),
            "pm25" => To("airPm25", from, Place),
            "pm10" => To("airPm10", from, Place),
            "ozone" => To("airOzone", from, Place),
            "pollen" => To("airPollen", from, Place),
            "pollenAlder" => To("airAlder", from, Place),
            "pollenBirch" => To("airBirch", from, Place),
            "pollenGrass" => To("airGrass", from, Place),
            "pollenMugwort" => To("airMugwort", from, Place),
            "pollenOlive" => To("airOlive", from, Place),
            "pollenRagweed" => To("airRagweed", from, Place),
            "stock" => To("stock", from, Symbol),
            "exchangeRate" => Rate(from),
            _ => null,
        };

    /// <summary>
    /// [S-24055] What the user chose under another name. A switch of 1.0.1 for a part of a widget is that part in the list of
    /// the hidden ones now. A setting with nothing to become is left, for the load to drop by name.
    /// </summary>
    private static void Settings(string kind, JsonObject config, JsonObject widget, JsonObject? preferences)
    {
        switch (kind)
        {
            case "fence":
                Fence(config, widget, preferences);
                break;
            case "tasks":
                Tasks(config);
                break;
            case "music" when config["shows"] is JsonArray shows:
                config["hiddenParts"] = List(((string[])["cover", "title", "artist", "album", "elapsed", "bar", "length", "previous", "playPause", "next"])
                    .Where(p => !shows.Any(s => s is JsonValue v && v.TryGetValue<string>(out var name) && string.Equals(name, p, StringComparison.OrdinalIgnoreCase))));
                config.Remove("shows");
                break;
            case "clock":
                Parts(config, "hiddenParts", ("showSeconds", "seconds"));
                break;
            case "calendarYear":
                Parts(config, "hiddenParts", ("yearNumbers", "dayNumbers"));
                break;
            case "calendar" when Text(config, "monthEvents") == "Chips":
                config["style"] = "events";
                config.Remove("monthEvents");
                break;
            case "clipboard":
                Parts(config, "hiddenParts", ("showTimestamp", "timestamp"));
                break;
            case "rss":
                Parts(config, "hiddenParts", ("showSource", "source"), ("showPreview", "preview"), ("showDate", "date"));
                break;
            case "scratchpad":
                Parts(config, "hiddenParts", ("showTools", "tools"));
                break;
            case "folder":
                Parts(config, "hiddenParts", ("showPath", "path"), ("showDate", "date"));
                Renamed(config, "icons", "grid");
                break;
            case "bluetooth":
                Parts(config, "hiddenDetails", ("showConnection", "connection"), ("showSignal", "signal"));
                break;
            case "meeting":
                Parts(config, "hiddenDetails", ("showPlace", "place"), ("showOrganizer", "organizer"));
                break;
            case "email":
                Parts(config, "hiddenDetails", ("showPreview", "preview"));
                NotChosen(config, "Note");
                break;
            case "notifications":
                NotChosen(config, "Note");
                break;
            case "contacts":
                NotChosen(config, "End");
                break;
            case "drive" or "usbStick" or "networkDrive":
                Renamed(config, "ring", "gauge");
                break;
            case "airQuality":
                Renamed(config, "number", "bar");
                break;
            case "quickToggle":
                Renamed(config, "tile", "button");
                Renamed(config, "round", "filled");
                break;
            case "habitTracker":
                Renamed(config, "dots", "week");
                Renamed(config, "checklist", "list");
                break;
            case "screenTime" when Text(config, "period") == "Month":
                config["style"] = "month";
                config.Remove("period");
                break;
        }
    }

    /// <summary>
    /// [S-24056] A fence. 1.0.1 made a rolled-up one's box as low as its title and kept the open height beside it; the box is
    /// the open one now, and rolled up is a word of its title bar's ([S-20160]). Its icons were of the desktop's size and layout,
    /// which are the fence's own today ([S-19950]).
    /// </summary>
    private static void Fence(JsonObject config, JsonObject widget, JsonObject? preferences)
    {
        var up = Flag(config, "rolledUp") == true;
        if (up && Number(config, "openHeight") is > 0 and var open)
        {
            widget["h"] = open;
        }

        config["head"] = new JsonObject { ["rollUp"] = Flag(config, "rollUpOnClick") ?? true, ["rolledUp"] = up };
        foreach (var key in (string[])["rolledUp", "openHeight", "rollUpOnClick", "hoverPeek"])
        {
            config.Remove(key);
        }

        foreach (var (from, to) in ((string, string)[])[("desktopIconSize", "iconSize"), ("desktopIconLayout", "iconLayout")])
        {
            if (Text(preferences, from) is { } look)
            {
                config[to] = look;
            }
        }
    }

    /// <summary>[S-24055] Tasks showed one list of one account, or one of this PC's; it shows several of either now ([S-20040]).</summary>
    private static void Tasks(JsonObject config)
    {
        if (Text(config, "accountId") is { Length: > 0 } account)
        {
            config["accountIds"] = List([account]);
            if (Text(config, "listId") is { Length: > 0 } list)
            {
                config["lists"] = new JsonObject { [account] = List([list]) };
            }
        }

        if (Text(config, "localListId") is { Length: > 0 } local)
        {
            config["localListIds"] = List([local]);
        }

        foreach (var key in (string[])["accountId", "listId", "localListId"])
        {
            config.Remove(key);
        }

        Parts(config, "hiddenParts", ("showDueDate", "dueDate"));
    }

    /// <summary>The switches of a widget's parts as the list of its hidden ones; a config with none of them keeps the new default.</summary>
    private static void Parts(JsonObject config, string list, params (string Switch, string Part)[] parts)
    {
        var hidden = parts.Where(p => Flag(config, p.Switch) == false).Select(p => p.Part).ToList();
        if (parts.Any(p => Flag(config, p.Switch) is not null))
        {
            config[list] = List(hidden);
        }

        foreach (var (name, _) in parts)
        {
            config.Remove(name);
        }
    }

    /// <summary>1.0.1 wrote the parts a kind hides on a new card too: that list is nobody's choice, so today's default stands.</summary>
    private static void NotChosen(JsonObject config, string part)
    {
        if (config["hiddenParts"] is JsonArray { Count: 1 } hidden && hidden[0] is JsonValue only && only.TryGetValue<string>(out var name)
            && string.Equals(name, part, StringComparison.OrdinalIgnoreCase))
        {
            config.Remove("hiddenParts");
        }
    }

    private static void Renamed(JsonObject config, string style, string now)
    {
        if (Text(config, "style") == style)
        {
            config["style"] = now;
        }
    }

    // ---- The JSON --------------------------------------------------------------------------------------------------

    private static JsonObject To(string kind, JsonObject from, params string[] keep)
    {
        var to = new JsonObject { ["kind"] = kind };
        foreach (var key in keep)
        {
            if (from[key] is { } value)
            {
                to[key] = value.DeepClone();
            }
        }

        return to;
    }

    private static JsonObject With(JsonObject config, string key, string value)
    {
        config[key] = value;
        return config;
    }

    private static JsonObject Moved(JsonObject config, string from, string to)
    {
        if (config[from] is { } value)
        {
            config.Remove(from);
            config[to] = value;
        }

        return config;
    }

    internal static JsonArray List(IEnumerable<string> names) => new([.. names.Select(n => (JsonNode?)JsonValue.Create(n))]);

    internal static IEnumerable<JsonObject> Objects(JsonNode? list) => (list as JsonArray ?? []).OfType<JsonObject>();

    internal static string? Text(JsonObject? from, string key)
        => from?[key] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    internal static bool? Flag(JsonObject from, string key)
        => from[key] is JsonValue value && value.TryGetValue<bool>(out var flag) ? flag : null;

    internal static double? Number(JsonObject from, string key)
        => from[key] is JsonValue value && value.TryGetValue<double>(out var number) && double.IsFinite(number) ? number : null;
}
