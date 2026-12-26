using Themia.Sdk.Kit;

namespace Themia.Core.Settings;

/// <summary>
/// [S-2302] What a row of a settings page is, Karpo's row vocabulary (karpo-app, docs/widgets.md §575,
/// §594, §670): the page draws every row by its kind, and a kind is decided here once for the
/// settings' lines and the selection's entries alike, so two rows that do the same are drawn alike.
/// </summary>
public enum SettingsRowKind
{
    /// <summary>A switch with On / Off before it.</summary>
    Toggle,

    /// <summary>A number box: 240 × 32, − and + inside, a typed value held to the range.</summary>
    Number,

    /// <summary>[S-20122] An amount picked from an ordered row of them: a slider whose stops are the values, the chosen one's words at its end.</summary>
    Steps,

    /// <summary>[S-20123] A number with a natural range: a slider, its value in a box at its end.</summary>
    Range,

    /// <summary>[S-20124] A day, a time of day or both: a box that takes it typed, opening on the month's days and the clock.</summary>
    Moment,

    /// <summary>A text box: 240 × 32; Enter or leaving keeps it, Escape restores it.</summary>
    Text,

    /// <summary>An action button at the row's end.</summary>
    Action,

    /// <summary>[S-3749] A link row: somewhere the user must go to do something (an account to add or manage), the open mark at its end.</summary>
    Link,

    /// <summary>One of the user's own things (a view): icon buttons at its end, dragged or Ctrl+Up / Down to reorder.</summary>
    Item,

    /// <summary>Words only (a reading, a note, what went wrong).</summary>
    Note,

    /// <summary>[S-3571] Gauges side by side: what is used of an allowance.</summary>
    Gauges,

    /// <summary>[S-22971] Things picked by their pictures, side by side.</summary>
    Tiles,

    /// <summary>[S-24352] The styles as tiles under their own head, bare on the page.</summary>
    Styles,

    /// <summary>[S-24351] A short choice of one: its options as buttons in one row at the line's end.</summary>
    Buttons,

    /// <summary>A heading inside a card (a group of a sub-page).</summary>
    Heading,

    /// <summary>An option of a choice standing open on the card (a radio row, 36 tall).</summary>
    Radio,

    /// <summary>A choice of one as an inline picker: an expander whose radio rows open inside the card.</summary>
    Choice,

    /// <summary>A long choice as an inline lookup: a search box over at most eight results and a status line.</summary>
    Lookup,

    /// <summary>A colour or a fill as an inline picker: the swatches, then the custom picker.</summary>
    Colour,

    /// <summary>A font as an inline picker.</summary>
    Font,

    /// <summary>An icon as an inline picker.</summary>
    Icon,

    /// <summary>[S-24106] A widget's looks as pictures of it, behind their dropdown.</summary>
    Looks,

    /// <summary>A group of rows opened inside its card (the one second level a card has).</summary>
    Expander,

    /// <summary>
    /// [S-2351] One line of text asked in place (Rename…, Add…): a card's head with its words, what it holds and the expand
    /// chevron, whose one inner level is the field and its accept (<see cref="AskInPlace"/>). Never a page of its own.
    /// </summary>
    Ask,

    /// <summary>A page of its own under this one, behind a back head (a view's list of desktop icons): many lines, never one input.</summary>
    SubPage,

    /// <summary>Where one card ends and the next begins.</summary>
    Break,

    /// <summary>[S-2311] The Appearance's live preview: real cards, bare on the page.</summary>
    Preview,
}

/// <summary>[S-2302] The rules that sort a page's lines into rows and cards. Pure.</summary>
public static class SettingsRows
{
    /// <summary>
    /// [S-2302] The kind of <paramref name="line"/>. A submenu opens inside its card (an expander) unless it
    /// is a page of its own (<see cref="SettingsSubmenu.Page"/>) or holds a submenu itself: a card has one
    /// level opened inside it and never a third ([S-2303], Karpo's §594).
    /// </summary>
    public static SettingsRowKind KindOf(SettingsLine line)
    {
        ArgumentNullException.ThrowIfNull(line);
        return line switch
        {
            SettingsToggle => SettingsRowKind.Toggle,
            SettingsSlider { Free: true } or SettingsDuration => SettingsRowKind.Number,
            SettingsSlider => SettingsRowKind.Range,
            SettingsSteps => SettingsRowKind.Steps,
            SettingsMoment => SettingsRowKind.Moment,
            SettingsField or SettingsAsk => SettingsRowKind.Text,
            SettingsPrompt => SettingsRowKind.Ask,
            SettingsLink => SettingsRowKind.Link,
            SettingsSearch => SettingsRowKind.Lookup,

            // [S-2352] A searchable list of ticked lines: the lookup's box over its own lines.
            SettingsTicks => SettingsRowKind.Lookup,

            // [S-2351] A command asked first asks in place, in its own card.
            SettingsCommand => SettingsRowKind.Action,
            SettingsItem => SettingsRowKind.Item,
            SettingsNote or SettingsReading => SettingsRowKind.Note,
            SettingsGauges => SettingsRowKind.Gauges,
            SettingsTiles => SettingsRowKind.Tiles,
            SettingsHeading => SettingsRowKind.Heading,
            SettingsRadio => SettingsRowKind.Radio,
            SettingsChoice { Filter: not null } => SettingsRowKind.Lookup,
            SettingsChoice { Look: ChoiceLook.Buttons } => SettingsRowKind.Buttons,
            SettingsChoice { Look: ChoiceLook.Styles } => SettingsRowKind.Styles,
            SettingsChoice => SettingsRowKind.Choice,
            SettingsColour or SettingsFill => SettingsRowKind.Colour,
            SettingsFont => SettingsRowKind.Font,
            SettingsIcon => SettingsRowKind.Icon,
            SettingsSubmenu submenu => IsPage(submenu) ? SettingsRowKind.SubPage : SettingsRowKind.Expander,
            SettingsSeparator => SettingsRowKind.Break,
            SettingsPreview => SettingsRowKind.Preview,
            _ => throw new ArgumentOutOfRangeException(nameof(line), line.GetType().Name, "a settings line no page draws"),
        };
    }

    /// <summary>
    /// [S-2303] A submenu that is a page of its own: marked so, or one whose own lines open further; [S-3729] never one
    /// that opens inside its card whatever it holds (<see cref="SettingsSubmenu.Inline"/>).
    /// </summary>
    public static bool IsPage(SettingsSubmenu submenu)
    {
        ArgumentNullException.ThrowIfNull(submenu);
        return !submenu.Inline && (submenu.Page || submenu.Lines.Any(l => l is SettingsSubmenu));
    }

    /// <summary>
    /// [S-2304] The cards of a section, Windows' settings cards: each row a card of its own, with the notes
    /// under it (what holds against it, how a try went: they only matter after it); options of a choice
    /// standing open, and the user's own things of one list, share one card; a heading's card holds the
    /// rows under it to the next break. A break ends a card; no card is empty.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<SettingsLine>> Cards(IReadOnlyList<SettingsLine> lines) => Cards(lines, KindOf);

    /// <summary>[S-2304] The same parting for any rows whose kinds are known (a page's rows built from the selection's lines).</summary>
    public static IReadOnlyList<IReadOnlyList<T>> Cards<T>(IReadOnlyList<T> rows, Func<T, SettingsRowKind> kind)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(kind);

        var cards = new List<IReadOnlyList<T>>();
        var card = new List<T>();
        var headed = false;
        SettingsRowKind? last = null;
        void Close()
        {
            if (card.Count > 0)
            {
                cards.Add(card);
                card = [];
            }

            headed = false;
            last = null;
        }

        foreach (var row in rows)
        {
            var now = kind(row);
            switch (now)
            {
                case SettingsRowKind.Break:
                    Close();
                    continue;
                case SettingsRowKind.Heading:
                    Close();
                    headed = true;
                    break;
                case SettingsRowKind.Note or SettingsRowKind.Gauges or SettingsRowKind.Tiles:
                    break;
                case SettingsRowKind.Radio or SettingsRowKind.Item when last == now:
                    break;
                default:
                    if (!headed)
                    {
                        Close();
                    }

                    break;
            }

            card.Add(row);
            last = now;
        }

        Close();
        return cards;
    }

    /// <summary>
    /// [S-20120] The level of what a row of <paramref name="level"/> opens: the row's own, so it starts where the row's name does; one
    /// further in for a child section (<paramref name="inset"/>, a row belonging to the one before it, [S-20037]).
    /// </summary>
    public static int Opened(int level, bool inset = false) => level + (inset ? 1 : 0);

    /// <summary>[S-20120] The level of each of <paramref name="rows"/>, the rows a row of <paramref name="level"/> opened (<see cref="Opened"/>).</summary>
    public static IReadOnlyList<int> Levels<T>(IReadOnlyList<T> rows, int level, Func<T, bool> inset)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(inset);
        return [.. rows.Select(r => Opened(level, inset(r)))];
    }

    /// <summary>
    /// [S-2305] A row is 60 DIPs tall where it has a caption under its name, else 48 (Karpo's one line
    /// and two). A note is as tall as its words; that is the page's to measure.
    /// </summary>
    public static double Height(bool caption) => caption ? ShellMetrics.Page.TwoLines : ShellMetrics.Page.OneLine;
}
