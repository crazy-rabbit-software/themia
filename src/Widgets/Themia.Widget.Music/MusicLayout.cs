using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Widget.Music;

/// <summary>[S-21081] What stands at a place of Now playing's body.</summary>
public enum MusicSlot
{
    Cover,

    /// <summary>The song, where no title bar says it.</summary>
    Title,

    /// <summary>The artist, with the album where both are whole.</summary>
    Byline,

    /// <summary>The progress: the system widgets' one thick bar, dragged to seek.</summary>
    Bar,
    Previous,
    PlayPause,
    Next,

    /// <summary>What an idle card says, and the hint under it.</summary>
    Say,
    Hint,
}

/// <summary>[S-21081] One part of the body: its box in whole DIPs and, for a text, what it says and how.</summary>
public sealed record MusicSpot(MusicSlot Slot, GraphBox Box)
{
    public string Text { get; init; } = string.Empty;

    public TypeStep? Step { get; init; }

    public ColourRole Role { get; init; } = ColourRole.TextPrimary;

    /// <summary>A cover that is the whole card and takes its corners.</summary>
    public bool Edge { get; init; }
}

/// <summary>[S-21081] The width of a text on a type step.</summary>
public delegate double MusicMeasure(string text, TypeStep step);

/// <summary>
/// [S-22640] Now playing by the system widgets' rules: the title bar says the song and the time, the body has their margins
/// (<see cref="MeterLayout.Edge"/>) and is filled by the cover and the one thick progress bar; between them the artist, the buttons at the right.
/// A larger card is the same one larger, nothing is written on the cover or the bar, and what stands never follows the song. Pure.
/// </summary>
public static class MusicLayout
{
    /// <summary>[S-21083] A button's square, and what stands between two parts.</summary>
    public const double Button = FamilyShape.Button, Gap = FamilySpace.S2;

    /// <summary>[S-16507] A new card that shows the cover alone: a square.</summary>
    public const double AloneSide = 160;

    /// <summary>The narrowest column beside a cover: the artist's first letters and the three buttons.</summary>
    private static double Column => (3 * Button) + Gap + CardForms.Of(40);

    /// <summary>The lowest body whose parts stand under each other; a lower one is a line.</summary>
    private static double Low => CardForms.Of(48);

    /// <summary>The least the progress bar and a cover are worth drawing at.</summary>
    private const double LeastBar = FamilySpace.S2, LeastCover = 40;

    /// <summary>[S-22640] A new card's size, its title bar with it: a system widget's, or a square cover over the rest.</summary>
    public static WidgetSizing Natural(MusicStyle style, IReadOnlyCollection<MusicPart> shown, HeadConfig head)
    {
        ArgumentNullException.ThrowIfNull(shown);
        return Alone(shown) ? WidgetSizing.Of(AloneSide, AloneSide)
            : HeadLayout.Over(style == MusicStyle.Cover && shown.Contains(MusicPart.Cover) ? WidgetSizing.Of(300, 300) : MeterLayout.Natural, head);
    }

    /// <summary>[S-22640] What the title bar asks before it stands: under it the names with the buttons and the bar have their room; a cover alone has none.</summary>
    public static HeadItem Least(IReadOnlyCollection<MusicPart> shown, double width, double height)
        => new(!Alone(shown) && width >= CardForms.Of(100) && height >= CardForms.Of(90) ? 0 : double.PositiveInfinity, 0, Own: true);

    /// <summary>[S-16507] The cover and nothing else: the picture is the card.</summary>
    public static bool Alone(IReadOnlyCollection<MusicPart> shown) => shown.Count == 1 && shown.Contains(MusicPart.Cover);

    /// <summary>The body's parts in <paramref name="room"/> (<see cref="MeterRoom.Bar"/> high its title bar), from the body's own top left.</summary>
    public static IReadOnlyList<MusicSpot> Fit(MusicStyle style, IReadOnlyCollection<MusicPart> shown, MusicSays says, MeterRoom room, MusicMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(shown);
        ArgumentNullException.ThrowIfNull(says);
        ArgumentNullException.ThrowIfNull(measure);
        var pen = new Pen(shown, says, room, measure);
        pen.Draw(style);
        return pen.Spots;
    }

    private sealed class Pen(IReadOnlyCollection<MusicPart> shown, MusicSays says, MeterRoom room, MusicMeasure measure)
    {
        private readonly double _w = Math.Floor(room.Width);
        private readonly double _h = Math.Floor(Math.Max(0, room.Height - room.Bar));

        public List<MusicSpot> Spots { get; } = [];

        /// <summary>The song already stands on a line of its own.</summary>
        private bool _said;

        private bool Titled => !_said && room.Bar <= 0 && Has(MusicPart.Title) && says.Title.Length > 0;

        private static TypeStep Strong => FamilyType.BodyStrong;

        private static TypeStep Small => FamilyType.Caption;

        private bool Has(MusicPart part) => shown.Contains(part);

        private bool Bars => Has(MusicPart.Bar) && says.Timed;

        /// <summary>The buttons shown, in their one order.</summary>
        private List<MusicSlot> Keys
            => [.. new[] { (MusicPart.Previous, MusicSlot.Previous), (MusicPart.PlayPause, MusicSlot.PlayPause), (MusicPart.Next, MusicSlot.Next) }.Where(k => Has(k.Item1)).Select(k => k.Item2)];

        public void Draw(MusicStyle style)
        {
            if (_w < 1 || _h < 1)
            {
                return;
            }

            if (!says.Track)
            {
                Idle();
                return;
            }

            if (Alone(shown))
            {
                Spots.Add(new(MusicSlot.Cover, new(0, 0, _w, _h)) { Edge = room.Bar <= 0 });
                return;
            }

            var (side, end) = MeterLayout.Edge(room);
            side = room.Edgeless ? 0 : side;
            var (wide, high) = (_w - (2 * side), _h - (2 * end));
            if (wide < 1 || high < 1)
            {
                return;
            }

            if (room.Bar <= 0 && _h < Low)
            {
                Line(side, wide);
                return;
            }

            if (_w < CardForms.Of(100))
            {
                Tile(side, end, wide, high);
                return;
            }

            // Beside a cover as high as the body the rest needs its column; without one the cover stands over the rest.
            if (Has(MusicPart.Cover) && (style == MusicStyle.Cover || wide - high - FamilySpace.Inset < Column))
            {
                Under(side, end, wide, high);
                return;
            }

            var from = 0.0;
            if (Has(MusicPart.Cover))
            {
                Spots.Add(new(MusicSlot.Cover, new(side, end, high, high)));
                from = high + FamilySpace.Inset;
            }

            Rest(side + from, end, wide - from, high);
        }

        // ---- the forms -------------------------------------------------------------------------------

        /// <summary>Nothing playing: one quiet line, and the hint under it where both are whole.</summary>
        private void Idle()
        {
            var side = _w < CardForms.Of(100) ? FamilySpace.S1 : FamilySpace.Inset;
            var wide = Math.Max(0, _w - (2 * side));
            var said = measure(says.Nothing, Small) <= wide ? says.Nothing : says.Nobody;
            var two = says.Hint.Length > 0 && _h >= 2 * Small.LineHeight && measure(says.Hint, Small) <= wide;
            var top = room.Bar > 0 ? FamilySpace.S2 : Math.Max(0, Math.Floor((_h - ((two ? 2 : 1) * Small.LineHeight)) / 2));
            Spots.Add(new(MusicSlot.Say, new(side, top, wide, Small.LineHeight)) { Text = said, Step = Small, Role = ColourRole.TextSecondary });
            if (two)
            {
                Spots.Add(new(MusicSlot.Hint, new(side, top + Small.LineHeight, wide, Small.LineHeight)) { Text = says.Hint, Step = Small, Role = ColourRole.TextTertiary });
            }
        }

        /// <summary>A low card: the cover, the song, the buttons at the right.</summary>
        private void Line(double side, double wide)
        {
            var tall = Math.Max(1, _h - (2 * Math.Min(FamilySpace.S1, Math.Floor(_h / 6))));
            var (x, right) = (side, side + wide);
            var least = Titled ? CardForms.Of(60) : 0;
            right = Buttons(x, right, 0, _h, least);
            if (Has(MusicPart.Cover) && right - x - tall - Gap >= least + (Titled ? CardForms.Of(20) : 0))
            {
                Spots.Add(new(MusicSlot.Cover, new(x, Math.Floor((_h - tall) / 2), tall, tall)));
                x += tall + Gap;
            }

            Words(x, 0, right - x, _h);
        }

        /// <summary>Under 100 wide: the cover, and under it play where it leaves the cover room; without a cover the song over it.</summary>
        private void Tile(double side, double end, double wide, double high)
        {
            var key = Has(MusicPart.PlayPause) && high >= Button && wide >= Button;
            var under = key && (!Has(MusicPart.Cover) || high >= Button + Gap + LeastCover) ? Button + Gap : 0;
            var top = high - under;
            if (Has(MusicPart.Cover))
            {
                Spots.Add(new(MusicSlot.Cover, new(side, end, wide, top)));
            }
            else
            {
                Words(side, end, wide, Math.Max(0, top));
            }

            if (under > 0)
            {
                Spots.Add(new(MusicSlot.PlayPause, new(side + Math.Floor((wide - Button) / 2), end + high - Button, Button, Button)));
            }
        }

        /// <summary>The cover from side to side over the names, the buttons and the bar.</summary>
        private void Under(double side, double end, double wide, double high)
        {
            var own = Titled ? Strong.LineHeight : 0;
            var head = Math.Max(Head(wide), own + (Keys.Count > 0 ? Button : own > 0 && Byline(double.PositiveInfinity).Length > 0 ? Small.LineHeight : 0));
            var bar = Bars ? Math.Clamp(Math.Round(high * 0.1), LeastBar, FamilySpace.S4 + FamilySpace.S2) : 0;
            var rest = head + (bar > 0 && head > 0 ? Gap : 0) + bar;
            var cover = high - rest - (rest > 0 ? FamilySpace.Inset : 0);
            if (cover < LeastCover)
            {
                Rest(side, end, wide, high);
                return;
            }

            Spots.Add(new(MusicSlot.Cover, new(side, end, wide, cover)));
            if (rest > 0)
            {
                Rest(side, end + high - rest, wide, rest);
            }
        }

        /// <summary>The names with the buttons at their right, and the bar over all that is left.</summary>
        private void Rest(double x, double y, double wide, double high)
        {
            // Where no title bar says the song it has a line of its own, so the buttons take nothing of it.
            if (Titled && high >= Strong.LineHeight + Button + Gap + LeastBar)
            {
                Spots.Add(new(MusicSlot.Title, new(x, y, wide, Strong.LineHeight)) { Text = says.Title, Step = Strong });
                _said = true;
                Rest(x, y + Strong.LineHeight, wide, high - Strong.LineHeight);
                return;
            }

            var head = Math.Min(Head(wide), high);
            var gap = head > 0 ? Gap : 0;
            var bar = Bars && high - head - gap >= LeastBar;

            // With nothing under them they stand in the middle, in line with the cover's.
            var top = bar ? y : y + Math.Floor((high - head) / 2);
            if (head > 0)
            {
                var right = Buttons(x, x + wide, top, head, Named(wide) ? CardForms.Of(40) : 0);
                Words(x, top, right - x, head);
            }

            if (bar)
            {
                Spots.Add(new(MusicSlot.Bar, new(x, y + head + gap, wide, high - head - gap)));
            }
        }

        // ---- the parts -------------------------------------------------------------------------------

        private bool Named(double wide) => wide >= 1 && (Titled || Byline(double.PositiveInfinity).Length > 0);

        /// <summary>The height of the names and the buttons beside each other.</summary>
        private double Head(double wide) => Math.Max(
            (Titled ? Strong.LineHeight : 0) + (Named(wide) && Byline(double.PositiveInfinity).Length > 0 ? Small.LineHeight : 0),
            Keys.Count > 0 ? Button : 0);

        /// <summary>The artist with the album, else the artist, else the album.</summary>
        private string Byline(double wide)
        {
            var artist = Has(MusicPart.Artist) ? says.Artist : string.Empty;
            var album = Has(MusicPart.Album) ? says.Album : string.Empty;
            var both = artist.Length > 0 && album.Length > 0 ? $"{artist} · {album}" : string.Empty;
            return both.Length > 0 && measure(both, Small) <= wide ? both : artist.Length > 0 ? artist : album;
        }

        /// <summary>The buttons against <paramref name="right"/>, as many as leave <paramref name="least"/> beside them: all, or play alone.</summary>
        /// <returns>Where the names end.</returns>
        private double Buttons(double left, double right, double top, double high, double least)
        {
            var size = Math.Min(Button, high);
            var beside = least > 0 ? least + Gap : 0;
            var keys = Keys;
            if (keys.Count * size > right - left - beside)
            {
                keys = [.. keys.Where(k => k == MusicSlot.PlayPause)];
            }

            if (keys.Count == 0 || size > right - left - beside)
            {
                return right;
            }

            var x = right - (keys.Count * size);
            var end = x - Gap;
            foreach (var key in keys)
            {
                Spots.Add(new(key, new(x, top + Math.Floor((high - size) / 2), size, size)));
                x += size;
            }

            return end;
        }

        /// <summary>The song where no title bar says it, the artist under it, in the middle of <paramref name="high"/>.</summary>
        private void Words(double x, double y, double wide, double high)
        {
            var byline = Byline(wide);
            var title = Titled && high >= Strong.LineHeight;
            var small = byline.Length > 0 && high >= Small.LineHeight + (title ? Strong.LineHeight : 0);
            var top = y + Math.Floor((high - (title ? Strong.LineHeight : 0) - (small ? Small.LineHeight : 0)) / 2);
            if (wide < 1)
            {
                return;
            }

            if (title)
            {
                Spots.Add(new(MusicSlot.Title, new(x, top, wide, Strong.LineHeight)) { Text = says.Title, Step = Strong });
                top += Strong.LineHeight;
            }

            if (small)
            {
                Spots.Add(new(MusicSlot.Byline, new(x, top, wide, Small.LineHeight)) { Text = byline, Step = Small, Role = ColourRole.TextSecondary });
            }
        }
    }
}
