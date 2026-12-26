using Themia.Core.Model;
using Themia.Sdk.WinUI;

namespace Themia.Core.Settings;

/// <summary>
/// [S-3581] A picture a line of the settings menu shows in its icon column instead of a glyph: the
/// app's own mark and the studio's, drawn by the app from the files beside <c>Themia.exe</c>, and the logos of the
/// services an account is with, drawn from their shapes ([S-20650], <see cref="BrandLogos"/>).
/// </summary>
public enum MenuPicture
{
    /// <summary><c>Assets/themia-logo.png</c>, the mark of the app's name card.</summary>
    ThemiaLogo,

    /// <summary><c>Assets/lometics.svg</c>, the studio's mark.</summary>
    Lometics,

    /// <summary>[S-20650] Microsoft's four squares.</summary>
    MicrosoftLogo,

    /// <summary>[S-20650] Google's G.</summary>
    GoogleLogo,

    /// <summary>[S-22968] The services people reach through a mail, calendar or contacts server: each the icon it publishes itself (<see cref="ServiceMarks"/>).</summary>
    Gmail,
    ICloud,
    Yahoo,
    Gmx,
    Fastmail,
    Nextcloud,
    Synology,
}

/// <summary>
/// [S-3524] One line of the edit bar's settings menu, as data: what it shows and what a pick does.
/// The app draws every one with the menu engine the selection's page is drawn with ([S-3716]); the
/// rules (which lines a section has, their choices, their words, what each writes) are here, so they
/// are tested without a window. <see cref="Key"/> names the line across rebuilds and languages
/// (a path: "appearance/more/font"), so an open submenu stays open through a change of words.
/// </summary>
public abstract record SettingsLine(string Key)
{
    /// <summary>Shown but not clickable.</summary>
    public bool Disabled { get; init; }

    /// <summary>
    /// [S-2375] Why it is greyed, said under its name while <see cref="Disabled"/> (Karpo's <c>OptionRow.Why</c>, §309:
    /// "greyed, with why under it"); null for nothing said.
    /// </summary>
    public string? Why { get; init; }

    /// <summary>[S-3810] The colour its glyph is drawn in (<c>#RRGGBB</c>: a view's mark); null for the theme's.</summary>
    public string? GlyphColour { get; init; }

    /// <summary>[S-3581] A picture in its icon column instead of a glyph (the app's mark, the studio's).</summary>
    public MenuPicture? Picture { get; init; }

    /// <summary>
    /// [S-2317] Its glyph is its thing's own mark (a view's), not one naming the setting: a card's line keeps it where a
    /// setting's glyph is left out (Karpo's §644). A colour or a picture is always the line's own.
    /// </summary>
    public bool Marked { get; init; }

    /// <summary>
    /// [S-1862] Where what its widget waits for is set (a place, a feed, a target): the card's Set up button opens the page
    /// at this line (<c>WidgetMenuLines.SetsUp</c>). One line per widget.
    /// </summary>
    public bool SetsUp { get; init; }

    /// <summary>
    /// [S-11753] The shared setting (<c>SharedSettings</c>, by its key) a widget's line sets: the page of several finds it
    /// among a member's lines and shows it once for every member that holds the setting. Null for a line of its own.
    /// </summary>
    public string? Shares { get; init; }

    /// <summary>
    /// [S-20661] Whom a setting stored once for several widgets is for ("All weather widgets"), said under its name beside a
    /// globe on every widget's page that has it; null for a widget's own.
    /// </summary>
    public string? ForAll { get; init; }

    /// <summary>[S-20037] Inside a card it stands a step in, under the line before it that it belongs to (an account's calendars).</summary>
    public bool Inset { get; init; }

    /// <summary>[S-24360] What of the widgets it changes, outlined in the Appearance's preview while it is pointed at or has the keyboard; null for none.</summary>
    public LookPart? Changes { get; init; }

    /// <summary>[S-6416] A file whose shell icon is the line's icon in place of its glyph (a shortcut's target).</summary>
    public string? IconFile { get; init; }

    /// <summary>A divider between a widget's groups of lines (its key is given by where it stands).</summary>
    public static SettingsLine Separator { get; } = new SettingsSeparator("-");
}

/// <summary>[S-24360] A part of the widgets a line of their look changes: what the Appearance's preview outlines for it.</summary>
public enum LookPart
{
    /// <summary>Every card whole.</summary>
    Cards,

    /// <summary>What is drawn in the accent: the bars of a graph, the day that is today.</summary>
    Accent,

    /// <summary>What is drawn in colour, the accent's and the data's own.</summary>
    Colours,

    /// <summary>All text.</summary>
    Text,

    /// <summary>The titles and what else is strong and no number.</summary>
    Titles,

    /// <summary>The numbers.</summary>
    Numbers,

    /// <summary>The text that is neither a title nor a number.</summary>
    Body,

    /// <summary>The rows and tiles in the cards.</summary>
    Items,

    /// <summary>The empty part of bars and rings.</summary>
    Tracks,

    /// <summary>The graphs.</summary>
    Graphs,
}

/// <summary>A divider between groups; leading, trailing and doubled ones are dropped.</summary>
public sealed record SettingsSeparator(string Key) : SettingsLine(Key);

/// <summary>
/// [S-3740] A heading over a group (Karpo's): its words semibold, never picked.
/// </summary>
public sealed record SettingsHeading(string Key, string Text) : SettingsLine(Key);

/// <summary>[S-3728] Words only, greyed, never clickable; nothing at all while <see cref="Text"/> is empty.</summary>
public sealed record SettingsNote(string Key, string Text) : SettingsLine(Key)
{
    /// <summary>[S-3561] What went wrong (a try's refusal): in the critical colour.</summary>
    public bool Critical { get; init; }

    /// <summary>[S-3561] Something is being done (a sign-in waiting): a ring before the words.</summary>
    public bool Busy { get; init; }

    /// <summary>[S-20683] A point of a list: a bullet before the words.</summary>
    public bool Bullet { get; init; }
}

/// <summary>
/// [S-3561] A reading: words and a value at the line's end in the text colour, never clickable (what
/// an account holds on this PC: "Mail · 1,240 messages").
/// </summary>
public sealed record SettingsReading(string Key, string Text, string? Glyph, string? Value) : SettingsLine(Key)
{
    /// <summary>[S-3580] A line under its words (Karpo's note card, §579: Themia's version, what Lometics is).</summary>
    public string? Caption { get; init; }

    /// <summary>[S-2318] A button standing in its line at its end (Karpo's <c>Beside</c>, §638: Lometics' site); null for none.</summary>
    public SettingsCommand? Beside { get; init; }
}

/// <summary>[S-22971] One thing picked by its picture: its name under it, what it is about in its tip.</summary>
/// <param name="Picture">[S-23465] What the host draws of it (a prefilled view's id); null: its glyph alone.</param>
public sealed record SettingsTile(string Key, string Text, string About, string Glyph, string? Picture, Action Run);

/// <summary>[S-22971] Things picked by their pictures, side by side; a click does it.</summary>
public sealed record SettingsTiles(string Key, IReadOnlyList<SettingsTile> Tiles) : SettingsLine(Key);

/// <summary>[S-3571] One gauge of <see cref="SettingsGauges"/>: what it counts, how much of it ("2 of 3"), and how far that fills it (0..1, more is full).</summary>
public sealed record SettingsGauge(string Text, string Value, double Share)
{
    /// <summary>[S-23621] There is no limit to count towards: full, its fill the moving rainbow.</summary>
    public bool Unlimited { get; init; }
}

/// <summary>[S-3571] What is used of an allowance as gauges side by side, the system widgets' own shape; nothing on them is pressed.</summary>
public sealed record SettingsGauges(string Key, IReadOnlyList<SettingsGauge> Gauges) : SettingsLine(Key);

/// <summary>
/// [S-3561] [S-3736] A line of text typed in the menu itself (a form's field): a row of its words and
/// <see cref="Value"/>, whose level is the field with its hint, and what a change does (each letter, as it is typed).
/// A <see cref="Masked"/> field is a password's ([S-3556]): it never carries what it holds
/// (<see cref="Value"/> is null; <see cref="HasValue"/> says whether there is one), <see cref="Fill"/>
/// gives a box built again what was typed, and <see cref="Wipe"/> runs as its submenu closes.
/// </summary>
public sealed record SettingsField(string Key, string Text, string? Value, string Placeholder, Action<string> Set) : SettingsLine(Key)
{
    public bool Masked { get; init; }

    /// <summary>[S-3556] A masked field holds something (its box keeps it while it is drawn).</summary>
    public bool HasValue { get; init; }

    /// <summary>[S-3556] What a masked box built again starts with; null for nothing.</summary>
    public Func<string>? Fill { get; init; }

    /// <summary>[S-3556] [S-3557] Its form's level closed: what it held is wiped.</summary>
    public Action? Wipe { get; init; }

    /// <summary>A number (a port): the touch keyboard shows digits.</summary>
    public bool Numeric { get; init; }
}

/// <summary>A switch: ticked while on; a click turns it the other way. <see cref="Value"/> at its end (a state Windows reports).</summary>
public sealed record SettingsToggle(string Key, string Text, string? Glyph, bool On, Action<bool> Set) : SettingsLine(Key)
{
    public string? Value { get; init; }
}

/// <summary>[S-3718] One option of a choice of one: the dot while it holds. Picking the one that holds changes nothing.</summary>
public sealed record SettingsRadio(string Key, string Text, bool Holds, Action Pick) : SettingsLine(Key)
{
    /// <summary>Its glyph (a view's), or none.</summary>
    public string? Glyph { get; init; }

    /// <summary>[S-3537] Words its choice's box finds it by besides its own (a language's English name and code).</summary>
    public string? Keywords { get; init; }

    /// <summary>[S-1429] What it says of itself beside its words (a list's count); its row does not draw it yet.</summary>
    public string? Value { get; init; }

    /// <summary>[S-24351] It is a corner this round, in DIPs: its picture in a row of buttons; null for words.</summary>
    public double? Corner { get; init; }
}

/// <summary>How a choice of one stands on its page.</summary>
public enum ChoiceLook
{
    /// <summary>[S-2308] A row that opens on its options.</summary>
    List,

    /// <summary>[S-24351] Few and short: every option a button in one row at the line's end, the one that holds raised.</summary>
    Buttons,

    /// <summary>[S-24352] The styles: a tile each, split between light and dark.</summary>
    Styles,
}

/// <summary>[S-3718] A choice of one: a line whose submenu is its options, the one that holds at its end.</summary>
public sealed record SettingsChoice(string Key, string Text, string? Glyph, IReadOnlyList<SettingsRadio> Options) : SettingsLine(Key)
{
    private readonly string? _value;

    /// <summary>
    /// What the line says at its end: the option that holds, or what it is set to say in its place
    /// ([S-3536]: what a "Windows setting (…)" option gives, which fits beside the line's words).
    /// </summary>
    public string? Value
    {
        get => _value ?? Options.FirstOrDefault(o => o.Holds)?.Text;
        init => _value = value;
    }

    /// <summary>
    /// [S-3537] The hint of a box on top of its submenu that keeps the options whose words or
    /// keywords hold what is typed (<see cref="SettingsMenu.Matches"/>); null for a plain choice.
    /// </summary>
    public string? Filter { get; init; }

    /// <summary>How it stands on its page.</summary>
    public ChoiceLook Look { get; init; }

    /// <summary>[S-24352] A line beside its name on its page (the styles').</summary>
    public string? Caption { get; init; }
}

/// <summary>[S-3731] A number set by feel: an inline slider, stored once on the release.</summary>
public sealed record SettingsSlider(string Key, string Text, string? Glyph, double Value, double Min, double Max, double Step, Func<double, string> Format, Action<double> Set) : SettingsLine(Key)
{
    /// <summary>
    /// [S-20123] A number without a natural range (a port, shares owned), which is typed: its row is the number box. False for a
    /// number with one, whose row is a slider with its value in a box at the end.
    /// </summary>
    public bool Free { get; init; }

    /// <summary>[S-11751] Mixed: what it says at its end while the selected widgets differ; null while they agree.</summary>
    public string? ValueText { get; init; }

    /// <summary>What it says at its end: its value as <see cref="Format"/> writes it, or Mixed.</summary>
    public string Shown => ValueText ?? Format(Value);

    /// <summary>[S-20465] Where its track and its box stand; null while the selected widgets differ, never one widget's value.</summary>
    public double? Held => ValueText is null ? Value : null;

    /// <summary>[S-24351] The words at its track's two ends, which say it in place of a number (Clear, Solid); null for its value's box.</summary>
    public SliderEnds? Ends { get; init; }

    /// <summary>[S-24351] Its value is said beside its track as words, never typed.</summary>
    public bool Said { get; init; }

    /// <summary>[S-20466] What a value is rounded to where that is finer than a press of − or + (a holding of 12.5 stepped by one); null for <see cref="Step"/>.</summary>
    public double? Grain { get; init; }

    /// <summary>
    /// [S-20466] Reads what is typed where it has rules of its own (an amount whose grouping is refused, never guessed at): null for what it
    /// refuses. Null for the number box's own reading ([S-2309]).
    /// </summary>
    public Func<string, double?>? Read { get; init; }
}

/// <summary>[S-24351] What a slider's track runs from and to, in words.</summary>
public sealed record SliderEnds(string Least, string Most);

/// <summary>
/// [S-3724] A colour (<c>#RRGGBB</c>, empty for the default): the one colour submenu. <see cref="DefaultText"/>
/// is Default's words (null where a colour is required: no Default, the first swatch while none holds);
/// <see cref="DefaultIsWindowsAccent"/> paints Default's swatch in the Windows accent, <see cref="DefaultHex"/> in a colour
/// of its own (a calendar's automatic colour).
/// </summary>
public sealed record SettingsColour(string Key, string Text, string Current, Action<string> Set, string? DefaultText, IReadOnlyList<ColorPreset> Presets) : SettingsLine(Key)
{
    public bool DefaultIsWindowsAccent { get; init; }

    /// <summary>[S-20503] Every colour's one glyph.</summary>
    public string Glyph => Themia.App.Shell.Glyphs.Eyedropper;

    /// <summary>[S-566] The colour Default's swatch is painted in (<c>#RRGGBB</c>); null for none of its own.</summary>
    public string? DefaultHex { get; init; }

    /// <summary>[S-24351] The colours picked from its row itself, dots at its end (empty: its default); any other opens it. Null for none.</summary>
    public IReadOnlyList<ColorPreset>? Dots { get; init; }
}

/// <summary>[S-3724] A fill (<see cref="FillChoice"/>): the one colour submenu with Transparent and Opacity.</summary>
public sealed record SettingsFill(string Key, string Text, FillChoice Current, Action<FillChoice> Set, string DefaultText) : SettingsLine(Key)
{
    /// <summary>[S-20503] A colour's glyph.</summary>
    public string Glyph => Themia.App.Shell.Glyphs.Eyedropper;
}

/// <summary>[S-3528] A font: its submenu is the font picker over every installed family, then Add fonts.</summary>
public sealed record SettingsFont(string Key, string Text, string? Glyph, string Current, Action<string> Set) : SettingsLine(Key)
{
    /// <summary>What the line says at its end: the chosen font's name ([S-6441], <c>SettingsMenu.FontName</c>).</summary>
    public string? Value { get; init; }
}

/// <summary>A submenu of <see cref="Lines"/>, <see cref="Value"/> at its end.</summary>
public sealed record SettingsSubmenu(string Key, string Text, string? Glyph, IReadOnlyList<SettingsLine> Lines) : SettingsLine(Key)
{
    public string? Value { get; init; }

    /// <summary>[S-3541] The item it stands for is the one that holds (the view this display shows): the dot before its chevron.</summary>
    public bool Holds { get; init; }

    /// <summary>[S-3541] What a click does besides opening it (show the view here); null for a submenu that only opens.</summary>
    public Action? Run { get; init; }

    /// <summary>[S-3732] An item of an ordered list: its line is dragged up and down among the list's.</summary>
    public SettingsOrder? Order { get; init; }

    /// <summary>[S-2303] It opens as a page of its own behind a back head, not inside its card.</summary>
    public bool Page { get; init; }

    /// <summary>
    /// [S-3729] It opens inside its card whatever it holds (a widget's submenu: a list whose items open their own lines
    /// one level further in), never as a page of its own.
    /// </summary>
    public bool Inline { get; init; }

    /// <summary>
    /// [S-2301] [S-2310] It is one of the user's own things on its section, a card that opens in place (a view, a
    /// display, an account: Karpo's thing, §585), never a section of its own.
    /// </summary>
    public bool Card { get; init; }

    /// <summary>[S-20683] Its card is the one open as its tab opens (the newest version).</summary>
    public bool StartsOpen { get; init; }

    /// <summary>[S-2310] A line under its name (a thing's: where a view is shown, a display's resolution).</summary>
    public string? Caption { get; init; }

    /// <summary>[S-22968] The services it is for, their logos at its head's end (a server's card).</summary>
    public IReadOnlyList<MenuPicture> Services { get; init; } = [];

    /// <summary>[S-2310] Icon buttons at its head's end, before the chevron (a view's Duplicate and Delete, an account's Sign out).</summary>
    public IReadOnlyList<SettingsTool> Tools { get; init; } = [];
}

/// <summary>
/// [S-2311] The Appearance page's live preview (Karpo's §592, §671): real widget cards drawn in the design as it
/// stands, at the page's top, bare (no card round it). It sets nothing.
/// </summary>
public sealed record SettingsPreview(string Key) : SettingsLine(Key)
{
    /// <summary>[S-13700] What it is called (a screen reader says it); null for the Appearance's preview.</summary>
    public string? Name { get; init; }

    /// <summary>[S-24353] It stands over the page and stays there while the page scrolls and on its sub-pages.</summary>
    public bool Pinned { get; init; }
}

/// <summary>
/// [S-3732] A line's place in an ordered list (the views): where it is, how many there are, and what
/// a drop or Alt+Shift+Up / Down does (move the item at the first index to the second, and save once).
/// </summary>
public sealed record SettingsOrder(int Index, int Count, Action<int, int> Move);

/// <summary>
/// [S-2302] [S-2351] A line of text typed in its box at the line's end (a view's Name, an account's Nickname): the
/// field's hint, what it starts with, why a typed text cannot be kept (null when it can) and what keeping it does.
/// Enter or leaving keeps it, Escape restores it; never a page of its own.
/// </summary>
public sealed record SettingsAsk(string Key, string Text, string? Glyph, string Placeholder, string Initial, Func<string, string?> Refuse, Action<string> Done) : SettingsLine(Key)
{
    /// <summary>[S-3551] An empty box may be given (a nickname cleared back to the account's own name).</summary>
    public bool AllowEmpty { get; init; }

    /// <summary>
    /// [S-20126] A path or an address one can point at: what its Browse button opens (Windows' picker), handed what to do with
    /// what is picked; null for a text only typed.
    /// </summary>
    public Action<Action<string>>? Browse { get; init; }

    /// <summary>What the line says at its end (a nickname).</summary>
    public string? Value { get; init; }

    /// <summary>[S-21288] A text of several lines: Enter starts the next one, and leaving the box keeps it, its breaks as line feeds.</summary>
    public bool Lines { get; init; }
}

/// <summary>[S-2302] [S-21288] What a text box holds, read as it is kept: a box of several lines breaks them with carriage returns, a kept text with line feeds.</summary>
public static class TypedText
{
    public static string Of(string box, bool lines)
    {
        ArgumentNullException.ThrowIfNull(box);
        return lines ? box.ReplaceLineEndings("\n") : box;
    }

    /// <summary>Whether <paramref name="box"/> holds something else than <paramref name="initial"/>: Escape takes it back; where not, the key is the page's.</summary>
    public static bool Changed(string box, string initial, bool lines) => Of(box, lines) != initial;
}

/// <summary>
/// [S-3542] An icon (one glyph, or none for the default): its submenu is the icon picker over every
/// Segoe Fluent glyph, its default cell <see cref="DefaultText"/> (a view's initials) named
/// <see cref="DefaultName"/>. <see cref="Glyph"/> is the line's own glyph (the icon that holds).
/// </summary>
public sealed record SettingsIcon(string Key, string Text, string? Glyph, string? Current, string? DefaultText, string DefaultName, Action<string?> Set) : SettingsLine(Key)
{
    /// <summary>[S-14322] What its picker's head says it holds while folded (<see cref="IconHead.Of"/>).</summary>
    public IconHead Head => IconHead.Of(Current, DefaultName, DefaultText);
}

/// <summary>
/// [S-14322] What an icon picker's head shows it holds while folded (owner, 2026-11-21: "the icon in the icon selector
/// configuration section does not show when it is not extended"), at the value's place as a choice's head says its
/// choice: the chosen glyph (<see cref="Glyph"/>), or for the default its words as its cell in the picker says them
/// (<see cref="Words"/>: "Initials (WK)", "Its own icon").
/// </summary>
public readonly record struct IconHead(string? Glyph, string? Words)
{
    /// <summary>The head of a picker holding <paramref name="current"/> (null: its default, named <paramref name="defaultName"/>, drawing <paramref name="defaultText"/>).</summary>
    public static IconHead Of(string? current, string defaultName, string? defaultText)
        => !string.IsNullOrEmpty(current) ? new IconHead(current, null)
            : new IconHead(null, string.IsNullOrEmpty(defaultText) ? defaultName : $"{defaultName} ({defaultText})");
}

/// <summary>A command: a click does it, and the menu stays.</summary>
public sealed record SettingsCommand(string Key, string Text, string? Glyph, Action Run) : SettingsLine(Key)
{
    /// <summary>[S-3716] It destroys something (Delete view): drawn in the critical colour.</summary>
    public bool Danger { get; init; }

    /// <summary>[S-3580] What it says at its end (the site a link opens: "lometics.com").</summary>
    public string? Value { get; init; }

    /// <summary>[S-2312] A line under its name (what a way to add an account brings).</summary>
    public string? Caption { get; init; }

    /// <summary>
    /// [S-3727] It asks first, in Windows' dialog (<see cref="SettingsConfirm.Question"/>), and only the answer does it (<see cref="SettingsConfirm.Done"/>). Null for a command that just does it.
    /// </summary>
    public SettingsConfirm? Confirm { get; init; }

    /// <summary>[S-23427] The word its button says for a moment once it has done it ("Copied"); null for one whose effect is seen.</summary>
    public string? Said { get; init; }

    /// <summary>
    /// [S-3727] A command asked first in Windows' dialog: only <paramref name="confirm"/>'s answer does it; its own
    /// <see cref="Run"/> does nothing (refusing beats destroying something unasked).
    /// </summary>
    public static SettingsCommand Asking(string key, string text, string? glyph, SettingsConfirm confirm)
    {
        ArgumentNullException.ThrowIfNull(confirm);
        return new SettingsCommand(key, text, glyph, static () => { }) { Confirm = confirm };
    }
}

/// <summary>
/// [S-3549] One thing of a list one manages (a view of Manage views): its icon and words, tools at its
/// end (Rename, Delete) whose keys work on it as it has the keyboard (F2, Delete), and its place in
/// the list's order (dragged, or Ctrl+Up / Down). A click on it does nothing of its own.
/// </summary>
public sealed record SettingsItem(string Key, string Text, string? Glyph, IReadOnlyList<SettingsTool> Tools) : SettingsLine(Key)
{
    /// <summary>[S-3732] Its place in the list, one move shared by the list's items.</summary>
    public SettingsOrder? Order { get; init; }

    /// <summary>[S-2310] A line under its words (a view's layout: which connected displays show it); null for none.</summary>
    public string? Caption { get; init; }
}

/// <summary>[S-3549] The key a tool of an item answers while the item has the keyboard.</summary>
public enum SettingsToolKey
{
    None,

    /// <summary>F2, as Explorer renames.</summary>
    Rename,

    /// <summary>Delete.</summary>
    Delete,
}

/// <summary>
/// [S-3549] A tool at a thing's head (a view's Duplicate and Delete, an account's Sign out): its glyph and its name (the
/// tooltip), its key, and what it does: a command (<see cref="Run"/>), or [S-2351] a question asked first in place
/// (<see cref="Confirm"/>: its card opens on the question, keyed by the tool's <see cref="Key"/>; only the answer does it).
/// </summary>
public sealed record SettingsTool(string Key, string Glyph, string Name, SettingsToolKey Shortcut)
{
    public Action? Run { get; init; }

    /// <summary>[S-2351] [S-3727] Asked first, in its thing's card; null for a tool that just does it.</summary>
    public SettingsConfirm? Confirm { get; init; }

    public bool Disabled { get; init; }
}

/// <summary>
/// [S-3727] [S-2351] An "are you sure?" asked in place, in the card of what asks it: the question, the words of the
/// button that does it (the critical colour where <paramref name="Danger"/>), what it does, and what goes with it.
/// Cancel, Escape or a press elsewhere do nothing.
/// </summary>
public sealed record SettingsConfirm(string Question, string Accept, Action Done, string? Detail = null, bool Danger = false);

/// <summary>
/// [S-3749] A link row: somewhere the user must go to do something (settings › Accounts, to add or manage an account),
/// <see cref="Owner"/> naming it (the tooltip says "Opens Accounts"), Windows' "open in new window" mark at its end;
/// <see cref="Run"/> closes the page and opens it. Never a copy of a setting it leads to.
/// </summary>
public sealed record SettingsLink(string Key, string Text, string? Glyph, string Owner, Action Run) : SettingsLine(Key)
{
    /// <summary>[S-20032] A line under its name: why the user would go there (no account signed in for what the widget shows).</summary>
    public string? Caption { get; init; }
}

/// <summary>
/// [S-2351] [S-3721] A line that asks for one line of text in place (a web address, a path, Rename…, Add…): its row says its
/// words and <see cref="Value"/> with the expand chevron, and opens in its own card on <see cref="Ask"/>'s field and accept.
/// Never a page of its own.
/// </summary>
public sealed record SettingsPrompt(string Key, string Text, string? Glyph, WidgetTextAsk Ask) : SettingsLine(Key)
{
    /// <summary>What it holds, at its end.</summary>
    public string? Value { get; init; }

    /// <summary>It destroys something: in the critical colour.</summary>
    public bool Danger { get; init; }

    /// <summary>[S-7513] Among a choice's lines (Custom…), it holds the choice: what it gave is in force; its row does not draw it yet.</summary>
    public bool Holds { get; init; }
}

/// <summary>
/// [S-3722] A search (a place, a symbol, a zone): its line shows <see cref="Value"/> (what is chosen) and opens on a box,
/// the answer for what is typed (the empty text included, asked as it opens) under it and <see cref="Fixed"/> after the
/// answers; typing settles for <see cref="Settle"/> before it is asked (zero for an answer in hand).
/// </summary>
public sealed record SettingsSearch(
    string Key,
    string Text,
    string? Glyph,
    string Placeholder,
    Func<string, CancellationToken, Task<SettingsSearchAnswer>> Find,
    IReadOnlyList<SettingsLine> Fixed,
    TimeSpan Settle = default) : SettingsLine(Key)
{
    /// <summary>What is chosen now, at the end of its line.</summary>
    public string? Value { get; init; }
}

/// <summary>[S-3722] What a search found: its lines (a pick chooses), or a word in their place (searching, no match, offline).</summary>
public sealed record SettingsSearchAnswer(IReadOnlyList<SettingsLine> Lines, string? Note = null);

/// <summary>
/// [S-2352] A searchable list of ticked lines (owner, 2026-12-11, of the screen-time widgets' hidden apps: "hidden apps should
/// just be a searchable list with a tick mark when the app is shown"): one card, a search box over every line whose words hold
/// what is typed (<see cref="Matching"/>), each a toggle drawn as a plain line with its check in the icon slot while on and
/// nothing there while off ([S-12952]); a click flips it and the list stays open. Nothing else: no page of its own, no add or
/// remove ([S-2351]). <see cref="Value"/> at the card's end says how many are ticked.
/// </summary>
public sealed record SettingsTicks(string Key, string Text, string? Glyph, string Placeholder, IReadOnlyList<SettingsToggle> Lines) : SettingsLine(Key)
{
    /// <summary>What the card says at its end (how many are ticked); null for nothing.</summary>
    public string? Value { get; init; }

    /// <summary>[S-2352] The lines whose words hold <paramref name="typed"/> (any case; trimmed; nothing typed: every line), in their order.</summary>
    public IReadOnlyList<SettingsToggle> Matching(string? typed)
    {
        var wanted = (typed ?? string.Empty).Trim();
        return wanted.Length == 0 ? Lines : [.. Lines.Where(l => l.Text.Contains(wanted, StringComparison.OrdinalIgnoreCase))];
    }
}
