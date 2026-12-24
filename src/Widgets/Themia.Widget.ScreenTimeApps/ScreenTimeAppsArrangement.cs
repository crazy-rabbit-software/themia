using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Time;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.ScreenTimeApps;

/// <summary>One app of a small card: its box, and what is drawn in it, from its own corner.</summary>
public sealed record ScreenTimeAppsRow(string Key, DipRect Box, ScreenTimeFace Face);

/// <summary>
/// [S-21162] The app list laid out in its body: what stands still (<paramref name="Still"/>: a period's line, the days under the list), and
/// the apps: as the shared list in its box, or, in a card too small for one, as <paramref name="Rows"/>.
/// </summary>
/// <param name="Cards">The boxes beside the list's items that stand on a card of their own on a transparent widget.</param>
public sealed record ScreenTimeAppsFace(ScreenTimeFace Still, IReadOnlyList<ScreenTimeAppsRow> Rows, ScreenTimeAppsList? List, IReadOnlyList<DipRect> Cards)
{
    public static ScreenTimeAppsFace Empty { get; } = new(ScreenTimeFace.Empty, [], null, []);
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

    /// <summary>The wide form with its columns, and the height it asks for; at any width from there one column, which says every fact.</summary>
    private const double TitledFrom = 390, TitledHigh = 200;

    /// <summary>From here an item's one line has its bar, this wide.</summary>
    private const double BarFrom = 300, LineBar = 40;

    /// <summary>From here a narrow card's item has its picture, beside its longest time and where no name is cut for it.</summary>
    private const double LedFrom = 110;

    /// <summary>What a cut name keeps on a strip, and what it keeps where the period stands behind it.</summary>
    private const double NameLeast = 80, NameKeeps = 112;

    /// <summary>The room the Regular item's name has where that item takes over from two lines, which have more: "Visual Studio Code" stays whole.</summary>
    private const double NameWhole = 120;

    /// <summary>[S-21166] What a name has in the least list with a title bar, without an icon: larger letters and an icon never wait for more of it.</summary>
    private const double NameMost = ListWidth - (2 * Inset);

    /// <summary>[S-21167] The room the days under the list need; all of it up to <see cref="DaysWhole"/>, past which they leave <see cref="DaysGap"/> under the list.</summary>
    private const double DaysLeast = 80, DaysWhole = 170, DaysGap = FamilySpace.S6, DaysFrom = 280;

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
    public static ScreenTimeAppsFace Arrange(ScreenTimeAppsShown shown, double width, double height, bool bar, bool apart, ItemDensity density, ItemGrid grid, FaceMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(shown);
        if (!(width > 0) || !(height > 0))
        {
            return ScreenTimeAppsFace.Empty;
        }

        var card = new Card(shown, Math.Floor(width), Math.Floor(height), apart, grid, measure);
        var (w, h) = (width / FamilyType.TextScale, (height + (bar ? HeadLayout.NaturalBand : 0)) / FamilyType.TextScale);
        return shown.Reason is { } reason ? card.Why(reason, w, h)
            : w >= ListWidth && h >= ListHeight ? card.List(new FaceDraw(measure), 0, w, h, density, [])
            : h < 50 || w < 50 ? card.One(draw => card.Strip(draw, w, h))
            : w < 100 || (h >= 130 && card.Small) ? card.Stack(h)
            : h < 100 ? card.One(draw => card.Lone(draw, w))
            : h < 130 ? card.One(card.Tile)
            : card.Stacked();
    }

    /// <summary>[S-21162] The title bar's words in a card <paramref name="width"/> wide beside a title <paramref name="title"/> wide, and whether the day's steps stand after them.</summary>
    public static (string? Words, bool Steps) Bar(ScreenTimeAppsShown shown, double width, double title, FaceMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(shown);
        var draw = new FaceDraw(measure);
        var free = width - (2 * Inset) - title;
        var room = free - Inset;
        var steps = shown.Steps && width >= Scaled(240) && Math.Max(draw.Wide(shown.Period, Caption), draw.Wide(shown.Longest?.Period ?? HeldTime.Widest(ScreenTimeRules.HeldDays()), Caption)) + FamilySpace.S2 + (2 * FamilyShape.LineButton) <= room;
        room -= steps ? FamilySpace.S2 + (2 * FamilyShape.LineButton) : 0;

        // By the longest the total and the day get, so the phrase never comes and goes with the minutes or a step.
        var held = shown.Longest?.Phrases ?? shown.Phrases;
        var words = shown.Phrases.Where((_, i) => draw.Wide(held[i], Caption) <= room).FirstOrDefault();

        // [S-21162] A window's length in short, a step nearer the title: the least card still says which days it lists.
        return (words ?? (shown.Brief is { } brief && draw.Wide(brief, Caption) <= free - FamilySpace.S2 ? brief : null), steps);
    }

    /// <summary>One card being laid out.</summary>
    private sealed class Card(ScreenTimeAppsShown shown, double w, double h, bool apart, ItemGrid grid, FaceMeasure measure)
    {
        private ScreenTimeAppShown Top => shown.Apps[0];

        private DipRect Whole => new(0, 0, w, h);

        private ScreenTimeAppsLongest Most => shown.Longest!;

        /// <summary>[S-21166] Whether every name stands whole in the list's letters in <paramref name="room"/>, one longer than <see cref="NameMost"/> with that much of it.</summary>
        private bool Named(double room) => shown.Apps.Max(a => Math.Min(Scaled(NameMost), measure(a.Name, FamilyType.Body))) <= room;

        /// <summary>Whether the names, which a card without pictures says at every width, still need the small letters.</summary>
        public bool Small => !shown.Pictured && !Named(w - (2 * Inset));

        /// <summary>The room an app's whole time keeps, whatever it is now.</summary>
        private double Held(FaceDraw draw, TypeStep step) => draw.Wide(Most.Whole, step);

        /// <summary>The first of the period's <paramref name="forms"/> whose widest has the room.</summary>
        private string? Said(FaceDraw draw, IEnumerable<(string Words, string Most)> forms, double room)
            => forms.Where(f => Math.Max(draw.Wide(f.Words, Caption), draw.Wide(f.Most, Caption)) <= room).Select(f => f.Words).FirstOrDefault();

        private (string Words, string Most) Within => (shown.Within, Most.Within);

        private (string Words, string Most) Period => (shown.Period, Most.Period);

        /// <summary>An app's time in <paramref name="room"/>: whole where its longest has it, else its hours or minutes, else none.</summary>
        private string? Time(FaceDraw draw, ScreenTimeAppShown app, TypeStep step, double room)
            => Held(draw, step) <= room ? app.Times[0] : Most.Short.Max(s => draw.Wide(s, step)) <= room ? app.Times[^1] : null;

        /// <summary>A card that is the busiest app alone: one item as large as the card.</summary>
        public ScreenTimeAppsFace One(Action<FaceDraw> lay)
        {
            var draw = new FaceDraw(measure);
            lay(draw);
            return new ScreenTimeAppsFace(ScreenTimeFace.Empty, [new ScreenTimeAppsRow(Top.Key, Whole, draw.Done())], null, [Whole]);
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

                // Side by side in the middle, or at both ends.
                var pair = wide < 60;
                var room = w - Icon - FamilySpace.S1 - (pair ? 2 : 2 * side);
                if (wide < 36 || Time(draw, app, CaptionStrong, room) is not { } time)
                {
                    draw.Icon(app.Key, app.Path, (w - Icon) / 2, (h - Icon) / 2);
                    return;
                }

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

            // Every part by the card's width and the longest time, never by today's words.
            const double text = Inset + Icon + FamilySpace.S2;
            var large = high >= 30 && wide >= 240 && w - Inset - Held(draw, FamilyType.BodyStrong) - FamilySpace.S2 - text >= NameLeast;
            var (name, value) = large ? (FamilyType.Body, FamilyType.BodyStrong) : (Caption, CaptionStrong);
            var top = (h - name.LineHeight) / 2;
            var taken = Held(draw, value);

            // The least such card keeps both nearer its edges, as a narrower one does, before a long time meets the icon.
            var edge = taken <= w - (2 * Inset) - Icon - FamilySpace.S1 ? Inset : FamilySpace.S1;
            draw.Icon(app.Key, app.Path, edge, (h - Icon) / 2);
            draw.Right(FaceSay.Figure, Time(draw, app, value, w - (2 * edge) - Icon - FamilySpace.S1), value, ColourRole.TextPrimary, w - edge, top);
            var left = w - Inset - taken - FamilySpace.S2 - text;
            if (left < NameLeast)
            {
                return;
            }

            // By the larger letters at either height, so a higher card says no less.
            var period = Math.Max(draw.Wide(shown.Within, Caption), draw.Wide(Most.Within, Caption)) + Inset;
            var within = w - Inset - Held(draw, FamilyType.BodyStrong) - Inset - text - period >= NameKeeps;
            var named = draw.Left(FaceSay.Subject, app.Name, name, ColourRole.TextPrimary, text, top, left - (within ? period : 0));
            if (within)
            {
                draw.Left(FaceSay.Period, shown.Within, Caption, ColourRole.TextSecondary, text + named + Inset, name == Caption ? top : ((h - Caption.LineHeight) / 2) + 1);
            }
        }

        /// <summary>Two lines, or from 240 x 60 the Regular item, which says what all the time was too.</summary>
        public void Lone(FaceDraw draw, double wide)
        {
            if (wide >= 240 && h >= Scaled(60) && w - (2 * Inset) - Held(draw, FamilyType.BodyStrong) - Lead(FamilyShape.IconLarge) >= NameWhole)
            {
                Regular(draw, (h - Scaled(60)) / 2);
                return;
            }

            // In the letters a narrower card has it in, where its longest stands clear of the edge.
            var value = Held(draw, FamilyType.BodyStrong) <= w - Inset - FamilySpace.S1 ? FamilyType.BodyStrong : Held(draw, CaptionStrong) <= w - (2 * Inset) ? CaptionStrong : Caption;
            var line = Caption.LineHeight + (FamilySpace.S1 / 2);
            var y = (h - line - value.LineHeight) / 2;
            var text = Lead(Icon);
            if (shown.Pictured)
            {
                draw.Icon(Top.Key, Top.Path, Inset, y);
            }

            draw.Left(FaceSay.Subject, Top.Name, Caption, ColourRole.TextPrimary, text, y, w - Inset - text);
            var time = Time(draw, Top, value, value == FamilyType.BodyStrong ? w - Inset - FamilySpace.S1 : w - (2 * Inset)) ?? Top.Times[^1];
            if (Said(draw, [Within, Period], w - Inset - Held(draw, value) - FamilySpace.S2 - text) is not { } period)
            {
                // Alone on its line it starts at the inset, as in a narrower and in a higher card.
                draw.Left(FaceSay.Figure, time, value, ColourRole.TextPrimary, Inset, y + line);
                return;
            }

            draw.Right(FaceSay.Figure, time, value, ColourRole.TextPrimary, w - Inset, y + line);
            draw.Left(FaceSay.Period, period, Caption, ColourRole.TextSecondary, text, y + line + (value.LineHeight > Caption.LineHeight ? 3 : 0));
        }

        /// <summary>A small square: the icon and the period over the time, the name under it.</summary>
        public void Tile(FaceDraw draw)
        {
            var room = w - (2 * Inset);
            draw.Icon(Top.Key, Top.Path, Inset, Inset);
            draw.Right(FaceSay.Period, Said(draw, [Period], room - Icon - FamilySpace.S1), Caption, ColourRole.TextSecondary, w - Inset, Inset);
            var y = Inset + Caption.LineHeight;

            // The whole time in smaller letters rather than its hours alone: a lower card has it whole, in every language.
            // It may come nearer the edge, as a lower card's does.
            var most = w - Inset - FamilySpace.S1;
            var step = Held(draw, FamilyType.Title) <= room ? FamilyType.Title : Held(draw, FamilyType.BodyStrong) <= most ? FamilyType.BodyStrong : Held(draw, CaptionStrong) <= room ? CaptionStrong : Caption;
            draw.Left(FaceSay.Figure, Time(draw, Top, step, step == FamilyType.BodyStrong ? most : room) ?? Top.Times[^1], step, ColourRole.TextPrimary, Inset, y + ((FamilyType.Title.LineHeight - step.LineHeight) / 2));
            draw.Block(FaceSay.Subject, Top.Name, Caption, ColourRole.TextPrimary, Inset, y + FamilyType.Title.LineHeight, room, 2);
        }

        // ---- every app ------------------------------------------------------------------------------

        /// <summary>A card a word wide: each app's icon over its time.</summary>
        public ScreenTimeAppsFace Stack(double high)
        {
            var side = w < 100 ? FamilySpace.S2 : Inset;
            var block = Icon + Caption.LineHeight;
            if (high < 100)
            {
                return One(draw => Pair(draw, Top, (h - block - FamilySpace.S1) / 2, FamilyType.BodyStrong));
            }

            // As many as stand whole: too narrow for a list's item, this says what it can and scrolls nothing.
            var row = Scaled(44);
            var rows = shown.Apps.Take(Math.Max(1, (int)((h - Inset) / row))).Select((app, i) =>
            {
                var draw = new FaceDraw(measure);
                Pair(draw, app, 0, Caption);
                return new ScreenTimeAppsRow(app.Key, new DipRect(0, Inset + (i * row), w, row), draw.Done());
            }).ToList();
            return new ScreenTimeAppsFace(ScreenTimeFace.Empty, rows, null, [Whole]);

            void Pair(FaceDraw draw, ScreenTimeAppShown app, double y, TypeStep step)
            {
                // Never more than a card of 100 has between its insets: a wider card says no less.
                var room = Math.Min(w - (2 * side), Math.Max(w, 100) - (2 * Inset));
                if (shown.Pictured)
                {
                    draw.Icon(app.Key, app.Path, side, y);
                }
                else
                {
                    draw.Left(FaceSay.App, app.Name, Caption, ColourRole.TextPrimary, side, y, room);
                }

                var value = step == FamilyType.BodyStrong && Held(draw, step) > room ? CaptionStrong : step;
                draw.Left(FaceSay.Figure, Time(draw, app, value, room) ?? app.Times[^1], value, ColourRole.TextPrimary, side, y + Icon);
            }
        }

        /// <summary>A narrow card: the period and all the time over the apps, each its name over its time.</summary>
        public ScreenTimeAppsFace Stacked()
        {
            var still = new FaceDraw(measure);
            var said = still.Left(FaceSay.Period, shown.Period, Caption, ColourRole.TextSecondary, Inset, Inset, w - (2 * Inset));
            still.Right(FaceSay.Sum, Held(still, Caption) <= w - (2 * Inset) - Math.Max(said, still.Wide(Most.Period, Caption)) - FamilySpace.S2 ? shown.Total : null, Caption, ColourRole.TextSecondary, w - Inset, Inset);
            return List(still, Inset + Math.Round(Caption.LineHeight) + FamilySpace.S1, w, h, ItemDensity.Dense, [Whole]);
        }

        /// <summary>
        /// [S-21163]..[S-21167] The shared list from <paramref name="top"/> down. Under 240 wide its items are the two-line ones: one line has no room
        /// for a name and its time there, and a card that is wider never says less.
        /// </summary>
        public ScreenTimeAppsFace List(FaceDraw still, double top, double wide, double high, ItemDensity density, IReadOnlyList<DipRect> cards)
        {
            var style = w < ItemRows.Narrow ? ItemStyle.DenseList
                : density == ItemDensity.Regular ? ItemStyle.List
                : wide >= TitledFrom && high >= TitledHigh ? ItemStyle.Table
                : ItemStyle.ColumnList;
            var shape = ScreenTimeAppsItems.Shape(style);
            var ground = apart && cards.Count == 0 ? WidgetGround.Transparent : WidgetGround.Card;
            var lay = ItemLayout.Lay(style, shown.Apps.Count, w, h - top, ground, shape, ItemCells.Base, grid, titles: style == ItemStyle.Table);
            var used = lay.Header + (lay.Lines * lay.Step);
            var box = new DipRect(0, top, w, h - top);
            List<DipRect> stand = [.. cards];

            // [S-21167] Under a list that is whole, the days of the app picked, else of the first.
            if (shown.Days is not null && wide >= DaysFrom && box.Height - used >= Scaled(DaysLeast))
            {
                var left = box.Height - used;
                var tall = Math.Min(Math.Min(left, Math.Max(Scaled(DaysWhole), left - DaysGap)), DaysHead + ScreenTimeBars.Tallest(w - (2 * Inset)));
                var days = new DipRect(0, h - tall, w, tall);
                Days(still, days);
                stand.Add(days);
                box = box with { Height = used - lay.Gap };
            }

            if (style == ItemStyle.Table && ground == WidgetGround.Transparent)
            {
                // A table's rows touch on either ground: one card.
                stand.Add(box);
            }

            var line = style == ItemStyle.ColumnList && w / lay.Columns >= Scaled(BarFrom) ? LineBar : 0;
            return new ScreenTimeAppsFace(still.Done(), [], new ScreenTimeAppsList(box, style, line, w >= Scaled(LedFrom) && Held(still, CaptionStrong) <= w - (2 * Inset) - Icon - FamilySpace.S2 && Named(w - (2 * Inset) - Icon - FamilySpace.S2), Held(still, FamilyType.BodyStrong) <= w - (2 * Inset), Held(still, Caption) <= w - (2 * Inset)), stand);
        }

        /// <summary>What the days' box has over and under their bars.</summary>
        private static double DaysHead => (2 * FamilySpace.S1) + Math.Round(Caption.LineHeight) + (Inset / 2);

        private void Days(FaceDraw draw, DipRect box)
        {
            var y = box.Y + FamilySpace.S1;
            draw.Right(FaceSay.Label, shown.DaysPeak, Caption, ColourRole.TextSecondary, w - Inset, y);

            // The title is never cut: whole beside the longest peak, else the app's name, which alone may be.
            var room = w - (3 * Inset) - Math.Max(draw.Wide(shown.DaysPeak, Caption), draw.Wide(Most.Peak, Caption));
            var (says, title) = draw.Wide(shown.DaysTitle, Caption) <= room ? (FaceSay.Label, shown.DaysTitle) : (FaceSay.Subject, shown.DaysApp);
            draw.Left(says, title, Caption, ColourRole.TextSecondary, Inset, y, room);
            var from = Math.Round(y + Caption.LineHeight + FamilySpace.S1);
            ScreenTimeBars.Draw(draw, shown.Days!, new DipRect(Inset, from, w - (2 * Inset), box.Y + box.Height - (Inset / 2) - from), times: true);
        }

        /// <summary>[S-21166] The Regular item alone: the icon 32 beside the name and the time, the bar, what all the time was and today's time under it.</summary>
        private void Regular(FaceDraw draw, double y)
        {
            var app = Top;
            var right = w - Inset;
            var text = Lead(FamilyShape.IconLarge);
            if (shown.Pictured)
            {
                draw.Icon(app.Key, app.Path, Inset, y + ((Scaled(60) - FamilyShape.IconLarge) / 2), FamilyShape.IconLarge);
            }

            var top = Math.Round(y + FamilySpace.S1);
            draw.Right(FaceSay.Figure, app.Times[0], FamilyType.BodyStrong, ColourRole.TextPrimary, right, top);
            draw.Left(FaceSay.Subject, app.Name, FamilyType.Body, ColourRole.TextPrimary, text, top, right - Held(draw, FamilyType.BodyStrong) - Inset - text);
            var bar = Math.Round(top + FamilyType.Body.LineHeight) + 6;
            draw.Fill(FaceSay.Label, text, bar, right - text, Track, ColourRole.Track, 1, Track / 2);
            draw.Fill(FaceSay.App, text, bar, Math.Max(2, Math.Round((right - text) * app.Part)), Track, ColourRole.Accent, ScreenTimeBars.Faint, Track / 2);
            var under = bar + Track + 6;
            var room = right - text;
            var share = draw.Wide(Of(Most.Share, Most.Whole, Most.Within), Caption);
            if (app.BesideWords is { } words && share + Inset + draw.Wide(Most.BesideWords, Caption) <= room)
            {
                draw.Right(FaceSay.Compare, words, Caption, ColourRole.TextSecondary, right, under);
            }

            var whole = share <= room;
            draw.Left(FaceSay.Period, whole ? Of(app.Share, shown.Total, shown.Within) : Said(draw, [Within], room), Caption, ColourRole.TextSecondary, text, under);
        }

        private static string Of(string share, string total, string within) => Str.WidgetsC_ScreenTime_ShareOfTotal.Format(("share", share), ("total", total), ("within", within));

        /// <summary>Where the name starts: after its picture, or on the inset where no app has one.</summary>
        private double Lead(double side) => shown.Pictured ? Inset + side + FamilySpace.S2 : Inset;
    }
}
