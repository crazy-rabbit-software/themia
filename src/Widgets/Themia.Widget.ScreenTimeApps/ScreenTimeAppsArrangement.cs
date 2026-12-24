using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.ScreenTimeApps;

/// <summary>One app's item: its box in the list as it stands unscrolled, and what is drawn in it, from its own corner.</summary>
public sealed record ScreenTimeAppsRow(string Key, DipRect Box, ScreenTimeFace Face);

/// <summary>
/// [S-21162] The app list laid out in its body: what stands still (<paramref name="Still"/>: a period's line, the column titles, the
/// days under the list) and the apps' items, scrolled by whole lines in the room from <paramref name="Top"/>.
/// </summary>
/// <param name="Viewport">The room the items scroll in, down to the card's foot or the days under them.</param>
/// <param name="Step">From one line of items to the next.</param>
/// <param name="Columns">The items beside each other on a line.</param>
/// <param name="Apart">Whether each item stands on a card of its own (a transparent widget's list).</param>
/// <param name="Cards">The boxes beside the items that stand on a card of their own there.</param>
/// <param name="TextStart">Where an item's text starts, for the design's dividers.</param>
public sealed record ScreenTimeAppsFace(
    ScreenTimeFace Still, IReadOnlyList<ScreenTimeAppsRow> Rows, double Top, double Viewport, double Step, int Columns, bool Apart, IReadOnlyList<DipRect> Cards, double TextStart)
{
    public static ScreenTimeAppsFace Empty { get; } = new(ScreenTimeFace.Empty, [], 0, 0, 0, 1, false, [], 0);

    /// <summary>The room between two lines of items.</summary>
    private double Gap => Rows.Count > 0 ? Step - Rows[0].Box.Height : 0;

    public int Lines => (Rows.Count + Columns - 1) / Math.Max(1, Columns);

    /// <summary>The furthest line that can stand first; 0: every item shows.</summary>
    public int LastFirst => ItemScroll.LastFirst(Lines, Step, Viewport + Gap);

    /// <summary>The lines a page turns.</summary>
    public int Page => ItemScroll.Page(Step, Viewport + Gap);

    /// <summary>How far the items are scrolled with <paramref name="first"/> the first line.</summary>
    public double Offset(int first) => ItemScroll.Offset(first, Lines, Step, Viewport + Gap);

    /// <summary>A wheel's turn from <paramref name="first"/>, the rest of it carried.</summary>
    public (int First, int Carry) Wheel(int first, int carry, int delta) => ItemScroll.Wheel(first, carry, delta, Lines, Step, Viewport + Gap);

    /// <summary>The first line that shows the item at <paramref name="index"/> whole, moved no further than it takes.</summary>
    public int Reveal(int index, int first)
    {
        var line = index / Math.Max(1, Columns);
        return Math.Clamp(line < first ? line : line >= first + Page ? line - Page + 1 : first, 0, LastFirst);
    }
}

/// <summary>
/// [S-21162]..[S-21168] The one rule for what the app list says in a box and where: the busiest app's icon in the smallest, then its
/// time and name, then every app as an item under the lists' title bar, with more about each as the card widens. Boxes are the
/// spec's, in DIP of the whole card at the text size 100 %. Pure: no part of it knows how anything is drawn.
/// </summary>
public static class ScreenTimeAppsArrangement
{
    /// <summary>[S-21162] The least card with the title bar and the list, as every list's.</summary>
    public const double ListWidth = 160, ListHeight = 100;

    /// <summary>From here items stand in columns, each at least this wide.</summary>
    private const double ManyFrom = 600, Many = 300;

    /// <summary>The columns of a wide list, and the height they ask for.</summary>
    private const double TitledFrom = 390, TitledHigh = 200, BeforeFrom = 560;

    /// <summary>The columns' least widths.</summary>
    private const double TimeColumn = 52, BesideColumn = 44, ShareColumn = 36, BeforeColumn = 72;

    /// <summary>What a name keeps before a column stands beside it.</summary>
    private const double NameLeast = 96;

    /// <summary>[S-21167] The room the days under the list need, and the most they take.</summary>
    private const double DaysLeast = 80, DaysMost = 170, DaysFrom = 280;

    private const double Inset = FamilySpace.Inset, Icon = FamilyShape.Icon, Track = FamilySpace.S1;

    private static TypeStep Caption => FamilyType.Caption;

    private static TypeStep CaptionStrong => FamilyType.Caption with { SemiBold = true };

    /// <summary>The body's room under the title bar from which the card keeps one.</summary>
    public static HeadItem Least => new(Scaled(ListWidth), Scaled(ListHeight) - HeadLayout.NaturalBand, Own: true);

    /// <summary>[S-21163] An item's height: the density's, whatever stands in it.</summary>
    public static double RowHeight(ItemDensity density) => density == ItemDensity.Regular ? 60 : 30;

    private static double Scaled(double length) => Math.Round(length * FamilyType.TextScale);

    /// <summary>
    /// The list of <paramref name="shown"/> in the body, <paramref name="width"/> by <paramref name="height"/>. <paramref name="bar"/>: the title bar
    /// stands beside it. <paramref name="apart"/>: the widget is transparent, so each item stands on a card of its own.
    /// </summary>
    public static ScreenTimeAppsFace Arrange(ScreenTimeAppsShown shown, double width, double height, bool bar, bool apart, ItemDensity density, FaceMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(shown);
        if (!(width > 0) || !(height > 0))
        {
            return ScreenTimeAppsFace.Empty;
        }

        var card = new Card(shown, Math.Floor(width), Math.Floor(height), apart, measure);
        var (w, h) = (width / FamilyType.TextScale, (height + (bar ? HeadLayout.NaturalBand : 0)) / FamilyType.TextScale);
        return shown.Reason is { } reason ? card.Why(reason, w, h)
            : w >= ListWidth && h >= ListHeight ? card.List(w, h, density)
            : h < 50 || w < 50 ? card.One(draw => card.Strip(draw, w, h))
            : w < 100 ? card.Stack(h)
            : h < 100 ? card.One(draw => card.Lone(draw, w))
            : h < 130 ? card.One(card.Tile)
            : card.Stacked();
    }

    /// <summary>[S-21162] The title bar's words in a card <paramref name="width"/> wide beside a title <paramref name="title"/> wide, and whether the day's steps stand after them.</summary>
    public static (string? Words, bool Steps) Bar(ScreenTimeAppsShown shown, double width, double title, FaceMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(shown);
        var draw = new FaceDraw(measure);
        var room = width - (2 * Inset) - title - Inset;
        var steps = shown.Steps && width >= Scaled(240) && draw.Wide(shown.Period, Caption) + FamilySpace.S2 + (2 * FamilyShape.LineButton) <= room;
        return (draw.Fit(shown.Phrases, Caption, room - (steps ? FamilySpace.S2 + (2 * FamilyShape.LineButton) : 0)), steps);
    }

    /// <summary>One card being laid out.</summary>
    private sealed class Card(ScreenTimeAppsShown shown, double w, double h, bool apart, FaceMeasure measure)
    {
        private ScreenTimeAppShown Top => shown.Apps[0];

        private DipRect Whole => new(0, 0, w, h);

        /// <summary>A card that is the busiest app alone: one item as large as the card.</summary>
        public ScreenTimeAppsFace One(Action<FaceDraw> lay)
        {
            var draw = new FaceDraw(measure);
            lay(draw);
            return new ScreenTimeAppsFace(ScreenTimeFace.Empty, [new ScreenTimeAppsRow(Top.Key, Whole, draw.Done())], 0, h, h, 1, false, [Whole], 0);
        }

        /// <summary>[S-21161] No apps: why, where the first of them would stand.</summary>
        public ScreenTimeAppsFace Why(string reason, double wide, double high)
        {
            var draw = new FaceDraw(measure);
            var step = wide >= ListWidth && high >= ListHeight ? FamilyType.Body : Caption;
            var lines = Math.Max(1, Math.Ceiling(draw.Wide(reason, step) / Math.Max(1, w - (2 * Inset))));
            lines = lines > 1 ? lines + 1 : 1;
            var tall = lines * step.LineHeight;
            if (wide >= 100 && tall <= h)
            {
                var y = high >= 100 ? Math.Min(Inset, h - tall) : (h - tall) / 2;
                draw.Block(FaceSay.Reason, reason, step, ColourRole.TextSecondary, Inset, y, w - (2 * Inset), (int)lines);
            }
            else
            {
                draw.Centre(FaceSay.Figure, "--", CaptionStrong, ColourRole.TextTertiary, w / 2, (h - Caption.LineHeight) / 2, 0, w);
            }

            return ScreenTimeAppsFace.Empty with { Still = draw.Done(), Cards = [Whole] };
        }

        // ---- the busiest app alone ([S-21166]) ----------------------------------------------------------

        /// <summary>One line: its icon, its time, then its name, cut where it has 96, and the period where it fits whole.</summary>
        public void Strip(FaceDraw draw, double wide, double high)
        {
            var app = Top;
            if (wide < 100)
            {
                var side = FamilySpace.S1;
                var room = w - Icon - FamilySpace.S1 - (wide < 50 ? 2 : 2 * side);
                if (wide < 36 || draw.Fit(app.Times, CaptionStrong, room) is not { } time)
                {
                    draw.Icon(app.Key, app.Path, (w - Icon) / 2, (h - Icon) / 2);
                    return;
                }

                // Side by side in the middle, or at both ends.
                var pair = wide < 50 || (high < 30 && wide < 60);
                var x = pair ? Math.Round((w - Icon - FamilySpace.S1 - draw.Wide(time, CaptionStrong)) / 2) : side;
                draw.Icon(app.Key, app.Path, x, (h - Icon) / 2);
                var y = (h - Caption.LineHeight) / 2;
                if (pair)
                {
                    draw.Left(FaceSay.Figure, time, CaptionStrong, ColourRole.TextPrimary, x + Icon + FamilySpace.S1, y);
                }
                else
                {
                    draw.Right(FaceSay.Figure, time, CaptionStrong, ColourRole.TextPrimary, w - side, y);
                }

                return;
            }

            // The larger letters only where name and period fit whole with them, at either height: a higher card says no less.
            const double text = Inset + Icon + FamilySpace.S2;
            var body = Within(FamilyType.Body, FamilyType.BodyStrong);
            var (name, value) = body && high >= 30 && wide >= 240 ? (FamilyType.Body, FamilyType.BodyStrong) : (Caption, CaptionStrong);
            var top = (h - name.LineHeight) / 2;
            draw.Icon(app.Key, app.Path, Inset, (h - Icon) / 2);
            var taken = draw.Right(FaceSay.Figure, app.Times[0], value, ColourRole.TextPrimary, w - Inset, top);
            var left = w - Inset - taken - FamilySpace.S2 - text;
            var named = left >= Math.Min(draw.Wide(app.Name, name), NameLeast)
                ? draw.Left(FaceSay.Subject, app.Name, name, ColourRole.TextPrimary, text, top, left)
                : 0;
            if (named > 0 && Within(name, value))
            {
                draw.Left(FaceSay.Period, shown.Within, Caption, ColourRole.TextSecondary, text + named + Inset, name == Caption ? top : ((h - Caption.LineHeight) / 2) + 1);
            }

            bool Within(TypeStep names, TypeStep values)
                => text + draw.Wide(app.Name, names) + Inset + draw.Wide(shown.Within, Caption) + Inset + draw.Wide(app.Times[0], values) + Inset <= w;
        }

        /// <summary>Two lines, or from 240 x 60 the Regular item, which says what all the time was too.</summary>
        public void Lone(FaceDraw draw, double wide)
        {
            if (wide >= 240 && h >= Scaled(60))
            {
                Regular(draw, Top, 0, w, (h - Scaled(60)) / 2, lone: true);
                return;
            }

            var line = Caption.LineHeight + (FamilySpace.S1 / 2);
            var y = (h - line - Caption.LineHeight) / 2;
            var text = Inset + Icon + FamilySpace.S2;
            draw.Icon(Top.Key, Top.Path, Inset, y);
            draw.Left(FaceSay.Subject, Top.Name, Caption, ColourRole.TextPrimary, text, y, w - Inset - text);
            var taken = draw.Right(FaceSay.Figure, Top.Times[0], CaptionStrong, ColourRole.TextPrimary, w - Inset, y + line);
            draw.Left(FaceSay.Period, draw.Fit([shown.Within, shown.Period], Caption, w - Inset - taken - FamilySpace.S2 - text), Caption, ColourRole.TextSecondary, text, y + line);
        }

        /// <summary>A small square: the icon and the period over the time, the name under it.</summary>
        public void Tile(FaceDraw draw)
        {
            var room = w - (2 * Inset);
            draw.Icon(Top.Key, Top.Path, Inset, Inset);
            draw.Right(FaceSay.Period, draw.Fit([shown.Period], Caption, room - Icon - FamilySpace.S1), Caption, ColourRole.TextSecondary, w - Inset, Inset);
            var y = Inset + Caption.LineHeight;
            draw.Left(FaceSay.Figure, draw.Fit(Top.Times, FamilyType.Title, room) ?? Top.Times[^1], FamilyType.Title, ColourRole.TextPrimary, Inset, y);
            draw.Block(FaceSay.Subject, Top.Name, Caption, ColourRole.TextPrimary, Inset, y + FamilyType.Title.LineHeight, room, 2);
        }

        // ---- every app ------------------------------------------------------------------------------

        /// <summary>A card a word wide: each app's icon over its time.</summary>
        public ScreenTimeAppsFace Stack(double high)
        {
            const double side = FamilySpace.S2;
            var block = Icon + Caption.LineHeight;
            if (high < 100)
            {
                return One(draw => Pair(draw, Top, (h - block - FamilySpace.S1) / 2, FamilyType.BodyStrong));
            }

            return Rows(Inset, h - Inset, Scaled(44), 0, 1, (draw, app, _, _) => Pair(draw, app, 0, Caption), side, [Whole]);

            void Pair(FaceDraw draw, ScreenTimeAppShown app, double y, TypeStep step)
            {
                var room = w - (2 * side);
                if (shown.Pictured)
                {
                    draw.Icon(app.Key, app.Path, side, y);
                }
                else
                {
                    draw.Left(FaceSay.App, app.Name, Caption, ColourRole.TextPrimary, side, y, room);
                }

                var value = step == FamilyType.BodyStrong && draw.Wide(app.Times[0], step) > room ? CaptionStrong : step;
                draw.Left(FaceSay.Figure, draw.Fit(app.Times, value, room) ?? app.Times[^1], value, ColourRole.TextPrimary, side, y + Icon);
            }
        }

        /// <summary>A narrow card: the period and all the time over the apps, each its name over its time.</summary>
        public ScreenTimeAppsFace Stacked()
        {
            var still = new FaceDraw(measure);
            var said = still.Left(FaceSay.Period, shown.Period, Caption, ColourRole.TextSecondary, Inset, Inset, w - (2 * Inset));
            still.Right(FaceSay.Sum, still.Fit([shown.Total], Caption, w - (2 * Inset) - said - FamilySpace.S2), Caption, ColourRole.TextSecondary, w - Inset, Inset);
            var top = Inset + Math.Round(Caption.LineHeight) + FamilySpace.S1;
            var text = Lead(Icon);
            return Rows(top, h - top, Scaled(40), 0, 1, (draw, app, _, _) =>
            {
                var y = FamilySpace.S1;
                Picture(draw, app, y);
                draw.Left(FaceSay.App, app.Name, Caption, ColourRole.TextPrimary, text, y, w - Inset - text);
                draw.Left(FaceSay.Figure, app.Times[0], CaptionStrong, ColourRole.TextPrimary, text, y + Caption.LineHeight);
            }, text, [Whole], still);
        }

        /// <summary>[S-21163]..[S-21167] The list under its title bar.</summary>
        public ScreenTimeAppsFace List(double wide, double high, ItemDensity density)
        {
            var regular = density == ItemDensity.Regular;
            var row = Scaled(RowHeight(density));
            var gap = apart ? ItemGrid.Default().Pitch : 0;
            var columns = wide >= ManyFrom ? (int)(wide / Many) : 1;

            // [S-21165] Across, then down, each column as a card of its own width.
            var across = Math.Floor((w - (gap * (columns - 1))) / columns);
            var compact = new Compact(shown, measure, across, across / FamilyType.TextScale, titled: columns == 1 && !regular && wide >= TitledFrom && high >= TitledHigh);
            var still = new FaceDraw(measure);
            var top = 0d;
            if (compact.Titled)
            {
                top = Scaled(30);
                compact.Titles(still, top);
            }

            // [S-21167] Under a list of one column that is whole, the days of the app picked, else of the first.
            var used = top + (shown.Apps.Count * (row + gap));
            var left = h - used;
            var days = shown.Days is not null && columns == 1 && wide >= DaysFrom && left >= Scaled(DaysLeast);
            List<DipRect> cards = [];
            if (days)
            {
                var box = new DipRect(0, h - Math.Min(left, Scaled(DaysMost)), w, Math.Min(left, Scaled(DaysMost)));
                Days(still, box);
                cards.Add(box);
            }

            return Rows(top, (days ? used - gap : h) - top, row, gap, columns, Item, TextStart(across / FamilyType.TextScale), cards, still);

            void Item(FaceDraw draw, ScreenTimeAppShown app, int i, double width)
            {
                if (regular)
                {
                    Regular(draw, app, i, width, 0, lone: false);
                }
                else
                {
                    compact.Draw(draw, app, i, row);
                }
            }

            double TextStart(double width) => Lead(regular && width >= 240 ? FamilyShape.IconLarge : Icon);
        }

        private void Days(FaceDraw draw, DipRect box)
        {
            var y = box.Y + FamilySpace.S1;
            var peak = draw.Right(FaceSay.Label, shown.DaysPeak, Caption, ColourRole.TextSecondary, w - Inset, y);
            draw.Left(FaceSay.Label, shown.DaysTitle, Caption, ColourRole.TextSecondary, Inset, y, w - (3 * Inset) - peak);
            var from = Math.Round(y + Caption.LineHeight + FamilySpace.S1);
            ScreenTimeBars.Draw(draw, shown.Days!, new DipRect(Inset, from, w - (2 * Inset), box.Y + box.Height - (Inset / 2) - from));
        }

        private ScreenTimeAppsFace Rows(
            double top, double viewport, double row, double gap, int columns, Action<FaceDraw, ScreenTimeAppShown, int, double> lay, double text, IReadOnlyList<DipRect> cards, FaceDraw? still = null)
        {
            var across = Math.Floor((w - (gap * (columns - 1))) / columns);
            var rows = shown.Apps.Select((app, i) =>
            {
                var draw = new FaceDraw(measure);
                lay(draw, app, i, across);
                return new ScreenTimeAppsRow(app.Key, new DipRect(i % columns * (across + gap), i / columns * (row + gap), across, row), draw.Done());
            }).ToList();
            return new ScreenTimeAppsFace(still?.Done() ?? ScreenTimeFace.Empty, rows, top, Math.Max(0, viewport), row + gap, columns, apart && cards.All(c => c != Whole), cards, text);
        }

        /// <summary>[S-21164] The Regular item: the icon 32 beside the name and the time, the bar, the share and today's time under it.</summary>
        private void Regular(FaceDraw draw, ScreenTimeAppShown app, int index, double across, double y, bool lone)
        {
            var wide = across / FamilyType.TextScale;
            var body = FamilyType.Body;
            var right = across - Inset;
            if (wide < 240)
            {
                // Too narrow for the bar: the name over its share and its time.
                var at = Lead(Icon);
                var line = y + ((Scaled(60) - body.LineHeight - Caption.LineHeight) / 2);
                Picture(draw, app, line + ((body.LineHeight - Icon) / 2));
                draw.Left(FaceSay.App, app.Name, body, ColourRole.TextPrimary, at, line, right - at);
                draw.Left(FaceSay.App, app.Share, Caption, ColourRole.TextSecondary, at, line + body.LineHeight);
                draw.Right(FaceSay.Figure, app.Times[0], CaptionStrong, ColourRole.TextPrimary, right, line + body.LineHeight);
                return;
            }

            var text = Lead(FamilyShape.IconLarge);
            Picture(draw, app, y + ((Scaled(60) - FamilyShape.IconLarge) / 2), FamilyShape.IconLarge);
            var top = Math.Round(y + FamilySpace.S1);
            var time = draw.Right(FaceSay.Figure, app.Times[0], FamilyType.BodyStrong, ColourRole.TextPrimary, right, top);
            draw.Left(lone ? FaceSay.Subject : FaceSay.App, app.Name, body, ColourRole.TextPrimary, text, top, right - time - Inset - text);
            var bar = Math.Round(top + body.LineHeight) + 6;
            Bar(draw, app, index, text, bar, right - text);
            var under = bar + Track + 6;
            var beside = wide >= 280 && app.BesideWords is { } words ? draw.Right(FaceSay.Compare, words, Caption, ColourRole.TextSecondary, right, under) : 0;
            var room = right - text - (beside > 0 ? beside + Inset : 0);
            IEnumerable<string?> says = lone
                ? [Str.WidgetsC_ScreenTime_ShareOfTotal.Format(("share", app.Share), ("total", shown.Total), ("within", shown.Within)), shown.Within]
                : [wide >= TitledFrom && app.Before is { } before ? Str.WidgetsC_ScreenTime_ShareWeekBefore.Format(("share", app.Share), ("value", before)) : null, app.Share];
            draw.Left(lone ? FaceSay.Period : FaceSay.App, draw.Fit(says, Caption, room), Caption, ColourRole.TextSecondary, text, under);
        }

        /// <summary>Where the names of a list start: after its pictures, or on the inset where no app has one.</summary>
        private double Lead(double side) => shown.Pictured ? Inset + side + FamilySpace.S2 : Inset;

        private void Picture(FaceDraw draw, ScreenTimeAppShown app, double y, double side = Icon)
        {
            if (shown.Pictured)
            {
                draw.Icon(app.Key, app.Path, Inset, y, side);
            }
        }

        /// <summary>An app's part of all the time; the first app's in the full accent.</summary>
        private static void Bar(FaceDraw draw, ScreenTimeAppShown app, int index, double x, double y, double wide)
        {
            draw.Fill(FaceSay.Label, x, y, wide, Track, ColourRole.Track, 1, Track / 2);
            draw.Fill(FaceSay.App, x, y, Math.Clamp(Math.Round(wide * app.Part), Math.Min(wide, 2), wide), Track, ColourRole.Accent, index == 0 ? 1 : ScreenTimeBars.Faint, Track / 2);
        }

        /// <summary>
        /// [S-21163] [S-21165] The Compact items of a list <c>across</c> wide: the name, the columns the width buys, the bar and the time. One plan for
        /// every item, so their columns stand under each other and under their titles.
        /// </summary>
        private sealed class Compact
        {
            private readonly ScreenTimeAppsShown _shown;
            private readonly double _across;
            private readonly TypeStep _name;
            private readonly TypeStep _value;
            private readonly double _gap;
            private readonly double _time;
            private readonly double _track;
            private readonly List<(string Title, Func<ScreenTimeAppShown, string?> Says, double Width)> _columns = [];

            public Compact(ScreenTimeAppsShown shown, FaceMeasure measure, double across, double wide, bool titled)
            {
                (_shown, _across) = (shown, across);
                var narrow = wide < 240;
                (_name, _value, _gap) = narrow ? (Caption, CaptionStrong, FamilySpace.S2) : (FamilyType.Body, FamilyType.BodyStrong, Inset);
                var apps = shown.Apps;
                var draw = new FaceDraw(measure);
                var longest = apps.Max(a => draw.Wide(a.Times[0], _value));
                _time = narrow ? longest : Math.Max(Scaled(TimeColumn), longest);
                _track = narrow || wide < 290 ? 0 : wide < TitledFrom ? Scaled(48) : wide < BeforeFrom ? Scaled(44) : Scaled(100);
                if (!titled)
                {
                    return;
                }

                // In the order they matter; each only while the names keep their room.
                Add(shown.BesideTitle, a => a.Beside, BesideColumn);
                Add(Str.WidgetsC_ScreenTime_ShareWord.Text(), a => a.Share, ShareColumn);
                if (wide >= BeforeFrom)
                {
                    Add(Str.WidgetsC_ScreenTime_WeekBeforeWord.Text(), a => a.Before, BeforeColumn, first: true);
                }

                void Add(string title, Func<ScreenTimeAppShown, string?> says, double least, bool first = false)
                {
                    if (apps.All(a => says(a) is null))
                    {
                        return;
                    }

                    var width = Math.Max(Scaled(least), Math.Max(draw.Wide(title, Caption), apps.Max(a => draw.Wide(says(a) ?? string.Empty, Caption))));
                    if (NameRoom - width - Inset >= Scaled(NameLeast))
                    {
                        _columns.Insert(first ? 0 : _columns.Count, (title, says, width));
                    }
                }
            }

            public bool Titled => _columns.Count > 0;

            private double Start => _shown.Pictured ? Inset + Icon + FamilySpace.S2 : Inset;

            private double NameRoom
                => _across - Inset - Start - _time - _gap - (_track > 0 ? _track + Inset : 0) - _columns.Sum(c => c.Width + Inset);

            /// <summary>The columns' titles on a line <paramref name="high"/> high.</summary>
            public void Titles(FaceDraw draw, double high)
            {
                var y = (high - Caption.LineHeight) / 2;
                draw.Left(FaceSay.Label, Str.WidgetsC_ScreenTime_AppWord.Text(), Caption, ColourRole.TextSecondary, Inset, y);
                var right = _across - Inset;
                var said = draw.Fit([_shown.Period], Caption, _time + Inset + _track);
                draw.Right(FaceSay.Label, said, Caption, ColourRole.TextSecondary, right, y);
                Columns((column, end) => draw.Right(FaceSay.Label, column.Title, Caption, ColourRole.TextSecondary, end, y));
            }

            public void Draw(FaceDraw draw, ScreenTimeAppShown app, int index, double row)
            {
                var top = (row - _name.LineHeight) / 2;
                var caption = (row - Caption.LineHeight) / 2;
                if (_shown.Pictured)
                {
                    draw.Icon(app.Key, app.Path, Inset, (row - Icon) / 2);
                }

                draw.Left(FaceSay.App, app.Name, _name, ColourRole.TextPrimary, Start, top, NameRoom);
                var right = _across - Inset;
                draw.Right(FaceSay.Figure, app.Times[0], _value, ColourRole.TextPrimary, right, top);
                if (_track > 0)
                {
                    Bar(draw, app, index, right - _time - Inset - _track, Math.Round((row - Track) / 2), _track);
                }

                Columns((column, end) => draw.Right(FaceSay.Compare, column.Says(app), Caption, ColourRole.TextSecondary, end, caption));
            }

            private void Columns(Action<(string Title, Func<ScreenTimeAppShown, string?> Says, double Width), double> each)
            {
                var end = _across - Inset - _time - _gap - (_track > 0 ? _track + Inset : 0);
                for (var i = _columns.Count - 1; i >= 0; i--)
                {
                    each(_columns[i], end);
                    end -= _columns[i].Width + Inset;
                }
            }
        }
    }
}
