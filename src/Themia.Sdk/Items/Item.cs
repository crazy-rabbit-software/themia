using System.Text.Json.Serialization;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Items;

/// <summary>
/// [S-16940] How an item list arranges its items: the item widgets' styles (owner, 2026-11-23: "be sure to implement this for
/// all the other widgets too: row list, column list, grid view, list view (current bluetooth)"; "there should also be a base
/// style where this data is shown as a table and not the list"). Every kind on the item base offers the ones that fit its
/// data; the default is the device list's.
/// </summary>
[JsonConverter(typeof(StyleJsonConverter<ItemStyle>))]
public enum ItemStyle
{
    /// <summary>[S-16941] Each item its own block, stacked (the device list: icon, name over details, value, bar under).</summary>
    List = 0,

    /// <summary>
    /// [S-16942] The items side by side across, one line: each a column of its parts on its kind's own column (the forecast's
    /// days, <see cref="ItemCells.AcrossWidth"/>) or, [S-19926], the user's Horizontal list, a desktop icon cell (<see cref="ItemCells.Icons"/>).
    /// </summary>
    RowList = 1,

    /// <summary>[S-16943] [S-17331] The items stacked in one column of compact rows: the Compact density.</summary>
    ColumnList = 2,

    /// <summary>[S-16944] The items as cards in rows and columns.</summary>
    Grid = 3,

    /// <summary>[S-16945] The items as rows and their parts as aligned columns, with optional column titles.</summary>
    Table = 4,

    /// <summary>[S-17470] The items stacked in one column of dense rows: the Dense density.</summary>
    DenseList = 5,

    /// <summary>[S-22700] Cells side by side: the icon and the figure, the name, a thick bar of the share.</summary>
    Cells = 6,

    /// <summary>[S-22700] One line an item: icon, name, a thick bar in the middle, the figure.</summary>
    Lines = 7,

    /// <summary>[S-22700] Rows whose bar stands first, the figure large.</summary>
    Standing = 8,

    /// <summary>[S-22700] A column an item, as high as the card, the icon and the figure under it.</summary>
    Columns = 9,

    /// <summary>[S-22700] Rows with the item's course at the right.</summary>
    ChartRows = 10,

    /// <summary>[S-22700] The items' courses side by side, as high as the card, each over its name.</summary>
    ChartColumns = 11,
}

/// <summary>
/// [S-17330] How dense a list's rows are (owner, 2026-12-08, asked which row the list widgets should share: "Both, as a
/// density": "One row component with two densities: Regular (two lines, big lead, exactly the device item) and Compact (one
/// line, small lead). Each list picks a sensible default; user can switch."). Regular is the List item; Compact is the one-line
/// row (the Column list arrangement on the item base).
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<ItemDensity>))]
public enum ItemDensity
{
    /// <summary>[S-17330] The device item: a 36 lead, the title over its subtitle, the end; 60 on the default grid.</summary>
    Regular = 0,

    /// <summary>[S-17331] One line: a 16 lead, the title, a secondary text after it where it fits, the end in Body; 30.</summary>
    Compact = 1,

    /// <summary>
    /// [S-17470] The Regular row tighter (owner, 2026-12-08: "the feed widget is too spacious, i want you to create a dense
    /// version for it that you can also use for other widgets"): a 24 lead, the title over its subtitle, the end in Caption; 40.
    /// </summary>
    Dense = 2,
}

/// <summary>
/// [S-17330] A list whose rows come in the densities: one shared setting (<c>SharedSettings.ListDensity</c>), with one line, on
/// the Layout tab ([S-19927]).
/// </summary>
public interface IListDensity
{
    /// <summary>Its rows' density now.</summary>
    ItemDensity Density { get; set; }

    /// <summary>
    /// [S-21607] The densities the kind offers, the one it would rather draw first where a stored one it does not offer lies between
    /// two (<see cref="ItemDensities.Nearest"/>); all three unless it says fewer. One: the page has no line for it.
    /// </summary>
    IReadOnlyList<ItemDensity> Densities => ItemDensities.All;

    /// <summary>Whether the density is the user's to choose now (a list in its Horizontal list, Grid or Table has none).</summary>
    bool OffersDensity => true;
}

/// <summary>[S-17330] An item list's arrangement as its density and back.</summary>
public static class ItemDensities
{
    /// <summary>[S-21607] Every density, the tightest first, as the page lists them.</summary>
    public static IReadOnlyList<ItemDensity> All { get; } = [ItemDensity.Compact, ItemDensity.Dense, ItemDensity.Regular];

    /// <summary>
    /// [S-21607] The density a list draws for a <paramref name="stored"/> one: itself where <paramref name="offered"/> has it, else the
    /// nearest of them, the one named first where two are as near. What is stored stays until the user picks.
    /// </summary>
    public static ItemDensity Nearest(IReadOnlyList<ItemDensity> offered, ItemDensity stored)
    {
        ArgumentNullException.ThrowIfNull(offered);
        static int Step(ItemDensity density) => density switch { ItemDensity.Compact => 0, ItemDensity.Dense => 1, _ => 2 };
        return offered.Count == 0 || offered.Contains(stored) ? stored : offered.MinBy(d => Math.Abs(Step(d) - Step(stored)));
    }

    /// <summary>[S-21607] The density <paramref name="config"/> draws now.</summary>
    public static ItemDensity Drawn(this IListDensity config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return Nearest(config.Densities, config.Density);
    }

    /// <summary>The density an arrangement draws: Column list Compact, Dense list Dense, every other Regular.</summary>
    public static ItemDensity Of(ItemStyle style) => style switch
    {
        ItemStyle.ColumnList => ItemDensity.Compact,
        ItemStyle.DenseList => ItemDensity.Dense,
        _ => ItemDensity.Regular,
    };

    /// <summary>The arrangement that draws <paramref name="density"/>: Regular the List, Dense the Dense list, Compact the Column list.</summary>
    public static ItemStyle Style(ItemDensity density) => density switch
    {
        ItemDensity.Compact => ItemStyle.ColumnList,
        ItemDensity.Dense => ItemStyle.DenseList,
        _ => ItemStyle.List,
    };

    /// <summary>Whether an arrangement is one of the densities' (List, Dense list or Column list).</summary>
    public static bool IsRow(ItemStyle style) => style is ItemStyle.List or ItemStyle.DenseList or ItemStyle.ColumnList;

    /// <summary>[S-17470] The lines a row of <paramref name="density"/> stands: Compact one, Dense and Regular two.</summary>
    public static int Lines(ItemDensity density) => density == ItemDensity.Compact ? 1 : 2;

    /// <summary>
    /// [S-17470] The density a list in <paramref name="density"/> takes for <paramref name="lines"/> lines a row: one is Compact,
    /// two or more keep a two-line density (Compact steps to Dense, the two-line rows' default).
    /// </summary>
    public static ItemDensity WithLines(ItemDensity density, int lines)
        => lines >= 2 ? (density == ItemDensity.Compact ? ItemDensity.Dense : density) : ItemDensity.Compact;
}

/// <summary>
/// [S-16946] The parts of an item, each a slot that is drawn or not (owner, 2026-11-23: "if elements are not shown ... it
/// should also not show them in the design, not just grey them out"; "Table columns: You pick and order"): a part left out,
/// or one an item has none of, takes no room and the others close up. In the table each part shown is a column, in the
/// list's order of them.
/// </summary>
public enum ItemPart
{
    /// <summary>The icon, picture, monogram or glyph that leads the item.</summary>
    Lead = 0,

    /// <summary>The item's name.</summary>
    Title = 1,

    /// <summary>The line under the name: its figures in words, the sender, the time range.</summary>
    Subtitle = 2,

    /// <summary>The end slot: a value ("55 %"), an action ("Join") or a time.</summary>
    End = 3,

    /// <summary>The bar under the item (a reading's share, a day's range).</summary>
    Bar = 4,

    /// <summary>A small note: the rain of a day, the account of a message, the place of a meeting.</summary>
    Note = 5,
}

/// <summary>
/// [S-16947] What leads an item: a glyph in its role (a device's kind, a day's sky), a drive's own picture (<see cref="Drive"/>),
/// a person's monogram (<see cref="Monogram"/>), or a picture only its widget draws (<see cref="Key"/>: an app's icon, a
/// contact's photo), the glyph standing until it is in.
/// </summary>
/// <param name="Glyph">A Segoe Fluent code point.</param>
/// <param name="Role">The glyph's colour.</param>
/// <param name="Drive">The drive whose picture this is; null for any other lead.</param>
/// <param name="Monogram">A person's initials, drawn in a ring in place of the glyph; null for none.</param>
/// <param name="Key">What the widget's own lead draws (an app id, a contact id); null for none.</param>
public sealed record ItemLead(string Glyph, ColourRole Role = ColourRole.TextSecondary, DriveEntry? Drive = null, string? Monogram = null, string? Key = null)
{
    /// <summary>
    /// [S-19745] What a press on the lead does (the volume's speaker mutes, a mixer app's icon mutes it); null: the lead is no
    /// control and a press on it is the item's. A pressed lead lights under the pointer as a button does.
    /// </summary>
    public Action? Press { get; init; }

    /// <summary>[S-19745] A pressable lead's name: its tooltip and accessible name ("Mute", "Unmute").</summary>
    public string PressName { get; init; } = string.Empty;
}

/// <summary>
/// [S-19740] The slider part of an item (<see cref="Themia.Sdk.Bases.ItemSliders"/>): the level it stands at, 0..100, what a
/// drag sets, whether it acts now (greyed where it cannot, never gone, WR-12) and its accessible name.
/// </summary>
/// <param name="Percent">Where the thumb stands, 0..100.</param>
/// <param name="Set">What a drag, a click on the track or a key on it sets (the new 0..100).</param>
/// <param name="Enabled">Whether it acts now.</param>
/// <param name="Name">Its accessible name ("Volume 62 %").</param>
public sealed record ItemSlider(double Percent, Action<double> Set, bool Enabled = true, string Name = "")
{
    /// <summary>
    /// [S-19740] The thumb was taken (true) or let go (false): a widget holds its readings off a held thumb, so a reading never
    /// snaps it back under the hand.
    /// </summary>
    public Action<bool>? Held { get; init; }

    /// <summary>
    /// [S-19782] On the row item the subtitle stays, on the title's line after it (Body, secondary, dropped where the line
    /// leaves it no room, as the thin row's), the slider under that line: an item whose second line says what the slider cannot
    /// (now playing's artist and album over its seek slider). False: the slider stands in the subtitle's place.
    /// </summary>
    public bool KeepsSubtitle { get; init; }

    /// <summary>[S-21618] What its value is drawn in: the accent, quiet for one that has no say now (a muted app).</summary>
    public ColourRole Role { get; init; } = ColourRole.Accent;

    /// <summary>[S-19783] The step a drag moves the thumb by, on 0..100 (a seek slider's 0.1: a long track's second); 1 a level's.</summary>
    public double Step { get; init; } = 1;

    /// <summary>
    /// [S-19791] On the thin row the name takes its whole width first and the slider what is left, never under its least
    /// (<see cref="Themia.Sdk.Bases.ItemSliders.NameFirst"/>): one item whose slider has no other row's to line up with (now
    /// playing's Strip). False: the shares of <see cref="Themia.Sdk.Bases.ItemSliders.Split(double)"/>.
    /// </summary>
    public bool NameWhole { get; init; }
}

/// <summary>[S-16948] What the end slot holds.</summary>
public enum ItemEndKind
{
    /// <summary>A reading: its figure and unit as the Readout draws them ("55" "%").</summary>
    Reading,

    /// <summary>A short text: a time, a temperature, a count.</summary>
    Text,

    /// <summary>A button: the item's one action ("Join").</summary>
    Action,
}

/// <summary>
/// [S-16948] The end slot (owner, 2026-11-23: "the meetings should get a join button on the right side for example instead of the
/// percent thingy"): a reading, a text in its role, or an action button with its glyph.
/// </summary>
/// <param name="Value">The figure, the text or the button's words.</param>
/// <param name="Unit">A reading's unit; empty otherwise.</param>
/// <param name="Role">A text's colour.</param>
/// <param name="Second">A second value after the first in the secondary role (a day's low after its high); empty for none.</param>
/// <param name="Glyph">An action's glyph; null for none.</param>
/// <param name="Enabled">[S-16948] Whether an action can be pressed now (the Recycle Bin's Empty with nothing to empty: drawn, off).</param>
public sealed record ItemEnd(ItemEndKind Kind, string Value, string Unit = "", ColourRole Role = ColourRole.TextSecondary, string Second = "", string? Glyph = null, bool Enabled = true)
{
    /// <summary>A reading split into its figure and unit.</summary>
    public static ItemEnd Reading(string value, string unit) => new(ItemEndKind.Reading, value, unit, ColourRole.TextPrimary);

    /// <summary>
    /// [S-19405] A reading's trend arrow, an optional part of the value block (a single metric's Arrow, [S-14603]): a glyph
    /// (up, down, flat) standing before the figure on its line, in the secondary role; empty for its room kept blank (nothing to
    /// compare yet: the value never moves when one arrives, WR-15); null for no arrow and no room.
    /// </summary>
    public string? Arrow { get; init; }

    /// <summary>
    /// [S-21593] The widest it can become as it is drawn ("100%", "999.9 MB/s"; an arrow's room is its own): the item's parts stand by it, not by today's
    /// digits; empty: the value itself. Several forms stand one a line, the widest counts.
    /// A share holds 100 (<see cref="Percent"/>), an age the widest it gets (<see cref="Age"/>).
    /// </summary>
    public string Hold { get; init; } = string.Empty;

    /// <summary>[S-21593] A text drawn in the Body on line 1 (a file's date in Compact); off: in Caption, as every context.</summary>
    public bool Large { get; init; }

    /// <summary>[S-20708] Whether its value is a length of time ("1:02:03" is an hour, said shorter "1:02" or "1h"), not a time of day.</summary>
    public bool Span { get; init; }

    /// <summary>
    /// [S-19407] Whether the end holds its room to the kind's widest value (<c>ItemDraw.Held</c>) where the kind states one: a
    /// reading, and a text (a quiet running value: now playing's times, WR-15); never an action's button.
    /// </summary>
    public bool Holds => Kind is ItemEndKind.Reading or ItemEndKind.Text;

    /// <summary>[S-16631] A 0..1 share as a whole percentage ("55" "%", Turkish "%55" all figure).</summary>
    public static ItemEnd Percent(Locale locale, double fraction)
    {
        var (split, full) = (ReadoutRules.Split(Formatting.Percent(locale, fraction)), ReadoutRules.Split(Formatting.Percent(locale, 1)));
        return Reading(split.Value, split.Unit) with { Hold = full.Value + ReadoutRules.Behind(full.Unit) };
    }

    /// <summary>[S-21593] How long ago something was, or its date ("4m", "3h", "Dec 14"), in the app's one wording of an age (<see cref="KitText.Compact"/>).</summary>
    public static ItemEnd Age(Locale locale, DateTimeOffset at, DateTimeOffset now) => Text(KitText.Compact(locale, at, now)) with { Hold = KitText.CompactWidest(locale) };

    /// <summary>[S-21593] A length of time as a reading ("4h 20m"), in the app's one wording (<see cref="Formatting.Duration(Locale, TimeSpan)"/>).</summary>
    public static ItemEnd Length(Locale locale, TimeSpan span) => new(ItemEndKind.Reading, Formatting.Duration(locale, span), Role: ColourRole.TextPrimary) { Span = true };

    /// <summary>A text in <paramref name="role"/>; an age, a length of time and a share have their own (<see cref="Age"/>, <see cref="Length"/>, <see cref="Percent"/>).</summary>
    public static ItemEnd Text(string text, ColourRole role = ColourRole.TextSecondary, string second = "") => new(ItemEndKind.Text, text, Role: role, Second: second);

    /// <summary>A button of <paramref name="label"/>; drawn off where it cannot act now (<paramref name="enabled"/> false).</summary>
    public static ItemEnd Action(string label, string? glyph = null, bool enabled = true) => new(ItemEndKind.Action, label, Glyph: glyph, Enabled: enabled);
}

/// <summary>
/// [S-17180] [S-17730] Where an item's bar stands: under the item across it (the meetings' running meeting, the forecast's
/// ranges), or under the item's value (the devices', the readings'; owner, 2026-12-09: "16 MB/s &lt;- this text should be
/// centered above the progress bar / progress bar here , should have a fixed width / the whole block is then right aligned";
/// "the progress bar should basically have the width of the height, therfore square"): a bar as wide as the value block is
/// tall, at the item's right inset, the value's one line centred over it. A row list's bar stands up in its column and a
/// table's is its column, and a grid's card draws it as a track under its parts, wherever the kind puts it.
/// </summary>
public enum ItemBarAt
{
    /// <summary>Under the item's row, across it.</summary>
    Under = 0,

    /// <summary>Under the item's value, as wide as the value block is tall: the devices', the readings'.</summary>
    Value = 1,
}

/// <summary>
/// [S-16976] One cell of a table row past its title: a text in its role (Body, the table's other columns'), or a 16 glyph
/// (a file's cloud state; empty: the column kept, nothing drawn); at its column's end where <paramref name="End"/> (a number).
/// </summary>
public sealed record ItemCell(string Text, string? Glyph = null, bool End = false, ColourRole Role = ColourRole.TextSecondary);

/// <summary>
/// [S-16949] The bar under an item: the share from <see cref="From"/> to <see cref="To"/> of its track (0..1) in its role; an item
/// that has a bar but no reading now keeps its track (both 0).
/// </summary>
public sealed record ItemBar(double To, double From = 0, ColourRole Role = ColourRole.Accent)
{
    /// <summary>The empty track: a bar with nothing read (WR-10: the default values, never no bar).</summary>
    public static ItemBar Track { get; } = new(0);

    /// <summary>
    /// [S-18696] The bar cut in segments (the Pomodoro's phases, WR-66): each its share of the bar, its own fill and role, a gap
    /// between two; null or fewer than two: the one bar of <see cref="To"/> and <see cref="From"/>.
    /// </summary>
    public IReadOnlyList<Themia.Sdk.Kit.BarSegment>? Segments { get; init; }
}

/// <summary>
/// [S-16940] One item as the item base draws it (owner, 2026-11-23: "notifications and upcoming meetings should get the same
/// base widget as the bluetooth and drive devices for example. they have to share the base but they dont neccesarily need
/// to have an icon as well. it is just so that they look as similar as possible"): its lead, its title with its subtitle
/// under it, its end slot (a value, an action, a time), its bar under all and a small note. A slot it has none of is no
/// part. Pure: a widget maps its own data onto it.
/// </summary>
/// <param name="Id">Stable while the item is there: a drive's root, a device's id, a message's key, a day.</param>
/// <param name="Title">Its name; empty for none.</param>
/// <param name="Lead">What leads it; null for nothing.</param>
/// <param name="Subtitle">The line under the name; empty for none.</param>
/// <param name="End">The end slot; null for none.</param>
/// <param name="Bar">The bar under it; null for none.</param>
/// <param name="Note">A small note; empty for none.</param>
/// <param name="Tooltip">Everything it says, in words.</param>
/// <param name="Strong">The title in the strong weight (today, unread).</param>
/// <param name="Muted">The title in the secondary role (read mail, a device that is not there).</param>
/// <param name="SubtitleRole">[S-16940] The subtitle's colour: secondary, or a reading's role where the line is its change (a price falling, Critical).</param>
public sealed record Item(
    string Id,
    string Title,
    ItemLead? Lead = null,
    string Subtitle = "",
    ItemEnd? End = null,
    ItemBar? Bar = null,
    string Note = "",
    string Tooltip = "",
    bool Strong = false,
    bool Muted = false,
    ColourRole SubtitleRole = ColourRole.TextSecondary)
{
    /// <summary>
    /// [S-18690] Its controls part (WR-59, WR-63): its controls, the first the primary, standing where its base puts them
    /// (<see cref="Themia.Sdk.Bases.ItemControls.Place"/>); none for an item without (every item but the timers').
    /// </summary>
    public IReadOnlyList<Themia.Sdk.Bases.ItemControl> Controls { get; init; } = [];

    /// <summary>
    /// [S-16976] A table row's cells after its title (a file's size, date, type): each drawn in the column of its index
    /// (<see cref="ItemColumn.Cell"/>, laid by <see cref="ItemTable.Cells"/>); none for every item that is no such table's row.
    /// </summary>
    public IReadOnlyList<ItemCell> Cells { get; init; } = [];

    /// <summary>
    /// [S-21592] What it says on its lines in the item size its list draws (<see cref="ItemLines"/>): the kind fills it for that size;
    /// null: its subtitle, note, bar and end are mapped the plainest way (<see cref="ItemLines.Of"/>).
    /// </summary>
    public ItemLines? Lines { get; init; }

    /// <summary>
    /// [S-21604] Its facts in a cell of a Grid or a Horizontal list, the first the one that stays longest; the cell shows as many as its
    /// size has room for; null: from its lines.
    /// </summary>
    public IReadOnlyList<ItemFact>? Facts { get; init; }

    /// <summary>[S-21615] The heading over it: it starts a group (a day, an app, "Completed"); null for none. Drawn by a List and a Table alone.</summary>
    public ItemHeading? Heading { get; init; }

    /// <summary>
    /// [S-21619] A control row of the list ("1 more"): an item for the pointer, the keys and the light, and what it opens is its kind's as any item's, but always 30
    /// tall and one line, alone on its line, its words where the items' texts start. <see cref="ControlRow"/> makes one.
    /// </summary>
    public bool Control { get; init; }

    /// <summary>[S-21619] A control row saying <paramref name="text"/>, quiet.</summary>
    public static Item ControlRow(string id, string text) => new(id, text) { Control = true, Muted = true, Lines = new ItemLines() };

    /// <summary>[S-21615] The quiet line under it ("45m free"), no item, out of reach of the pointer and the keys; empty for none. Drawn by a List and a Table alone.</summary>
    public string After { get; init; } = string.Empty;

    /// <summary>[S-23341] The line of now over it, saying the time ("10:42 AM"): it is still to come and nothing runs; no item either. Empty for none. Drawn by a List alone.</summary>
    public string Now { get; init; } = string.Empty;

    /// <summary>
    /// [S-21616] An event of the calendar and meeting lists: its row draws it in the item's box (<c>EventEntryView</c>), at the list's height, in place of the
    /// item's own texts; its name is the title and what the keys, the menu and the cells of a table read. Null for every other item.
    /// </summary>
    public Themia.Sdk.Schedule.EventRow? Event { get; init; }

    /// <summary>[S-186] It is done (a finished task): its name struck through, in the tertiary role.</summary>
    public bool Done { get; init; }

    /// <summary>[S-22705] Its course, for the list types that draw one; null: none.</summary>
    public ItemGraph? Course { get; init; }

    /// <summary>
    /// [S-19740] Its slider part: a track the user drags, standing where its base puts it
    /// (<see cref="Themia.Sdk.Bases.ItemSliders"/>); null for an item without (every item but the levels').
    /// </summary>
    public ItemSlider? Slider { get; init; }

    /// <summary>
    /// [S-20530] Its subtitle small (Caption) where it stands on the title's line (a Compact row), on the title's baseline; off:
    /// in the title's type there. Under the title it is Caption either way.
    /// </summary>
    public bool SmallSubtitle { get; init; }

    /// <summary>
    /// [S-20607] What it is about in a word, for an item whose end is no reading: drawn alone in a card too small for its name
    /// (when a meeting starts); null where its lead already is that (a person's monogram).
    /// </summary>
    public ReadoutText? Brief { get; init; }

    /// <summary>[S-16946] Whether the item has <paramref name="part"/> to draw.</summary>
    public bool Has(ItemPart part) => part switch
    {
        ItemPart.Lead => Lead is not null,
        ItemPart.Title => Title.Length > 0,
        ItemPart.Subtitle => Subtitle.Length > 0,
        ItemPart.End => End is not null,
        ItemPart.Bar => Bar is not null,
        _ => Note.Length > 0,
    };

    /// <summary>[S-16631] Whether it has no reading now (no percentage and no bar drawn, its line saying why).</summary>
    public bool Absent => End is null;
}

/// <summary>
/// [S-16946] [S-16950] An item config's parts (owner, 2026-11-23: "settings of elements that are shown should be all grouped
/// together under a section"; "Table columns: You pick and order"): which are left out and the order they stand in as
/// the table's columns.
/// </summary>
/// <remarks>[S-19007] Its parts are the parts' one contract (<see cref="Themia.Sdk.Parts.IHasParts{TPart}"/>, the table
/// <see cref="ItemParts"/>): stored as <c>"hiddenParts"</c> and <c>"partOrder"</c>, camelCase names, through the one converter.</remarks>
public interface IItemParts : Themia.Sdk.Parts.IHasParts<ItemPart>
{
    /// <summary>The parts' order, a table's columns; empty for the kind's own order.</summary>
    List<ItemPart> PartOrder { get; set; }
}

/// <summary>
/// [S-16951] An item list's shared shape: its style, the grid blocks between two items, its rows and a table's column titles.
/// </summary>
public interface IItemList : IItemParts, IKitRows, IListTitles, Themia.Sdk.Bases.ITileValue
{
    /// <summary>The arrangement it draws now.</summary>
    ItemStyle Arrangement { get; }
}

/// <summary>
/// [S-16636] Items the user picks one by one (drives, devices): the ones hidden and the user's order, by id.
/// </summary>
public interface IItemChoice
{
    /// <summary>[S-16651] The items hidden by their ids: the checklist's off ones.</summary>
    List<string> Hidden { get; set; }

    /// <summary>[S-16652] The user's order by ids: these first, as listed, every other after them in its kind's order.</summary>
    List<string> Order { get; set; }
}

/// <summary>
/// [S-16953] A kind's own measures of its items where the base's do not fit its data (the forecast's 60 columns and
/// 80 × 100 cells): a row list's item width (a row list is a kind's own columns alone: it has no base, [S-16942]) and a grid's
/// cell; null takes the base's from the parts drawn.
/// </summary>
public sealed record ItemCells(double? AcrossWidth = null, double? CellWidth = null, double? CellHeight = null)
{
    /// <summary>The base's own.</summary>
    public static ItemCells Base { get; } = new();

    /// <summary>
    /// [S-19900] The grid's cell is the desktop's icon cell: its item draws the icon face, not the stack of its parts; null for
    /// any other cell. [S-19940] A row list in it is the Horizontal list: one line of these cells, left to right.
    /// </summary>
    public ItemIconCell? Icon { get; init; }

    /// <summary>
    /// [S-19900] [S-19940] A grid (or, in a row list, one line) of desktop icon cells at <paramref name="size"/> in <paramref name="layout"/>: the cell the desktop's
    /// icon grid has there (<see cref="DesktopCell.Grid(DesktopIconSize, DesktopIconLayout)"/>), in whole grid cells as every
    /// item's one size is; [S-19941] with an item's value under its name where <paramref name="value"/>.
    /// </summary>
    /// <remarks>
    /// [S-21604] A cell with a figure draws no Icon only (without the figure it says nothing): its name below. Icon only has no Large
    /// of its own: it draws Medium's.
    /// </remarks>
    public static ItemCells Icons(DesktopIconSize size, DesktopIconLayout layout, bool value = false)
    {
        layout = value && layout == DesktopIconLayout.IconOnly ? DesktopIconLayout.Below : layout;
        size = layout == DesktopIconLayout.IconOnly && size == DesktopIconSize.Large ? DesktopIconSize.Medium : size;
        var icon = new ItemIconCell(size, layout, value);
        return new ItemCells(CellWidth: icon.Cell.Width, CellHeight: icon.Cell.Height) { Icon = icon };
    }
}

/// <summary>
/// [S-19900] [S-21604] A grid's item in a desktop icon's cell (owner, 2026-12-22, WR-116: "the grid items should be redesigned, the should have
/// the same size as the desktop icons (including the size selector that the ones on the desktop have as well)"): the cell is
/// <see cref="DesktopCell"/>'s at its size and layout; what stands in it is <see cref="ItemRows.Cell"/>'s: a picture of 32, 48 in a Large
/// cell and never more (owner, 2026-12-23: "the icon is basically the thing that scales the most, which i dont like"), the room for words.
/// </summary>
/// <param name="Size">The cell's size: Small, Medium or Large.</param>
/// <param name="Layout">How the name stands by the picture.</param>
/// <param name="Value">[S-19941] An item's figure (its end: a drive's share, a process's) stands under its name.</param>
public sealed record ItemIconCell(DesktopIconSize Size, DesktopIconLayout Layout, bool Value = false)
{
    /// <summary>[S-21604] The picture's side: 32, 48 in a Large cell and in Icon only's Medium.</summary>
    public double IconSide => Size == DesktopIconSize.Large || (Layout == DesktopIconLayout.IconOnly && Size != DesktopIconSize.Small) ? FamilyShape.IconHuge : FamilyShape.IconLarge;

    /// <summary>The cell before the grid fits it to whole cells: the desktop icon grid's.</summary>
    public SizeDip Cell => DesktopCell.Grid(Size, Layout);

    /// <summary>Whether the cell draws the name (icon only keeps it for the tooltip).</summary>
    public bool Named => Layout != DesktopIconLayout.IconOnly;

    /// <summary>
    /// [S-19900] [S-19941] A cell's tooltip: everything the item says (else its name), and its end's words, where the user did not leave them out
    /// (<paramref name="hidden"/>), on a line after it where those words do not say it (a narrow cell cuts one).
    /// </summary>
    public string TooltipOf(Item item, IReadOnlyCollection<ItemPart> hidden)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(hidden);
        var words = item.Tooltip.Length > 0 ? item.Tooltip : item.Title;
        var value = Value && !hidden.Contains(ItemPart.End) ? ItemRows.EndFact(item.End)?.Text ?? string.Empty : string.Empty;

        // "55 %" and "55%" are one value: the spaces (a locale's no-break one too) do not count.
        static string Tight(string text) => string.Concat(text.Where(c => !char.IsWhiteSpace(c)));
        return value.Length == 0 || Tight(words).Contains(Tight(value), StringComparison.Ordinal) ? words
            : words.Length > 0 ? $"{words}\n{value}" : value;
    }
}
