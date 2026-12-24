using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Habits;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.Widget.HabitTracker;

/// <summary>What the rows are drawn from, the same for all of them.</summary>
/// <param name="Columns">The columns every row keeps.</param>
/// <param name="Streaks">The runs are shown.</param>
/// <param name="History">The periods gone are shown.</param>
internal sealed record HabitRows(HabitRecord Record, HabitCadence Cadence, HabitColumns Columns, ItemDensity Density, bool Streaks, bool History)
{
    /// <summary>[S-21951] The list is in its first period: "1 of 1" says nothing the check does not.</summary>
    public bool Begun => Record.Held(HabitRecord.Window) <= 1;

    /// <summary>[S-21954] The one fact a higher row says under the name: the first that has no column in this card; null where all of them have one.</summary>
    public string? Second(int habit, Locale locale)
        => Density == ItemDensity.Compact ? null
            : Streaks && Columns.Best <= 0 ? HabitSpec.BestLine(Record, habit, Cadence, locale)
            : History && Columns.Month <= 0 && !Begun ? HabitSpec.Month(Record, habit, Cadence, locale)
            : null;
}

/// <summary>
/// [S-21951] A habit's row on the kit's check list ([S-7037]): its check, its name (secondary once done, never struck through), and columns at the row's
/// end that stand in the same place in every row: the last periods as dots, the run in words, the best run, the month, the year.
/// </summary>
internal sealed class HabitLook : IKitLook
{
    public bool Checks => true;

    /// <summary>Set before the list draws.</summary>
    public HabitRows? Rows { get; set; }

    public RowBlock Draw(KitItem item, KitDraw draw)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(draw);
        var done = item.Lead.IsDone;
        var check = Check(done);
        draw.Check(check);

        var rows = Rows!;
        var index = Index(rows.Record, item.Id);
        var locale = Strings.Current;
        var tall = rows.Density != ItemDensity.Compact;
        var block = new RowBlock(RowKind.List) { Lines = tall ? 2 : 1, Height = draw.Plan.RowHeight };
        block.Show(draw.Title(item), null, rows.Second(index, locale));
        block.Lead(check);
        if (rows.Columns.Width > 0)
        {
            block.Meter(Columns(rows, index, done, locale), rows.Columns.Width);
        }

        if (done)
        {
            block.NameText.Foreground = Family.Brush(ColourRole.TextSecondary);
        }

        return block;
    }

    public void Toggled(FrameworkElement check, KitItem item, bool done)
    {
        if (check is Border marker)
        {
            Paint(marker, done);
        }
    }

    /// <summary>[S-780] The check: a ring, or the accent's filled circle with the tick.</summary>
    public static Border Check(bool done)
    {
        var marker = new Border
        {
            Width = FamilyShape.Icon,
            Height = FamilyShape.Icon,
            CornerRadius = Family.Round(FamilyShape.Icon, FamilyShape.Icon),
            VerticalAlignment = VerticalAlignment.Center,
        };
        Paint(marker, done);
        return marker;
    }

    private static void Paint(Border marker, bool done)
    {
        marker.BorderBrush = Family.Brush(ColourRole.TextSecondary);
        marker.BorderThickness = new Thickness(done ? 0 : FamilyShape.Stroke);
        marker.Background = Family.Brush(done ? ColourRole.Accent : ColourRole.Clear);
        marker.Child = done ? Family.Glyph(Glyphs.Done, FamilyShape.Icon, ColourRole.TextOnAccent) : null;
    }

    private static int Index(HabitRecord record, string id)
    {
        for (var i = 0; i < record.Habits.Count; i++)
        {
            if (record.Habits[i].Id == id)
            {
                return i;
            }
        }

        throw new ArgumentException("the habit is not in the record its row is drawn from", nameof(id));
    }

    private static Grid Columns(HabitRows rows, int index, bool done, Locale locale)
    {
        var (record, columns) = (rows.Record, rows.Columns);
        var line = new Grid { Width = columns.Width, HorizontalAlignment = HorizontalAlignment.Left };
        var x = 0.0;
        for (var i = 0; i < columns.Dots; i++)
        {
            var ago = columns.Dots - 1 - i;
            if (ago >= Math.Max(1, record.Since))
            {
                // Before the first tick there is no data: no dot, never one missed.
                continue;
            }

            line.Children.Add(Dot(rows, index, ago, x + (i * HabitColumns.Pitch)));
        }

        x += columns.Dots > 0 ? columns.DotsWidth + HabitColumns.DotsGap : 0;
        var step = FamilyType.Body;
        void Column(double width, FactValue value, ColourRole read, string? tip = null)
        {
            if (width <= 0)
            {
                return;
            }

            var text = Family.Text(step);
            Family.Figures(text);
            foreach (var piece in value.Pieces)
            {
                text.Inlines.Add(piece.Quiet ? Family.Run(FamilyType.Caption, ColourRole.TextSecondary, piece.Text) : Family.Run(step, read, piece.Text));
            }

            text.Width = width;
            text.TextAlignment = TextAlignment.Right;
            text.HorizontalAlignment = HorizontalAlignment.Left;
            text.VerticalAlignment = VerticalAlignment.Center;
            text.Margin = new Thickness(x, 0, 0, 0);
            ToolTipService.SetToolTip(text, tip);
            line.Children.Add(text);
            x += width + HabitColumns.Gap;
        }

        var (run, best) = (record.Runs[index], record.Bests[index]);
        Column(columns.Run, run > 0 ? Units(rows.Cadence, run, locale) : FactValue.Plain(string.Empty), done ? ColourRole.TextSecondary : ColourRole.TextPrimary, run > 0 ? HabitSpec.Run(record, index, rows.Cadence, locale) : null);

        // [S-21954] A run as long as the best one says so: the best stands out with it.
        Column(columns.Best, FactValue.Plain(best > 0 ? LocaleFormat.Integer(locale, best) : string.Empty), run > 0 && run >= best ? ColourRole.TextPrimary : ColourRole.TextSecondary);
        var held = record.Held(HabitRecord.Window);
        var month = LocaleFormat.Integer(locale, record.DoneIn(index, held));
        Column(columns.Month, rows.Begun ? FactValue.Plain(string.Empty) : FactValue.Of(HabitWords.Count(locale, record.DoneIn(index, held), held), month), ColourRole.TextSecondary);

        // No year is said of a list younger than the thirty periods beside it.
        Column(columns.Year, FactValue.Plain(record.Since > HabitRecord.Window ? LocaleFormat.Percent(locale, record.Percent(index, HabitRecord.Year(rows.Cadence.Period))) : string.Empty), ColourRole.TextSecondary);
        return line;
    }

    /// <summary>[S-21954] A run in its period's words: "7 days", the figure the reading and the word its unit.</summary>
    public static FactValue Units(HabitCadence cadence, int count, Locale locale)
        => FactValue.Of(HabitPeriods.Units(locale, cadence.Period, count), LocaleFormat.Integer(locale, count));

    /// <summary>[S-1426] One period: done the accent, open the track; the current one ringed. A missed one is no colour, never red.</summary>
    private static Border Dot(HabitRows rows, int index, int ago, double x)
    {
        var done = rows.Record.Done(index, ago);
        var mark = new Border
        {
            Width = HabitColumns.Dot,
            Height = HabitColumns.Dot,
            CornerRadius = Family.Round(HabitColumns.Dot, HabitColumns.Dot),
            Background = Family.Brush(done ? ColourRole.Accent : ColourRole.Track),
        };

        // The pointer's box is the dot's whole pitch, a row high.
        var box = new Border
        {
            Width = HabitColumns.Pitch,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(x, 0, 0, 0),
            Background = Family.Brush(ColourRole.Clear),
            Child = ago > 0 ? mark : new Border
            {
                Width = HabitColumns.Ring,
                Height = HabitColumns.Ring,
                CornerRadius = Family.Round(HabitColumns.Ring, HabitColumns.Ring),
                BorderThickness = new Thickness(FamilyShape.Hairline),
                BorderBrush = Family.Brush(ColourRole.TextSecondary),
                Child = mark,
            },
        };
        var label = (done ? Str.WidgetsB_Habits_DotDone : Str.WidgetsB_Habits_DotNotDone).Format(("period", HabitPeriods.Describe(rows.Record.Periods[ago], rows.Cadence)));
        ToolTipService.SetToolTip(box, label);
        AutomationProperties.SetName(box, label);
        return box;
    }
}

/// <summary>[S-21952] The columns' titles over the rows, on the same lines as they: the days' letters, today's strong, or "Last 10 weeks"; Run, Best and the rest.</summary>
internal sealed partial class HabitTitles : Canvas
{
    /// <summary>Write the titles for rows <paramref name="width"/> wide.</summary>
    public void Show(HabitRows rows, double width)
    {
        Children.Clear();
        var locale = Strings.Current;
        var (record, columns) = (rows.Record, rows.Columns);
        var x = width - FamilySpace.Inset - columns.Width;

        // Over the dots there are: a list younger than they reach has no letter over an empty place.
        var held = Math.Min(columns.Dots, Math.Max(1, record.Since));
        if (columns.Dots > 0 && rows.Cadence.Period == HabitPeriod.Daily)
        {
            for (var i = 0; i < columns.Dots; i++)
            {
                var ago = columns.Dots - 1 - i;
                if (ago >= held)
                {
                    continue;
                }

                var day = HabitPeriods.Day(record.Periods[ago], rows.Cadence.Period)!.Value;
                var text = Title(LocaleFormat.WeekdayName(locale, day.DayOfWeek, NameWidth.Narrow), x + (i * HabitColumns.Pitch) - Spill, HabitColumns.Pitch + (2 * Spill), TextAlignment.Center);
                if (ago == 0)
                {
                    Family.Step(text, FamilyType.Caption with { SemiBold = true });
                    text.Foreground = Family.Brush(ColourRole.TextSecondary);
                }
            }
        }
        else if (columns.Dots > 0)
        {
            // Whole over few dots too: the names' side of the line is free.
            var room = (held * HabitColumns.Pitch) + HabitColumns.DotsGap;
            var from = x + ((columns.Dots - held) * HabitColumns.Pitch);
            var last = Title(HabitTrackerStr.HabitTracker_Last.Format(("units", HabitPeriods.Units(rows.Cadence.Period, held))), from, double.NaN, TextAlignment.Left);
            last.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            SetLeft(last, from - Math.Max(0, Math.Ceiling(last.DesiredSize.Width) - room));
        }

        x += columns.Dots > 0 ? columns.DotsWidth + HabitColumns.DotsGap : 0;
        void Column(double of, string title)
        {
            if (of > 0)
            {
                Title(title, x, of, TextAlignment.Right);
                x += of + HabitColumns.Gap;
            }
        }

        Column(columns.Run, HabitTrackerStr.HabitTracker_Run.Text());
        Column(columns.Best, HabitTrackerStr.HabitTracker_Best.Text());
        Column(columns.Month, rows.Begun ? string.Empty : HabitPeriods.Units(rows.Cadence.Period, record.Held(HabitRecord.Window)));
        Column(columns.Year, HabitTrackerStr.HabitTracker_Year.Text());
    }

    /// <summary>What a wide letter may stand out of its dot's pitch at either side.</summary>
    private const double Spill = 2;

    private TextBlock Title(string words, double x, double width, TextAlignment align)
    {
        var text = Family.Text(FamilyType.Caption, ColourRole.TextTertiary, words);
        text.Width = width;
        text.TextAlignment = align;
        SetLeft(text, x);
        SetTop(text, 4);
        Children.Add(text);
        return text;
    }
}
