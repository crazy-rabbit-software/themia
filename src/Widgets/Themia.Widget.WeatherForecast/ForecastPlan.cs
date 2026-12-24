using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;

namespace Themia.Widget.WeatherForecast;

/// <summary>[S-21211] What a card of the forecast is at one size.</summary>
public enum ForecastForm
{
    /// <summary>Today alone, in the frame's own small forms.</summary>
    Today,

    /// <summary>Today as a stack, the next days under it as low rows: a narrow card.</summary>
    Stack,

    /// <summary>Days as small rows of name, sky, high and low.</summary>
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
/// [S-21211] The forecast's one arrangement: which form a box takes, whether the sentence stands over the days, where the days start and how
/// they are laid. Pure; every length a whole DIP that grows with the user's text size.
/// </summary>
/// <param name="Form">What the card is.</param>
/// <param name="Says">Whether the sentence stands over the days.</param>
/// <param name="Top">Where the days start in the body.</param>
/// <param name="Height">Their room, to the card's foot.</param>
/// <param name="ItemWidth">One day's box.</param>
/// <param name="ItemHeight">One day's box.</param>
/// <param name="Across">How many days stand side by side.</param>
/// <param name="Down">[S-21213] Days in a column where the days run down columns; 0: they run across, line by line, and scroll.</param>
/// <param name="Gap">The room between two days (a grid's on no card).</param>
public sealed record ForecastPlan(ForecastForm Form, bool Says, double Top, double Height, double ItemWidth, double ItemHeight, int Across, int Down, double Gap)
{
    /// <summary>The most days it asks for and shows: open-meteo's own.</summary>
    public const int MostDays = 14;

    /// <summary>[S-21214] A grid's cell.</summary>
    public const double CellWidth = 80, CellHeight = 100;

    /// <summary>[S-21213] From here days stand in columns, one for every <see cref="ColumnWidth"/>.</summary>
    public const double ColumnsFrom = 600, ColumnWidth = 300;

    /// <summary>[S-21210] The sentence stands where this much stays for rows, and for cells, under it.</summary>
    private const double RowsLeast = 120, CellsLeast = 100;

    /// <summary>The narrowest curve and the lowest; a lower one is the table.</summary>
    private const double CurveWidth = 160, CurveHeight = 200;

    private const double DayWidth = 160, DayHeight = 100, PanelHeight = 130, NarrowWidth = 100, StackHeight = 110;
    private const double LowRow = 20, RowsOver = 5;

    /// <summary>Whether it lists days (a card of today alone does not).</summary>
    public bool Lists => Form != ForecastForm.Today;

    /// <summary>Whether the frame's block stands for the face: a list of days, its sentence over them.</summary>
    public bool Blocks => Lists && Form != ForecastForm.Stack;

    /// <summary>[S-21211] The form of <paramref name="box"/>; <paramref name="stacks"/>: a day's name and its high fit beside each other in its width.</summary>
    /// <param name="style">The style.</param>
    /// <param name="box">The card and its bar.</param>
    /// <param name="days">How many days are held.</param>
    /// <param name="apart">The room between two cells (0 on a card).</param>
    /// <param name="stacks">Whether the low rows of a narrow card fit.</param>
    public static ForecastPlan Of(ForecastStyle style, AnswerBox box, int days, double apart = 0, bool stacks = true)
    {
        var scale = CardForms.Grown;
        var (w, h) = ((box.Width / scale) + LayoutMath.Tolerance, (box.Height / scale) + LayoutMath.Tolerance);
        double Of(double length) => CardForms.Of(length);
        ForecastPlan Rows(ForecastForm form, double top, double row) => new(form, false, top, Math.Max(0, box.Body - top), box.Width, row, 1, 0, 0);

        if (w < NarrowWidth)
        {
            return h >= StackHeight && stacks && days > 1 ? Rows(ForecastForm.Stack, StackTop, Of(LowRow)) : Rows(ForecastForm.Today, 0, 0);
        }

        if (w < DayWidth)
        {
            return h >= PanelHeight ? Rows(ForecastForm.Narrow, Of(RowsOver), CardForms.Row) : Rows(ForecastForm.Today, 0, 0);
        }

        if (h < DayHeight)
        {
            return Rows(ForecastForm.Today, 0, 0);
        }

        var block = AnswerPlan.BlockBand;
        var under = box.Body - block;
        if (style == ForecastStyle.Curve && w >= CurveWidth && h >= CurveHeight)
        {
            var columns = Math.Clamp((int)Math.Floor((box.Width + LayoutMath.Tolerance) / Of(ForecastCurve.Column)), 1, Math.Max(1, Math.Min(days, MostDays)));
            return new ForecastPlan(ForecastForm.Curve, true, block, under, box.Width / columns, under, columns, 0, 0);
        }

        if (style == ForecastStyle.Grid && h >= PanelHeight)
        {
            var says = under + LayoutMath.Tolerance >= Of(CellsLeast);
            var (width, height) = (Of(CellWidth), Of(CellHeight));
            var across = Math.Max(1, (int)Math.Floor((box.Width + apart + LayoutMath.Tolerance) / (width + apart)));
            return new ForecastPlan(ForecastForm.Grid, says, says ? block : 0, says ? under : box.Body, width, height, across, 0, apart);
        }

        var sentence = h >= PanelHeight && under + LayoutMath.Tolerance >= Of(RowsLeast);
        var over = sentence ? block : h < PanelHeight ? Of(RowsOver) : 0;
        var room = box.Body - over;
        if (w < ColumnsFrom)
        {
            return Rows(ForecastForm.Table, over, CardForms.Row) with { Says = sentence };
        }

        // [S-21213] The days run down, the first column first, whole ones; as many in each as the held days need.
        var beside = (int)Math.Floor(w / ColumnWidth);
        var down = Math.Max(1, Math.Min((int)Math.Floor((room + LayoutMath.Tolerance) / CardForms.Row), (int)Math.Ceiling(days / (double)beside)));
        return new ForecastPlan(ForecastForm.Table, sentence, over, room, Math.Floor(box.Width / beside), CardForms.Row, beside, down, 0);
    }

    /// <summary>Where a narrow card's rows start: under its stack of three lines.</summary>
    private static double StackTop => FamilySpace.S2 + (3 * AnswerType.Caption.LineHeight) + FamilySpace.S2;

    /// <summary>The first held day it lists: a stack says today over its rows.</summary>
    public int From => Form == ForecastForm.Stack ? 1 : 0;

    /// <summary>The lines of <paramref name="days"/> held days.</summary>
    public int Lines(int days) => Down > 0 ? Down : (int)Math.Ceiling(Math.Max(0, days - From) / (double)Across);

    /// <summary>One turn of the wheel: a line and the gap after it.</summary>
    public double Step => ItemHeight + Gap;

    /// <summary>The last line that can stand first; 0: every day shows, or they do not scroll.</summary>
    public int LastFirst(int days) => Down > 0 || Form is ForecastForm.Curve or ForecastForm.Today ? 0 : Themia.Sdk.Items.ItemScroll.LastFirst(Lines(days), Step, Height + Gap);

    /// <summary>Whether days follow under the ones shown when line <paramref name="first"/> stands first.</summary>
    public bool More(int days, int first) => Down == 0 && Form is not (ForecastForm.Curve or ForecastForm.Today) && first < LastFirst(days);

    /// <summary>The days the card reaches with line <paramref name="first"/> at the top, the last cut by its foot.</summary>
    public IReadOnlyList<ForecastPlace> Lay(int days, int first = 0)
    {
        if (!Lists)
        {
            return [];
        }

        var places = new List<ForecastPlace>();
        first = Math.Clamp(first, 0, LastFirst(days));
        for (var i = From; i < days; i++)
        {
            var at = i - From;
            var (column, line) = Down > 0 ? (at / Down, at % Down) : (at % Across, (at / Across) - first);
            var y = line * Step;
            if (line >= 0 && column < Across && y < Height - LayoutMath.Tolerance)
            {
                places.Add(Form == ForecastForm.Curve
                    ? new ForecastPlace(i, Math.Round(at * ItemWidth), 0, Math.Round((at + 1) * ItemWidth) - Math.Round(at * ItemWidth), ItemHeight)
                    : new ForecastPlace(i, column * (ItemWidth + Gap), y, ItemWidth, ItemHeight));
            }
        }

        return places;
    }

    // ---- the natural sizes ------------------------------------------------------------------------------

    /// <summary>[S-21211] A new card without its bar: the sentence over six rows, over two lines of cells, over the curve.</summary>
    public static (double Width, double Height) Natural(ForecastStyle style, double apart)
    {
        const double foot = 4;
        return style == ForecastStyle.Grid
            ? ((GridAcross * CellWidth) + ((GridAcross - 1) * apart), AnswerBlock + (GridLines * CellHeight) + ((GridLines - 1) * apart) + foot)
            : (ColumnWidth, AnswerBlock + (TableRows * RowHeight) + foot);
    }

    private const int GridAcross = 4, GridLines = 2, TableRows = 6;
    private const double AnswerBlock = 56, RowHeight = 30;
}
