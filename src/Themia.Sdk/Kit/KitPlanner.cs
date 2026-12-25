using Themia.Core.Widgets;

namespace Themia.Sdk.Kit;

/// <summary>
/// The row looks a kit list draws. Every look is the family's Row block ([S-6711]): one row of 28, 40
/// or 56 for the one, two or three lines its config states ([S-2440], [S-6712]), never by the length
/// of its text; the name (the item's title) primary, Strong for the one emphasised row
/// (unread, today), the value (the time) secondary at the end, a second line in Caption secondary, a
/// third in Caption tertiary; the lead a 16 glyph or the site's icon. No divider.
/// </summary>
public enum KitRowLook
{
    /// <summary>
    /// [S-7031] An article: the title, the time as its value, the source (with its icon as the lead)
    /// on the second line, the preview on the third. Rows in up to the spec's columns. Feeds.
    /// </summary>
    Rich,

    /// <summary>
    /// [S-7032] A message: the sender, the time as its value, the subject (and the account's badge
    /// after it) on the second line, the preview on the third; the lead the message's own glyph. Mail.
    /// </summary>
    TwoLine,

    /// <summary>[S-7032] The same row as <see cref="TwoLine"/> held to one line: the sender and the time.</summary>
    Line,

    /// <summary>
    /// [S-7037] An item with a check: the lead is the check (a ring, the accent's filled tick when done,
    /// the ring in the item's tone when it is late), the title struck through when done, the due as its
    /// value in the item's tone, the subtitle (a list's name) on the second line. Rows in one or two
    /// columns filled column by column, whole rows only, the done group under its heading, reordered
    /// by a drag, renamed in place, an add row under them ([S-7038]). Tasks.
    /// </summary>
    Check,
}

/// <summary>[S-7030] What the user chose for a kit list: the optional fields on.</summary>
public sealed record KitChoices(KitShow Shows)
{
    /// <summary>[S-7037] How many items the list holds (two columns only when one would not hold them).</summary>
    public int Count { get; init; }

    /// <summary>[S-7038] An item can be added (the add row has a purpose).</summary>
    public bool CanAdd { get; init; }

    /// <summary>[S-7037] One line per row (a compact style): the subtitle line left out.</summary>
    public bool OneLine { get; init; }

    /// <summary>
    /// [S-2440] [S-11580] The rows the list states (<see cref="IKitRows"/>; a list without its own, the
    /// kit's default six of one line): its plan is the same at every size in its range (its lines, one
    /// column, every field it has on), no tier decides it.
    /// </summary>
    public KitRowsChoice Rows { get; init; } = new(KitSizing.DefaultRows, 1);
}

/// <summary>[S-7030] The optional fields of a kit row, which a spec offers and the user may turn off.</summary>
[Flags]
public enum KitShow
{
    None = 0,

    /// <summary>The lead (an icon, the site's icon).</summary>
    Lead = 1,

    /// <summary>The subtitle line.</summary>
    Subtitle = 2,

    /// <summary>The preview lines.</summary>
    Preview = 4,

    /// <summary>The time.</summary>
    When = 8,

    /// <summary>The first badge (an account's name).</summary>
    Badges = 16,

    All = Lead | Subtitle | Preview | When | Badges,
}

/// <summary>
/// [S-7030] A kit list widget's shape: which look its rows have, which optional fields exist, how
/// many columns it may have, how its time is written, and its sentences. The widget's own data,
/// planned in one place, <see cref="KitPlanner.Plan"/>.
/// </summary>
/// <param name="Untitled">The title of an item that has none, in the current language.</param>
/// <param name="Empty">What the widget says when its sources answered with nothing ([S-7040]).</param>
public sealed record KitSpec(
    KitRowLook Look,
    KitShow Optional,
    Func<string> Untitled,
    Func<string> Empty,
    KitTime Time = KitTime.Age)
{
    /// <summary>[S-21600] How its items stand in a card of 600 and more: a sentence (a headline) in one column, a short item in equal columns (<see cref="Items.ItemFlow.Across"/>).</summary>
    public Items.ItemFlow Flow { get; init; } = Items.ItemFlow.One;

    /// <summary>[S-21600] The least width of a column of its items (<see cref="Items.ItemShape.ColumnLeast"/>).</summary>
    public double ColumnLeast { get; init; } = Items.ItemLayout.ColumnLeast;

    /// <summary>
    /// [S-7038] The check look's add row ("Add a task"), in the current language; its box says the same while it is empty
    /// ([S-15793]: a click changes nothing but the caret).
    /// </summary>
    public Func<string>? AddLabel { get; init; }

    /// <summary>
    /// [S-7073] The row's value is a reading (<see cref="KitItem.Value"/>: a battery's level), the
    /// item's point: the title ellipsises first.
    /// </summary>
    public bool Readings { get; init; }

    /// <summary>
    /// [S-2270] The rows tell unread from read by their names alone (a mailbox): the emphasised one
    /// (<see cref="KitItem.Emphasis"/>) BodyStrong in the primary role, every other Body in the secondary
    /// (<see cref="RowRules.Roles"/> quiet), so no lead glyph is needed to say it.
    /// </summary>
    public bool Unread { get; init; }

    /// <summary>
    /// [S-7065] A single click runs the item's primary action (<see cref="KitMenu.Primary"/>) as well as focusing it: a list
    /// whose rows do one light thing and open nothing heavy (a clipboard entry copied back, [S-1444]; a meeting opened in
    /// its calendar, [S-1268]). Every other list: a click focuses, a double-click or Enter runs it.
    /// </summary>
    public bool ClickRuns { get; init; }
}

/// <summary>[S-7030] What a kit list shows, the same at every size of its range; made by <see cref="KitPlanner.Plan"/>.</summary>
/// <param name="Columns">How many columns of rows, read left to right, then down.</param>
/// <param name="ColumnWidth">The width one column is laid out in (0 before the box is measured).</param>
/// <param name="Lines">[S-6712] The lines every row shows (1 to 3); its height is <see cref="RowHeight"/>.</param>
/// <param name="Lead">The row carries its lead.</param>
/// <param name="Subtitle">The subtitle (with the badge after it, <see cref="Badges"/>) on the second line.</param>
/// <param name="Preview">The preview: on the third line under a subtitle, else on the second.</param>
/// <param name="When">The time, as the row's value.</param>
/// <param name="Badges">[S-7032] The first badge after the subtitle.</param>
/// <param name="RowHeight">The rows' one height: <see cref="FamilyShape.RowHeight"/> of <see cref="Lines"/> in whole cells, its one fixed size ([S-14810], <see cref="KitPlanner.Reach"/>).</param>
/// <param name="HeadingHeight">[S-12834] [S-21609] A group heading's height: 30 in whole cells, whatever its rows' (<see cref="KitPlanner.Heading"/>).</param>
public readonly record struct KitPlan(
    KitRowLook Look,
    int Columns,
    double ColumnWidth,
    int Lines,
    bool Lead,
    bool Subtitle,
    bool Preview,
    bool When,
    bool Badges = false,
    double RowHeight = FamilyShape.Row1,
    double HeadingHeight = FamilyShape.Row1)
{
    /// <summary>[S-17332] The rows are the item base's row in this density; null: the family's rows of <see cref="Lines"/> lines.</summary>
    public Items.ItemDensity? Density { get; init; }

    /// <summary>[S-7038] The add row under the list.</summary>
    public bool AddRow { get; init; }

    /// <summary>[S-7037] A group's heading over its rows (the done ones).</summary>
    public bool Headings { get; init; }

    /// <summary>[S-7037] The time only when it is urgent (overdue, today).</summary>
    public bool UrgentOnly { get; init; }

    /// <summary>[S-7037] The time in its long words, with its date.</summary>
    public bool LongWhen { get; init; }

    /// <summary>
    /// [S-14810] The rows as laid (<see cref="ItemSize.Rows"/>): their one fixed size, how many the room reaches (the last
    /// cut by its end), the room and the raster their edges fall on (<see cref="KitHeights"/>).
    /// </summary>
    public RowReach Reach { get; init; }

    /// <summary>[S-14811] The add row's height under the rows, its own optimal (<see cref="ItemSize.RowsAbove"/>); 0 where none.</summary>
    public double FootHeight => Reach.Foot;

    /// <summary>[S-12807] [S-14810] The plan's rows laid as <paramref name="reach"/> says: their pitch, touching, the add row under them.</summary>
    public KitPlan With(RowReach reach) => this with { RowHeight = reach.Pitch, Reach = reach };
}

/// <summary>
/// [S-11580] The kit's planner, the one place a kit list's plan is made: the rows, lines, columns and
/// fields its config states ([S-2440]), the same at every size of its range ([S-11800]). Rows are the
/// family's ([S-6711], [S-6712]).
/// </summary>
public static class KitPlanner
{
    /// <param name="shows">The optional fields the user has on (the spec's <see cref="KitSpec.Optional"/> bounds them).</param>
    public static KitPlan Plan(WidgetArea area, KitSpec spec, KitShow shows) => Plan(area, spec, new KitChoices(shows));

    /// <param name="choices">What the user chose: the optional fields (bounded by the spec's <see cref="KitSpec.Optional"/>).</param>
    public static KitPlan Plan(WidgetArea area, KitSpec spec, KitChoices choices)
    {
        ArgumentNullException.ThrowIfNull(spec);
        ArgumentNullException.ThrowIfNull(choices);

        return spec.Look switch
        {
            KitRowLook.Check => KitChecks.Plan(area, spec, choices),
            _ => Rows(area, spec, choices),
        };
    }

    /// <summary>[S-21609] A group heading's height in <paramref name="area"/>: one Compact row, in every item size.</summary>
    public static double Heading(WidgetArea area) => area.IsMeasured ? ItemSize.Optimal(FamilyShape.Row1, area.Grid()) : FamilyShape.Row1;

    /// <summary>
    /// [S-12807] [S-12815] The height a list has for its rows in <paramref name="area"/>: from the card's top edge
    /// (the list stands the inset over the view's top) to its foot edge.
    /// </summary>
    public static double ListHeight(WidgetArea area) => Math.Max(0, area.Height + FamilySpace.Inset);

    /// <summary>
    /// [S-6712] [S-14810] The room a list's rows stand in down a list <paramref name="height"/> tall: the
    /// rows at their fixed size from its top, the last one its end reaches cut.
    /// </summary>
    public static double ListRoom(double height) => double.IsFinite(height) ? Math.Max(0, height) : 0;

    /// <summary>
    /// [S-12807] [S-14810] Rows of <paramref name="lines"/> lines in <paramref name="area"/> (less
    /// <paramref name="reserved"/>: an add row): at their one fixed size, touching, from the view's top,
    /// as many as the card reaches (<see cref="ItemSize.Rows"/>); one before the box is measured.
    /// </summary>
    public static RowReach Reach(WidgetArea area, int lines, double reserved = 0, bool edge = true)
        => area.IsMeasured ? ItemSize.Rows(Math.Max(0, area.Height), lines, area.Grid(), reserved, edge) : ItemSize.Natural(lines, area.Grid());

    /// <summary>[S-17332] <see cref="Reach"/> for the rows <paramref name="rows"/> states: a density's row, else its lines'.</summary>
    public static RowReach Reach(WidgetArea area, KitRowsChoice rows, double reserved = 0, bool edge = true)
        => rows.Density is null ? Reach(area, rows.Lines, reserved, edge)
            : area.IsMeasured ? ItemSize.RowsOf(Math.Max(0, area.Height), rows.RowNatural, area.Grid(), reserved, edge) : ItemSize.NaturalOf(rows.RowNatural, area.Grid());


    /// <summary>[S-21600] The columns of a list's rows in <paramref name="area"/>: the list item's rule (<see cref="Items.ItemLayout.Columns"/>), by the width alone; a family row has one.</summary>
    internal static int ColumnsOf(WidgetArea area, KitSpec spec, KitRowsChoice rows)
        => rows.Density is null || !area.IsMeasured ? 1 : Items.ItemLayout.Columns(area.Width, spec.Flow, spec.ColumnLeast);

    private static KitPlan Rows(WidgetArea area, KitSpec spec, KitChoices choices)
    {
        var on = choices.Shows & spec.Optional;
        bool Has(KitShow field) => (on & field) == field;

        return Sized(area, spec, choices.Rows, Has);
    }

    /// <summary>
    /// [S-2440] A list that states its rows: one column, the lines it chose (a one-line look keeps one),
    /// every field it has on whatever the width (text is cut with its ellipsis, never dropped), the
    /// subtitle on the second line where it has two, the preview where the lines leave room.
    /// </summary>
    private static KitPlan Sized(WidgetArea area, KitSpec spec, KitRowsChoice rows, Func<KitShow, bool> has)
    {
        // [S-17332] A density's rows have its lines: Regular two, Compact one.
        var lines = spec.Look == KitRowLook.Line ? 1 : rows.Density is { } density ? Items.ItemDensities.Lines(density) : KitSizing.ClampLines(rows.Lines, KitSizing.MaxLines);
        // [S-17331] A Compact row stands its subtitle after its title on its one line.
        var subtitle = (has(KitShow.Subtitle) || has(KitShow.Badges)) && (lines >= 2 || rows.Density == Items.ItemDensity.Compact);
        // [S-17332] A Regular row's one second line holds the preview too, after the subtitle: no third line, no third height.
        var preview = has(KitShow.Preview) && (rows.Density is Items.ItemDensity.Regular or Items.ItemDensity.Dense || lines >= (subtitle ? 3 : 2));
        var columns = ColumnsOf(area, spec, rows);
        return new KitPlan(spec.Look, columns, Math.Max(0, area.Width) / columns, lines, has(KitShow.Lead), subtitle, preview, has(KitShow.When), has(KitShow.Badges) && subtitle, HeadingHeight: Heading(area)) { Density = rows.Density }
            .With(rows.Density is null ? Reach(area, lines) : Reach(area, rows));
    }
}
