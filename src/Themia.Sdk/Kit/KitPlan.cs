using Themia.Core.Widgets;

namespace Themia.Sdk.Kit;

/// <summary>[S-7030] What the user chose for a kit list: the optional fields on.</summary>
public sealed record KitChoices(KitShow Shows)
{
    /// <summary>[S-7038] An item can be added (the add row has a purpose).</summary>
    public bool CanAdd { get; init; }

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
/// [S-7030] A kit list widget's shape: which optional fields exist, how
/// many columns it may have, how its time is written, and its sentences. The widget's own data.
/// </summary>
/// <param name="Untitled">The title of an item that has none, in the current language.</param>
/// <param name="Empty">What the widget says when its sources answered with nothing ([S-7040]).</param>
public sealed record KitSpec(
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
}

/// <summary>[S-7030] What a kit list shows, the same at every size of its range; made by <see cref="KitChecks.Plan"/>.</summary>
/// <param name="Columns">How many columns of rows, read left to right, then down.</param>
/// <param name="ColumnWidth">The width one column is laid out in (0 before the box is measured).</param>
/// <param name="Lines">[S-6712] The lines every row shows (1 to 3); its height is <see cref="RowHeight"/>.</param>
/// <param name="Lead">The row carries its lead.</param>
/// <param name="Subtitle">The subtitle on the second line.</param>
/// <param name="When">The time, as the row's value.</param>
/// <param name="RowHeight">The rows' one height: <see cref="FamilyShape.RowHeight"/> of <see cref="Lines"/> in whole cells, its one fixed size ([S-14810], <see cref="ItemSize.Rows"/>).</param>
/// <param name="HeadingHeight">[S-12834] [S-21609] A group heading's height: 30 in whole cells, whatever its rows' (<see cref="KitChecks.Heading"/>).</param>
public readonly record struct KitPlan(
    int Columns,
    double ColumnWidth,
    int Lines,
    bool Lead,
    bool Subtitle,
    bool When,
    double RowHeight = FamilyShape.Row1,
    double HeadingHeight = FamilyShape.Row1)
{
    /// <summary>[S-17332] The rows are the item base's row in this density; null: the family's rows of <see cref="Lines"/> lines.</summary>
    public Items.ItemDensity? Density { get; init; }

    /// <summary>[S-7038] The add row under the list.</summary>
    public bool AddRow { get; init; }

    /// <summary>[S-7037] A group's heading over its rows (the done ones).</summary>
    public bool Headings { get; init; }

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
