using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;

namespace Themia.Widget.WeatherForecast;

/// <summary>[S-21211] What a card of the forecast is at one size.</summary>
public enum ForecastForm
{
    /// <summary>Days with their parts under each other, in a low card today alone: a card too narrow for a day's name beside its high.</summary>
    Today,

    /// <summary>Days as small rows of name, sky, high and low; side by side in a card of one line.</summary>
    Narrow,

    /// <summary>[S-21212] The days as rows.</summary>
    Table,

    /// <summary>[S-21214] The days as cells.</summary>
    Grid,

    /// <summary>[S-21215] The days side by side over their temperatures.</summary>
    Curve,
}

/// <summary>A day's place: its number among the held days and its box in the days' room.</summary>
public readonly record struct ForecastPlace(int Index, double X, double Y, double Width, double Height)
{
    public double Bottom => Y + Height;
}

/// <summary>
/// [S-21211] The forecast's one arrangement: which form a box takes and how the days are laid in it, from its top. The body is the days alone: the
/// sentence is the title bar's ([S-21210]). Pure; every length a whole DIP that grows with the user's text size.
/// </summary>
/// <param name="Form">What the card is.</param>
/// <param name="Height">Their room, to the card's foot.</param>
/// <param name="ItemWidth">One day's box.</param>
/// <param name="ItemHeight">One day's box.</param>
/// <param name="Across">How many days stand side by side.</param>
/// <param name="Down">[S-21213] Days in a column where the days run down columns; 0: they run across, line by line, and scroll.</param>
/// <param name="Gap">The room between two days (a grid's on no card).</param>
public sealed record ForecastPlan(ForecastForm Form, double Height, double ItemWidth, double ItemHeight, int Across, int Down, double Gap)
{
    /// <summary>The most days it asks for and shows: open-meteo's own.</summary>
    public const int MostDays = 14;

    /// <summary>[S-21214] A grid's cell.</summary>
    public const double CellWidth = 80, CellHeight = 100;

    /// <summary>[S-21213] The least of a column where the days stand in several.</summary>
    public const double ColumnWidth = 300;

    private const double RowsWidth = 60, NarrowWidth = 100, DayWidth = 160, LineWidth = 200, LinesFrom = 60, CurveWidth = 120, BlockHeight = 60;

    /// <summary>[S-21186] Whether the days carry the old forecast's mark: no title bar says it.</summary>
    public bool Marks { get; init; }

    /// <summary>[S-21218] Whether every row keeps the mark's room at its end, so the columns stay at one place; else it takes the place of one part of its own row.</summary>
    public bool Keeps { get; init; }

    /// <summary>What a day's parts have of its box.</summary>
    public double PartsWidth => ItemWidth - (Keeps && Form == ForecastForm.Table ? KeptRoom : 0);

    private const double KeptRoom = FamilyShape.Icon + FamilySpace.S2, SmallRoom = FamilyShape.Icon + FamilySpace.S1;

    /// <summary>The day that carries the mark with line <paramref name="first"/> at the top, <paramref name="days"/> held: the first, but in a grid, in columns and in a line that has room after it the one at the card's top end; -1: none.</summary>
    public int MarkedDay(int days, int first)
        => !Marks || Form == ForecastForm.Curve ? -1 : Down > 0 ? Math.Min((days - 1) / Down, Across - 1) * Down
            : Form == ForecastForm.Grid || (Form == ForecastForm.Narrow && Keeps) ? Math.Min(days, (first + 1) * Across) - 1
            : first * Across;

    /// <summary>Whether it lists days (a card of today alone does not).</summary>
    public bool Lists => Form != ForecastForm.Today || ItemHeight < Height;

    /// <summary>[S-21211] The form of <paramref name="box"/>.</summary>
    /// <param name="style">The style.</param>
    /// <param name="box">The card and its bar.</param>
    /// <param name="days">How many days are held.</param>
    /// <param name="apart">The room between two cells (0 on a card).</param>
    /// <param name="widths">How wide the days' parts are.</param>
    /// <param name="old">Whether the forecast is an old one.</param>
    public static ForecastPlan Of(ForecastStyle style, AnswerBox box, int days, ForecastWidths widths, double apart = 0, bool old = false)
    {
        ArgumentNullException.ThrowIfNull(widths);

        // [S-21186] Where no title bar says it, the days do.
        var plan = Laid(style, box, days, widths, apart);
        var marks = old && box.Bar <= 0;
        if (marks && plan.Form == ForecastForm.Narrow)
        {
            // Beside the days, where they say as much in the rest.
            var rest = Math.Floor((box.Width - SmallRoom) / plan.Across);
            var keeps = widths.Narrow(rest, box.Bare) is { } less && widths.Narrow(plan.ItemWidth, box.Bare) is { } all && (less.Sky, less.Low) == (all.Sky, all.Low);
            return plan with { Marks = true, Keeps = keeps, ItemWidth = keeps ? rest : plan.ItemWidth };
        }

        return plan with
        {
            Marks = marks,
            Keeps = marks && plan.Form == ForecastForm.Table && widths.SaysAsMuch(plan.ItemWidth - KeptRoom, plan.ItemWidth, box.Bare),
        };
    }

    /// <summary>[S-24471] What a style needs under the title bar: a day's row, a line of cells, the curve.</summary>
    public static double LeastBody(ForecastStyle style) => style switch
    {
        ForecastStyle.Grid => CardForms.Of(CellHeight),
        ForecastStyle.Curve => CardForms.Of(ForecastCurve.Least),
        _ => CardForms.Row,
    };

    private static ForecastPlan Laid(ForecastStyle style, AnswerBox box, int days, ForecastWidths widths, double apart)
    {
        var scale = CardForms.Grown;
        var (w, h) = ((box.Width / scale) + LayoutMath.Tolerance, (box.Height / scale) + LayoutMath.Tolerance);
        double Of(double length) => CardForms.Of(length);
        ForecastPlan Rows(ForecastForm form, int across = 1)
            => new(form, box.Body, Math.Floor(box.Width / across), h < LinesFrom ? box.Body : CardForms.Row, across, 0, 0);

        // A row says at least a day's name and its high; one line of them in a low card has as many days beside each other as it is wide.
        if (w < RowsWidth || (w < NarrowWidth && widths.Narrow(box.Width, box.Bare) is null))
        {
            // From two of them a high card has days under each other, where their names stand.
            return box.Body + LayoutMath.Tolerance >= 2 * Of(BlockHeight) && widths.LeastName + (2 * FamilySpace.LeastInset) <= box.Width
                ? new ForecastPlan(ForecastForm.Today, box.Body, box.Width, Of(BlockHeight), 1, 0, 0)
                : new ForecastPlan(ForecastForm.Today, box.Body, box.Width, box.Body, 1, 1, 0);
        }

        // [S-21215] A curve wherever its lines have their room: under that the days as rows say as much and fill the card.
        if (style == ForecastStyle.Curve && w >= CurveWidth && box.Body + LayoutMath.Tolerance >= Of(ForecastCurve.Least))
        {
            var columns = Math.Clamp((int)Math.Floor((box.Width + LayoutMath.Tolerance) / Of(ForecastCurve.Column)), 1, Math.Max(1, Math.Min(days, MostDays)));
            return new ForecastPlan(ForecastForm.Curve, box.Body, box.Width / columns, box.Body, columns, 0, 0);
        }

        if (w < DayWidth || (w >= LineWidth && h < LinesFrom))
        {
            return Rows(ForecastForm.Narrow, Math.Clamp((int)(w / NarrowWidth), 1, Math.Max(1, days)));
        }

        if (style == ForecastStyle.Grid && box.Body + LayoutMath.Tolerance >= Of(CellHeight))
        {
            var (width, height) = (Of(CellWidth), Of(CellHeight));
            var across = Math.Max(1, (int)Math.Floor((box.Width + apart + LayoutMath.Tolerance) / (width + apart)));

            // [S-21214] On no card the cells stand closer where only that keeps the last line of them whole.
            var lines = (int)Math.Floor((box.Body + FamilySpace.S1 + LayoutMath.Tolerance) / (height + FamilySpace.S1));
            apart = lines > 1 ? Math.Min(apart, Math.Floor((box.Body - (lines * height) + LayoutMath.Tolerance) / (lines - 1))) : apart;
            return new ForecastPlan(ForecastForm.Grid, box.Body, width, height, across, 0, apart);
        }

        // [S-21213] As many columns as each still says all that a single one says in this box.
        var beside = Math.Max(1, (int)Math.Floor(w / ColumnWidth));
        while (beside > 1 && !widths.SaysAsMuch(Math.Floor(box.Width / beside), box.Width, box.Bare))
        {
            beside--;
        }

        if (beside == 1)
        {
            return Rows(ForecastForm.Table);
        }

        // The days run down, the first column first, whole ones; as many in each as the held days need.
        var down = Math.Max(1, Math.Min((int)Math.Floor((box.Body + LayoutMath.Tolerance) / CardForms.Row), (int)Math.Ceiling(days / (double)beside)));
        return new ForecastPlan(ForecastForm.Table, box.Body, Math.Floor(box.Width / beside), CardForms.Row, beside, down, 0);
    }

    /// <summary>The lines of <paramref name="days"/> held days.</summary>
    public int Lines(int days) => Down > 0 ? Down : (int)Math.Ceiling(Math.Max(0, days) / (double)Across);

    /// <summary>One turn of the wheel: a line and the gap after it.</summary>
    public double Step => ItemHeight + Gap;

    /// <summary>The last line that can stand first; 0: every day shows, or they do not scroll.</summary>
    public int LastFirst(int days) => Down > 0 || Form == ForecastForm.Curve ? 0 : Themia.Sdk.Items.ItemScroll.LastFirst(Lines(days), Step, Height + Gap);

    /// <summary>Whether days follow under the ones shown when line <paramref name="first"/> stands first.</summary>
    public bool More(int days, int first) => Down == 0 && Form != ForecastForm.Curve && first < LastFirst(days);

    /// <summary>The days the card reaches with line <paramref name="first"/> at the top, the last cut by its foot.</summary>
    public IReadOnlyList<ForecastPlace> Lay(int days, int first = 0)
    {
        var places = new List<ForecastPlace>();
        first = Math.Clamp(first, 0, LastFirst(days));
        for (var i = 0; i < days; i++)
        {
            var (column, line) = Down > 0 ? (i / Down, i % Down) : (i % Across, (i / Across) - first);
            var y = line * Step;
            if (line >= 0 && column < Across && y < Height - LayoutMath.Tolerance)
            {
                places.Add(Form == ForecastForm.Curve
                    ? new ForecastPlace(i, Math.Round(i * ItemWidth), 0, Math.Round((i + 1) * ItemWidth) - Math.Round(i * ItemWidth), ItemHeight)
                    : new ForecastPlace(i, column * (ItemWidth + Gap), y, ItemWidth + (Keeps && Form == ForecastForm.Narrow && Across == 1 ? SmallRoom : 0), ItemHeight));
            }
        }

        return places;
    }

    // ---- the natural sizes ------------------------------------------------------------------------------

    /// <summary>[S-21211] A new card without its bar: six rows, two lines of cells, the curve.</summary>
    public static (double Width, double Height) Natural(ForecastStyle style, double apart)
    {
        const double foot = 4;
        return style == ForecastStyle.Grid
            ? ((GridAcross * CellWidth) + ((GridAcross - 1) * apart), (GridLines * CellHeight) + ((GridLines - 1) * apart) + foot)
            : (ColumnWidth, (TableRows * RowHeight) + foot);
    }

    private const int GridAcross = 4, GridLines = 2, TableRows = 6;
    private const double RowHeight = 30;
}
