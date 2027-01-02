using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Themia.Core.Geometry;
using Themia.Core.Habits;
using Themia.Core.Model;
using Themia.Core.Tasks;
using Themia.Core.Widgets;
using Themia.Sdk;
using static Themia.Core.Storage.StateUpgrade;

namespace Themia.Core.Storage;

/// <summary>A widget of this build made from one of Themia 1. No box: the load lays it at its natural size where there is room.</summary>
internal readonly record struct ThemiaOneWidget(string Id, JsonObject Config, CellBox? Box, bool Transparent);

/// <summary>
/// [S-24713] The widgets of a Themia 1 file as the kinds that show the same thing today, with the settings that carry over, and what
/// they held that is not settings any more. A widget that showed several things (graphics cards, countdowns, power buttons, shortcuts)
/// is one widget each now, sharing out its place. One instance reads one file.
/// </summary>
internal sealed class ThemiaOneWidgets(ThemiaOnePlaces? places, IReadOnlyList<KeptNote> oldNotes, List<string> said)
{
    /// <summary>The smallest piece a place is shared out into, in cells; a smaller one could show nothing.</summary>
    private const int LeastWide = 6, LeastHigh = 4;

    /// <summary>The height of a title over what a group or a shortcuts box held, in cells.</summary>
    private const int TitleRows = 3;

    /// <summary>How deep the splits of an app layout are read; the screen has no room for more.</summary>
    private const int DeepestSplit = 16;

    private static readonly byte[] PngStart = [0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A];

    private readonly HashSet<string> _ids = new(StringComparer.Ordinal);
    private readonly List<LocalTaskList> _tasks = [];
    private readonly List<HabitList> _habits = [];
    private readonly List<KeptNote> _notes = [.. oldNotes];
    private readonly List<KeptPicture> _pictures = [];
    private readonly SortedSet<ThemiaOneMissing> _missing = [];
    private bool _notesLost;
    private bool _habitsLost;

    /// <summary>[S-24715] What the first clock, calendar and weather of the file said, one word for the app now.</summary>
    public ClockHours? Clock { get; private set; }

    public FirstWeekday? WeekStart { get; private set; }

    public TemperatureScale? Temperature { get; private set; }

    public static bool IsContainer(string type) => type is "stack" or "tabs" or "group";

    /// <summary>What goes to the stores beside the settings, the file's own <paramref name="pool"/> of task lists first.</summary>
    public ThemiaOneData Data(IReadOnlyList<LocalTaskList> pool) => new()
    {
        TaskLists = [.. pool, .. _tasks.Where(t => pool.All(p => p.Id != t.Id))],
        HabitLists = _habits,
        Notes = _notes,
        Pictures = _pictures,
        Missing = [.. _missing],
        NotesLost = _notesLost,
        HabitsLost = _habitsLost,
    };

    /// <summary>
    /// The widgets that stand in for one, none for one nothing stands for. <paramref name="below"/>: the row the first widget in a group
    /// starts at, so that the group's title stays over it.
    /// </summary>
    public IEnumerable<ThemiaOneWidget> Convert(string id, string type, JsonObject from, CellBox? box, int? below)
    {
        if (type is "help" or "themia" or "stack" or "tabs")
        {
            // Themia 1's own first steps and advertisement; a container's widgets come on their own.
            return [];
        }

        var made = type switch
        {
            "group" => Group(from, box, below),
            "shortcut" => Shortcuts(from, box),
            "countdown" => Each(Objects(from["timers"]).Select(Countdown), () => Of("countdown"), box),
            "stocks" => Each(Objects(from["symbols"]).Select(s => Stock(s, from)), () => Of("stock"), box),
            "gpu" => Each(Numbers(from["gpuIndexes"] ?? from["gpuIndex"]).Select(i => With(Meter("gpu", from, 60), "adapter", i)), () => Meter("gpu", from, 60), box),
            "disk" => Each(Drives(from), () => Of("drives"), box),
            "power" => Each(Names(from["visibleActions"]).Select(a => ThemiaOneImport.Named<PowerAction>(a)).OfType<PowerAction>().Select(a => With(Of("power"), "action", a.ToString())), () => Of("power"), box),
            "sunMoon" => Each([Sky("sun", from), Sky("moon", from)], () => Of("sun"), box),
            _ => One(id, type, from) is { } one ? [(one, box)] : Missing(id, type),
        };

        var transparent = Flag(from, "transparentBg") == true;
        return [.. made.Select(m => new ThemiaOneWidget(NewId(id, type), Headed(m.Config, from), m.Box, transparent))];
    }

    /// <summary>
    /// [S-24713] <paramref name="box"/> shared out into <paramref name="count"/> places in reading order, as near a widget's own shape as their number
    /// allows; none of them a place where they would be too small.
    /// </summary>
    public static CellBox?[] Split(CellBox? box, int count)
    {
        if (count == 1)
        {
            return [box];
        }

        var none = new CellBox?[count];
        if (box is not { } whole || count == 0)
        {
            return none;
        }

        var across = Enumerable.Range(1, count).MinBy(c => Math.Abs(Math.Log((double)whole.W / c / ((double)whole.H / Down(c)) / 1.4)));
        var down = Down(across);
        if (whole.W / across < LeastWide || whole.H / down < LeastHigh)
        {
            return none;
        }

        return [.. Enumerable.Range(0, count).Select(i =>
        {
            var (column, row) = (i % across, i / across);
            var (left, top) = (whole.W * column / across, whole.H * row / down);
            return (CellBox?)new CellBox(whole.X + left, whole.Y + top, (whole.W * (column + 1) / across) - left, (whole.H * (row + 1) / down) - top);
        })];

        int Down(int columns) => (count + columns - 1) / columns;
    }

    // ---- A widget that is one widget -------------------------------------------------------------------------------------

    private JsonObject? One(string id, string type, JsonObject from)
    {
        switch (type)
        {
            case "folder": return Folder(from);
            case "apps": return Apps(from);
            case "onedrive" when places?.OneDrive is { Length: > 0 } drive: return With(Of("folder"), "path", drive);
            case "email": return Email(from);
            case "contacts": return Items(Of("contacts"), from);
            case "calendar": return Calendar(from);
            case "todo": return Tasks(id, from);
            case "rss": return Rss(from);
            case "videoStream": return Video(from);
            case "weatherCurrent": return Weather("weatherNow", from);
            case "weatherForecast": return Weather("weatherForecast", from);
            case "clock": return AClock(from);
            case "gallery": return Gallery(from);
            case "habitTracker": return Habits(id, from);
            case "music": return Music(from);
            case "notes": return Note(id, from);
            case "pomodoro": return Pomodoro(from);
            case "scratchpad": return Scratchpad(from);
            case "quote": return Of("quote");
            case "bluetooth": return Of("bluetooth");
            case "volume": return Of("volume");
            case "battery": return Meter("battery", from, 300);
            case "cpu": return Meter("cpu", from, 60);
            case "ram": return Meter("memory", from, 60);
            case "net": return Meter("network", from, 60);
            case "ping":
                var ping = Meter("ping", from, 1200);
                return Text(from["host"] as JsonObject, "address") is { Length: > 0 } host ? With(ping, "host", host) : ping;
            case "mixer": return Copy(Of("mixer"), from, "groupByApp", "showSystemSounds", "onlyActive");
            case "screentime": return ScreenTime(from);
            case "clipboard": return Number(from, "maxItems") is { } most ? With(Of("clipboard"), "capacity", (int)Math.Clamp(most, ClipboardHistory.MinCapacity, ClipboardHistory.MaxCapacity)) : Of("clipboard");
            case "viewSwitcher":
                var switcher = With(Of("viewSwitcher"), "everyView", false);
                return Flag(from, "iconOnly") == true ? With(switcher, "labels", "IconOnly") : switcher;
            default: return null;
        }
    }

    /// <summary>[S-24894] Its style and the apps that were hidden, each named by its shortcut as the list names it. A hidden category has no counterpart.</summary>
    private JsonObject Apps(JsonObject from)
    {
        var apps = With(Of("apps"), "style", Text(from, "viewMode") is "list" or "compact" ? "list" : "grid");
        if (from["hiddenApps"] is JsonArray hidden)
        {
            apps["hidden"] = new JsonArray([.. Names(hidden).Select(static path => (JsonNode)new JsonObject { ["target"] = path, ["name"] = System.IO.Path.GetFileNameWithoutExtension(path) })]);
        }

        return apps;
    }

    private JsonObject Folder(JsonObject from)
    {
        var folder = Copy(Of("folder"), from, "showHidden");
        var path = Text(from, "path");
        if (string.IsNullOrWhiteSpace(path))
        {
            path = places?.Desktop;
        }

        if (!string.IsNullOrWhiteSpace(path))
        {
            folder["path"] = path;
        }

        var style = Text(from, "viewMode") switch { "details" => "details", "grid" or "icons" => "grid", _ => "list" };
        folder["style"] = style;
        if (Flag(from, "showFileExtension") is { } extensions)
        {
            folder["showExtensions"] = extensions;
        }

        folder["navigation"] = Text(from, "navigationMode") == "navigate" ? "Navigate" : "Explorer";
        folder["clickMode"] = Text(from, "clickMode") == "single" ? "Single" : "Double";
        if (ThemiaOneImport.Named<DesktopIconSize>(Text(from, "gridItemSize")) is { } size)
        {
            folder["iconSize"] = size.ToString();
        }

        // An array, or in older files a switch for each.
        var chosen = from["detailsColumns"] is JsonObject switches ? switches.Where(s => s.Value is JsonValue v && v.TryGetValue<bool>(out var on) && on).Select(s => s.Key) : Names(from["detailsColumns"]);
        var columns = chosen.Select(c => c switch { "size" => "Size", "modified" => "Modified", "type" => "Type", "cloudSync" => "Cloud", "gitStatus" => "Git", "itemCount" => "ItemCount", _ => null }).OfType<string>().Distinct().ToList();
        if (columns.Count > 0)
        {
            folder["columns"] = List(columns);
        }

        return folder;
    }

    private static JsonObject Email(JsonObject from)
    {
        var email = Items(Of("email"), from);
        email["folder"] = Text(from, "folder") switch { "sentitems" => "sentitems", "drafts" => "drafts", "deleteditems" => "deleteditems", "junkemail" => "junkemail", _ => "inbox" };
        if (from["listFields"] is JsonArray fields)
        {
            email["hiddenDetails"] = List(Names(fields).Contains("preview") ? [] : ["preview"]);
        }

        return email;
    }

    /// <summary>The look of a list of mails or people.</summary>
    private static JsonObject Items(JsonObject config, JsonObject from)
    {
        switch (Text(from, "viewMode"))
        {
            case "row" or "details": config["style"] = "table"; break;
            case "grid": config["style"] = "grid"; break;
            case "compact": config["density"] = "Compact"; break;
        }

        return config;
    }

    private JsonObject Calendar(JsonObject from)
    {
        WeekStart ??= ThemiaOneImport.Named<FirstWeekday>(Text(from, "weekStart"));
        var view = Text(from, "defaultView");
        var calendar = Copy(Of(view switch { "week" => "calendarWeek", "day" => "calendarDay", "agenda" => "calendarAgenda", _ => "calendar" }), from, "showBirthdays");
        return view == "agenda" && Number(from, "agendaCount") is >= 1 and var count ? With(calendar, "agendaCount", (int)Math.Min(count, 100)) : calendar;
    }

    private JsonObject Tasks(string id, JsonObject from)
    {
        var tasks = Copy(Of("tasks"), from, "showCompleted");
        var older = ThemiaOneImport.Element(from["localTasks"]);
        if (Text(from, "storageMode") != "local")
        {
            tasks["source"] = "Account";
            return tasks;
        }

        tasks["source"] = "Local";
        var list = Text(from, "localListId");
        if (string.IsNullOrEmpty(list) && older is { } raw)
        {
            // A file from before the lists were shared: the widget held its own.
            var dropped = 0;
            list = "todo-" + id;
            _tasks.Add(new LocalTaskList(list, Title(from) ?? LocalTaskLists.NewListName, LocalTaskLists.ParseTasks(raw, ref dropped)));
            Dropped(dropped, "tasks", id);
        }

        if (!string.IsNullOrEmpty(list))
        {
            tasks["localListIds"] = List([list]);
        }

        return tasks;
    }

    private static JsonObject Rss(JsonObject from)
    {
        // The id of a feed is its address behind a word.
        const string feed = "rss:";
        var urls = Names(from["feedIds"]).Where(i => i.StartsWith(feed, StringComparison.Ordinal)).Select(i => i[feed.Length..]).ToList();
        if (urls.Count == 0 && Text(from, "feedUrl") is { Length: > 0 } one)
        {
            urls.Add(one);
        }

        var rss = Of("rss");
        rss["feeds"] = new JsonArray([.. urls.Distinct().Select(u => (JsonNode?)new JsonObject { ["url"] = u })]);
        rss["hiddenParts"] = List(from["fields"] is JsonArray fields
            ? ((string[])["source", "preview", "date"]).Except(Names(fields))
            : (((string Switch, string Part)[])[("showSource", "source"), ("showSnippet", "preview")]).Where(o => Flag(from, o.Switch) == false).Select(o => o.Part));
        return rss;
    }

    private static JsonObject Video(JsonObject from)
    {
        var video = Copy(Of("videoStream"), from, "url", "paused");
        video["fit"] = (ThemiaOneImport.Named<StreamFit>(Text(from, "fit")) ?? StreamFit.Contain).ToString();
        video["rotation"] = Number(from, "rotation") switch { 90 => "Quarter", 180 => "Half", 270 => "ThreeQuarter", _ => "None" };
        if (Number(from, "refreshSeconds") is >= 0 and var seconds)
        {
            video["refreshSeconds"] = (int)Math.Min(seconds, 300);
        }

        return video;
    }

    private JsonObject Weather(string kind, JsonObject from)
    {
        var weather = Of(kind);
        if (Place(from) is not { } place)
        {
            return weather;
        }

        // Nobody chose a unit on a weather that was never set up.
        Temperature ??= ThemiaOneImport.Named<TemperatureScale>(Text(from, "unit"));
        (weather["latitude"], weather["longitude"], weather["locationName"]) = (place.Latitude, place.Longitude, Text(from, "locationName") ?? string.Empty);
        return weather;
    }

    private static JsonObject Sky(string kind, JsonObject from)
    {
        var sky = Of(kind);
        if (Place(from) is { } place)
        {
            (sky["latitude"], sky["longitude"], sky["place"]) = (place.Latitude, place.Longitude, Text(from, "place") ?? string.Empty);
        }

        return sky;
    }

    private static (double Latitude, double Longitude)? Place(JsonObject from)
        => Number(from, "lat") is >= -90 and <= 90 and var latitude && Number(from, "lon") is >= -180 and <= 180 and var longitude ? (latitude, longitude) : null;

    private JsonObject AClock(JsonObject from)
    {
        Clock ??= Text(from, "format") switch { "24h" => ClockHours.TwentyFour, "12h" => ClockHours.Twelve, _ => null };
        var clock = With(Of("clock"), "style", Text(from, "style") == "analog" ? "analog" : "digital");
        if (Text(from, "timezone") is { Length: > 0 } zone)
        {
            clock["timeZoneId"] = zone;
        }

        // [S-25144] A label that only repeated the city would stay behind when the zone is changed.
        if (Text(from, "customLabel")?.Trim() is { Length: > 0 } name && !string.Equals(name, ZoneCatalog.Find(Text(from, "timezone"))?.City, StringComparison.OrdinalIgnoreCase))
        {
            clock["name"] = name;
        }

        clock["offsetMode"] = Text(from, "offsetMode") switch { "utc" => "Utc", "local" => "Local", _ => "None" };
        clock["hiddenParts"] = List(Flag(from, "showSeconds") == false ? ["seconds"] : []);
        return clock;
    }

    private static JsonObject Gallery(JsonObject from)
    {
        var gallery = Copy(Of("gallery"), from, "path", "filePath", "recursive");
        gallery["source"] = Text(from, "source") switch { "file" => "File", "bing" => "Bing", _ => "Folder" };
        gallery["style"] = Text(from, "mode") == "slideshow" ? "slideshow" : "grid";
        gallery["fit"] = Text(from, "fit") == "contain" ? "Fit" : "Fill";
        if (Number(from, "maxImages") is >= 1 and var most)
        {
            gallery["maxImages"] = (int)Math.Min(most, 10_000);
        }

        if (Number(from, "slideshowInterval") is >= 1 and var seconds)
        {
            gallery["slideshowSeconds"] = (int)Math.Min(seconds, 86_400);
        }

        return gallery;
    }

    private JsonObject Habits(string id, JsonObject from)
    {
        var habits = Of("habitTracker");
        habits["period"] = (ThemiaOneImport.Named<HabitPeriod>(Text(from, "resetPeriod")) ?? HabitPeriod.Daily).ToString();
        if (Number(from, "customMinutes") is >= 1 and var minutes)
        {
            habits["customMinutes"] = (int)Math.Min(minutes, 1_000_000);
        }

        if (from["habits"] is not JsonArray { Count: > 0 } held)
        {
            _habitsLost |= Text(from, "localListId") is { Length: > 0 };
            return habits;
        }

        // A file from before the lists were shared: the widget held its habits, and their ticks beside them by habit.
        var list = new JsonArray([.. Objects(held).Select(h => (JsonNode?)new JsonObject
        {
            ["id"] = h["id"]?.DeepClone(),
            ["name"] = h["name"]?.DeepClone(),
            ["log"] = Text(h, "id") is { } habit && from["log"] is JsonObject log ? log[habit]?.DeepClone() : null,
        })]);
        var dropped = 0;
        var read = new HabitList("habits-" + id, Title(from) ?? HabitLists.NewListName, HabitLists.ParseHabits(ThemiaOneImport.Element(list)!.Value, ref dropped));
        Dropped(dropped, "habits", id);
        _habits.Add(read);
        return With(habits, "listId", read.Id);
    }

    private static JsonObject Music(JsonObject from)
    {
        var music = With(Of("music"), "hideWhenIdle", Text(from, "hideWhenIdle") is "noSession" or "notPlaying" ? Text(from, "hideWhenIdle")! : "never");
        return Flag(from, "showAlbumArt") == false ? With(music, "hiddenParts", List(["cover"])) : music;
    }

    /// <summary>[S-24714] The note a widget names, where its text is to be had; a widget without one starts a note of its own.</summary>
    private JsonObject Note(string id, JsonObject from)
    {
        var notes = Of("notes");
        if (ThemiaOneFolder.NoteId(Text(from, "noteId")) is { } named)
        {
            if (_notes.Any(n => n.Id == named))
            {
                return With(notes, "noteId", named);
            }

            _notesLost = true;
            return notes;
        }

        if (Text(from, "content") is not { Length: > 0 } content)
        {
            return notes;
        }

        // A file from before the notes were files of their own. The id is made from the note, so the same file names the same one again.
        var own = Name(System.Text.Encoding.UTF8.GetBytes($"{id}\n{content}"));
        if (_notes.All(n => n.Id != own))
        {
            _notes.Add(new KeptNote(own, Title(from) ?? string.Empty, content));
        }

        return With(notes, "noteId", own);
    }

    private static JsonObject Pomodoro(JsonObject from)
    {
        var pomodoro = Of("pomodoro");
        pomodoro["phases"] = new JsonArray(Phase("Focus", "workMin", 25), Phase("ShortBreak", "breakMin", 5));
        pomodoro["sound"] = (ThemiaOneImport.Named<AlarmSound>(Text(from, "alarmSound")) ?? AlarmSound.Chime).ToString();
        pomodoro["volume"] = (int)Math.Clamp(Number(from, "alarmVolume") ?? 70, 0, 100);
        return pomodoro;

        JsonNode Phase(string kind, string key, int usual)
            => new JsonObject { ["kind"] = kind, ["minutes"] = (int)Math.Clamp(Number(from, key) ?? usual, 1, 180) };
    }

    /// <summary>
    /// [S-24714] Themia 1 kept a drawing as a picture, this app as its strokes: a drawing there is becomes a picture file, shown by a Gallery
    /// in its place. An empty pad is a new pad with its pen.
    /// </summary>
    private JsonObject Scratchpad(JsonObject from)
    {
        const string png = "data:image/png;base64,";
        if (Text(from, "image") is { } image && image.StartsWith(png, StringComparison.Ordinal))
        {
            var content = new byte[image.Length];
            if (places is not null && System.Convert.TryFromBase64String(image[png.Length..], content, out var length) && content.AsSpan(0, length).StartsWith(PngStart))
            {
                content = content[..length];
                var path = Path.Combine(places.Pictures, $"scratchpad-{Name(content)}.png");
                if (_pictures.All(p => p.Path != path))
                {
                    _pictures.Add(new KeptPicture(path, content));
                }

                var shown = With(With(Of("gallery"), "source", "File"), "filePath", path);
                return With(shown, "fit", "Fit");
            }

            said.Add("a scratchpad's drawing was not a picture that can be kept; it is an empty one");
        }

        var pad = Of("scratchpad");
        if (HexColor.Normalise(Text(from, "strokeColor")) is { Length: > 0 } pen)
        {
            pad["penColor"] = pen;
        }

        return pad;
    }

    private static JsonObject ScreenTime(JsonObject from)
    {
        var period = ThemiaOneImport.Named<ScreenTimePeriod>(Text(from, "period")) ?? ScreenTimePeriod.Day;
        return Text(from, "displayStyle") switch
        {
            "heatmap" => With(Of("screenTime"), "style", "month"),
            "bars" when period != ScreenTimePeriod.Day => With(Of("screenTime"), "style", "days"),
            var style => With(With(Of("screenTimeApps"), "period", period.ToString()), "style", style == "bars" ? "bars" : "gauge"),
        };
    }

    // ---- A widget that is several ------------------------------------------------------------------------------------------

    private static JsonObject Countdown(JsonObject timer)
    {
        var countdown = With(Of("countdown"), "label", Text(timer, "label") ?? string.Empty);
        if (DateTimeOffset.TryParse(Text(timer, "target"), System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal, out var target))
        {
            countdown["target"] = target;
        }

        countdown["format"] = Text(timer, "format") switch { "days" => "Days", "dhm" => "DaysHoursMinutes", "dhms" => "DaysHoursMinutesSeconds", _ => "Auto" };
        return countdown;
    }

    private static JsonObject Stock(JsonObject symbol, JsonObject from)
    {
        var stock = Copy(Of("stock"), from, "showExtendedHours");
        stock["symbol"] = Text(symbol, "symbol") ?? string.Empty;
        stock["displayName"] = Text(symbol, "name") ?? string.Empty;
        stock["market"] = (Text(symbol, "type") == "crypto" ? QuoteMarket.Crypto : QuoteMarket.Listed).ToString();
        stock["range"] = (Text(from, "sparkRange") switch
        {
            "5d" => QuoteRange.FiveDays,
            "1mo" => QuoteRange.Month,
            "3mo" => QuoteRange.ThreeMonths,
            "6mo" => QuoteRange.SixMonths,
            "1y" => QuoteRange.Year,
            "2y" => QuoteRange.TwoYears,
            "5y" => QuoteRange.FiveYears,
            "10y" => QuoteRange.TenYears,
            _ => QuoteRange.Day,
        }).ToString();
        return stock;
    }

    /// <summary>A drive each; none chosen was every drive, which is one widget.</summary>
    private static IEnumerable<JsonObject> Drives(JsonObject from)
    {
        var mounts = Names(from["mounts"]).ToList();
        if (mounts.Count == 0 && Text(from, "mount") is { Length: > 0 } one)
        {
            mounts.Add(one);
        }

        return mounts.Where(m => m.Length is 2 or 3 && char.IsAsciiLetter(m[0]) && m[1] == ':').Select(m => With(Of("drive"), "drive", $"{char.ToUpperInvariant(m[0])}:\\"));
    }

    /// <summary>A group is no widget any more: its title is a header over what it held, which stands where it stood.</summary>
    private static List<(JsonObject Config, CellBox? Box)> Group(JsonObject from, CellBox? box, int? below)
    {
        var glyph = ThemiaOneIcons.Glyph(Text(from, "icon"));
        if (Title(from, "title") is not { } title)
        {
            return [];
        }

        var header = With(Of("header"), "text", title);
        if (glyph is not null)
        {
            header["glyph"] = glyph;
        }

        // Over the first widget only as high as there is room.
        var high = box is { } b ? Math.Min(Math.Min(TitleRows, b.H), below is { } first ? first - b.Y : TitleRows) : 0;
        return [(header, high >= 2 ? box!.Value with { H = high } : null)];
    }

    /// <summary>
    /// The shortcuts of a box are icons on the desktop, in rows from its corner, under its title where it had one of its own. Those
    /// the box has no room for are laid where the view has.
    /// </summary>
    private static List<(JsonObject Config, CellBox? Box)> Shortcuts(JsonObject from, CellBox? box)
    {
        var made = new List<(JsonObject Config, CellBox? Box)>();
        if (box is { } whole && Title(from) is { } title && Text(from, "headerMode") != "none" && whole.H > TitleRows)
        {
            made.Add((With(Of("header"), "text", title), whole with { H = TitleRows }));
            box = whole with { Y = whole.Y + TitleRows, H = whole.H - TitleRows };
        }

        var icon = DesktopCell.Grid(DesktopIconSize.Medium, DesktopIconLayout.Below);
        var (w, h) = (GridSpace.Up(icon.Width / GridGeometry.CellDip), GridSpace.Up(icon.Height / GridGeometry.CellDip));
        var (across, down) = box is { } room ? (room.W / w, room.H / h) : (0, 0);
        var at = 0;
        foreach (var item in Objects(from["items"]))
        {
            if (Shortcut(item, from) is { } shortcut)
            {
                made.Add((shortcut, at < across * down ? new CellBox(box!.Value.X + (at % across * w), box.Value.Y + (at / across * h), w, h) : null));
                at++;
            }
        }

        return made;
    }

    private static JsonObject? Shortcut(JsonObject item, JsonObject from)
    {
        var path = Text(item, "path") ?? string.Empty;
        var layout = path.StartsWith("layout:", StringComparison.Ordinal) ? Layout(item["layout"] as JsonObject, 0) : null;
        if (layout is null && (path.Length == 0 || path.StartsWith("layout:", StringComparison.Ordinal)))
        {
            return null;
        }

        var shortcut = With(Of("desktopItem"), "label", Text(item, "label") ?? string.Empty);
        if (Text(item, "id") is { Length: > 0 } id)
        {
            shortcut["itemId"] = id;
        }

        if (layout is not null)
        {
            shortcut["layout"] = layout;
        }
        else
        {
            shortcut["target"] = path;
        }

        if (Text(item, "iconPath") is { Length: > 0 } icon)
        {
            shortcut["iconPath"] = icon;
        }

        shortcut["clickMode"] = Text(from, "clickMode") == "single" ? "Single" : "Double";
        return shortcut;
    }

    /// <summary>The windows an app layout opens; null for one that cannot be read whole.</summary>
    private static JsonObject? Layout(JsonObject? node, int depth)
    {
        if (node is null || depth > DeepestSplit)
        {
            return null;
        }

        var made = new JsonObject { ["id"] = Text(node, "id") is { Length: > 0 } id ? id : $"n{depth}" };
        if (Text(node, "kind") == "split")
        {
            if (Layout(node["a"] as JsonObject, depth + 1) is not { } a || Layout(node["b"] as JsonObject, depth + 1) is not { } b)
            {
                return null;
            }

            made["kind"] = "Split";
            made["direction"] = Text(node, "direction") == "horizontal" ? "Horizontal" : "Vertical";
            made["ratio"] = Math.Clamp(Number(node, "ratio") ?? 0.5, 0.05, 0.95);
            (made["a"], made["b"]) = (a, b);
            return made;
        }

        made["kind"] = "Pane";
        if (node["assignment"] is JsonObject to && Text(to, "target") is { Length: > 0 } target)
        {
            made["assignment"] = new JsonObject
            {
                ["source"] = (Text(to, "kind") switch { "url" => LayoutSource.Url, "path" => LayoutSource.File, "explorer" => LayoutSource.Folder, _ => LayoutSource.App }).ToString(),
                ["target"] = target,
                ["label"] = Text(to, "label") ?? string.Empty,
                ["reuseIfRunning"] = Flag(to, "reuseIfRunning") ?? false,
            };
        }

        return made;
    }

    // ---- What they share --------------------------------------------------------------------------------------------------------

    /// <summary>Several of one kind in the place of one widget; <paramref name="none"/> where it had none set.</summary>
    private static List<(JsonObject Config, CellBox? Box)> Each(IEnumerable<JsonObject> configs, Func<JsonObject> none, CellBox? box)
    {
        var all = configs.ToList();
        if (all.Count == 0)
        {
            all.Add(none());
        }

        return [.. all.Zip(Split(box, all.Count))];
    }

    private List<(JsonObject Config, CellBox? Box)> Missing(string id, string type)
    {
        _missing.Add(type switch
        {
            "github" or "githubNotifications" or "githubReviewRequested" or "githubAssignedIssues" => ThemiaOneMissing.GitHub,
            "claudeUsage" => ThemiaOneMissing.ClaudeUsage,
            "webElement" => ThemiaOneMissing.WebElement,
            "calculator" => ThemiaOneMissing.Calculator,
            "colorSwatch" => ThemiaOneMissing.ColorSwatch,
            "moodTracker" => ThemiaOneMissing.MoodTracker,
            "webSearch" => ThemiaOneMissing.WebSearch,
            "onedrive" => ThemiaOneMissing.OneDrive,
            _ => ThemiaOneMissing.Other,
        });
        said.Add($"the widget '{id}' ({type}) has no counterpart and was left out");
        return [];
    }

    /// <summary>The id a widget had, made one of its own where it became several or the file has it twice.</summary>
    private string NewId(string id, string type)
    {
        var name = id.Length > 0 ? id : type;
        for (var i = 2; !_ids.Add(name); i++)
        {
            name = $"{(id.Length > 0 ? id : type)}-{i}";
        }

        return name;
    }

    /// <summary>The title a widget was given and whether its title bar showed, for a kind that has one.</summary>
    private static JsonObject Headed(JsonObject config, JsonObject from)
    {
        if (!WidgetId.TryParse(Text(config, "kind"), out var kind) || !ModuleCatalog.TryGet(kind, out var descriptor) || !descriptor.ConfigType.IsAssignableTo(typeof(IHeaded)))
        {
            return config;
        }

        var hidden = Text(from, "headerMode") == "none" || (Text(from, "headerMode") is null && Flag(from, "hideHeader") == true);
        if (hidden || Title(from) is not null)
        {
            config["head"] = new JsonObject { ["place"] = (hidden ? HeadPlace.Hidden : HeadPlace.Top).ToString(), ["title"] = Title(from) ?? string.Empty };
        }

        return config;
    }

    private static string? Title(JsonObject from, string key = "label") => Text(from, key)?.Trim() is { Length: > 0 } title ? title : null;

    /// <summary>A meter; the span of its graph only where it is not the one Themia 1 set itself.</summary>
    private static JsonObject Meter(string kind, JsonObject from, int usual)
        => Number(from, "graphSpanSec") is > 0 and < 1_000_000 and var span && (int)span != usual ? With(Of(kind), "timeSpanSeconds", MeterTiming.NearestSpan((int)span)) : Of(kind);

    private void Dropped(int count, string what, string id)
    {
        if (count > 0)
        {
            said.Add($"{count} unreadable {what} of the widget '{id}' were left out");
        }
    }

    /// <summary>A name made from what it names, 32 hexadecimal characters: the form of a note's id.</summary>
    private static string Name(byte[] content) => System.Convert.ToHexStringLower(SHA256.HashData(content).AsSpan(0, 16));

    private static JsonObject Of(string kind) => new() { ["kind"] = kind };

    private static JsonObject With(JsonObject config, string key, JsonNode value)
    {
        config[key] = value;
        return config;
    }

    private static JsonObject Copy(JsonObject config, JsonObject from, params ReadOnlySpan<string> keys)
    {
        foreach (var key in keys)
        {
            if (from[key] is { } value)
            {
                config[key] = value.DeepClone();
            }
        }

        return config;
    }

    private static IEnumerable<string> Names(JsonNode? list)
        => (list as JsonArray ?? []).OfType<JsonValue>().Select(v => v.TryGetValue<string>(out var name) ? name : null).OfType<string>();

    /// <summary>The graphics cards by number: a list, or in older files one.</summary>
    private static IEnumerable<int> Numbers(JsonNode? list)
        => (list is JsonArray many ? many.OfType<JsonValue>() : list is JsonValue one ? [one] : [])
            .Select(v => v.TryGetValue<int>(out var number) ? number : -1).Where(n => n is >= 0 and < 64).Distinct();
}

/// <summary>[S-24713] The icons Themia 1 gave a view or a group to choose from, as the nearest glyph of Windows' own font.</summary>
internal static class ThemiaOneIcons
{
    /// <summary>The glyph of a Themia 1 icon by its name; null for none and for one Windows' font has nothing like: the view then shows its initials.</summary>
    public static string? Glyph(string? name)
    {
        var code = name switch
        {
            "home" => 0xE80F,
            "monitor" => 0xE7F4,
            "gamepad" => 0xE7FC,
            "briefcase" => 0xE821,
            "music" => 0xE8D6,
            "image" => 0xE91B,
            "code" => 0xE943,
            "globe" => 0xE774,
            "mail" => 0xE715,
            "message" => 0xE8BD,
            "calendar" => 0xE787,
            "film" => 0xE8B2,
            "book" => 0xE82D,
            "heart" => 0xEB51,
            "zap" => 0xE945,
            "coffee" => 0xEC32,
            "star" => 0xE734,
            "settings" => 0xE713,
            "users" => 0xE716,
            "palette" => 0xE790,
            "camera" => 0xE722,
            "cloud" => 0xE753,
            "database" => 0xEE94,
            "folder" => 0xE8B7,
            "gift" => 0xF133,
            "headphones" => 0xE7F6,
            "key" => 0xE8D7,
            "layers" => 0xE81E,
            "map" => 0xE707,
            "phone" => 0xE717,
            "shield" => 0xEA18,
            "cart" => 0xE7BF,
            "terminal" => 0xE756,
            "tv" => 0xE7F4,
            "wifi" => 0xE701,
            "wrench" => 0xE90F,
            "car" => 0xE804,
            "plane" => 0xE709,
            "trophy" => 0xEC1B,
            "sparkles" => 0xEAB7,
            _ => 0,
        };
        return code == 0 ? null : ((char)code).ToString();
    }
}
