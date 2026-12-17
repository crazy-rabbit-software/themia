using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Picture;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.Music;

/// <summary>[S-16518] What a press on the item's parts does: the transport, the seek slider's value (0..100) and its thumb taken or let go.</summary>
public sealed record MusicActions(Action Previous, Action PlayPause, Action Next, Action<double> Seek, Action<bool> Held);

/// <summary>
/// [S-16518] [S-16519] [S-16506] [S-16503] [S-16522] Now playing on the bases (WR-101, owner 2026-12-16: "you should basically
/// move all to a similar design"): the Strip is the thin row, the Side cover the row item, Stacked and Full art the picture base
/// with that row item under the cover or over its foot, a cover alone the picture base bare; the widget maps its track to the
/// bases' records (<see cref="Item"/>, <see cref="Picture"/>) and lays nothing out. The cover leads (Side) or is the picture,
/// the title and the artist and album are the item's lines, the seek bar its slider part, the elapsed time and the length its
/// value ("1:14 / 3:42", held to the track's template, WR-15), previous, play/pause (the primary) and next its controls at the
/// row's end (owner, 2026-11-23: "move the action buttons on the right side of the text and right align them"). Every part
/// stays an option (WR-81): one left out is no part of the item and its room closes. Pure.
/// </summary>
public static class MusicFace
{
    /// <summary>The cover lead's key: the view draws the picture in the lead's slot (<c>ItemList.Lead</c>).</summary>
    public const string CoverKey = "cover";

    /// <summary>[S-16518] The seek slider's step on its 0..100: a tenth of a percent, a second of a track of a quarter hour.</summary>
    public const double SeekStep = 0.1;

    /// <summary>
    /// [S-16520] An ordinary name's length in characters (a title, an artist, an album): two words of eight, the family's
    /// <see cref="FamilyType.EstimateWidth"/> making its room. A longer one is cut with its ellipsis.
    /// </summary>
    public const int OrdinaryName = 16;

    /// <summary>[S-16507] A cover alone on a new card: a square of 160.</summary>
    public const double CoverSide = 160;

    /// <summary>[S-16522] The cover's shape on the picture base: a square (its height per width).</summary>
    public const double CoverShape = 1;

    /// <summary>[S-16510] What a time's box holds past its template's estimate: the estimate is close, never a measure.</summary>
    public const double TimeSlack = 2;

    /// <summary>[S-16510] The widest times there are: an hour-long track's (WR-14).</summary>
    public static string WidestTemplate => TimeTemplate(TimeSpan.FromHours(1));

    /// <summary>
    /// [S-16510] A time's template (WR-15, owner 2026-11-20: "the clock right now changes its layout depending on the time
    /// that it shows"): the track's length with every figure an 8; a length past ten minutes or unknown (a stream) "88:88".
    /// The elapsed time and the length both stand in it, so neither moves nor is cut as the seconds go by.
    /// </summary>
    public static string TimeTemplate(TimeSpan duration)
    {
        var shown = duration > TimeSpan.Zero ? MusicRules.Clock(duration) : "88:88";
        return new string([.. shown.Select(c => char.IsDigit(c) ? '8' : c)]);
    }

    /// <summary>
    /// [S-16518] [S-16522] Whether <paramref name="style"/> showing <paramref name="shown"/> is drawn on the item bases alone: the
    /// Side cover and the Strip, unless the cover is all it shows (the picture filling the card, [S-16507]); Stacked and Full
    /// art with their cover hidden (no picture: the row item alone). Everything else stands on the picture base.
    /// </summary>
    public static bool OnBase(MusicStyle style, IReadOnlyCollection<MusicPart> shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        var item = shown.Any(p => p != MusicPart.Cover);
        return style is MusicStyle.Side or MusicStyle.Strip ? item : item && !shown.Contains(MusicPart.Cover);
    }

    /// <summary>
    /// [S-16522] [S-16507] The picture base's spec where the card stands on it (<see cref="OnBase"/> false): the cover is the
    /// picture; with any other part shown the item is the Side's row item without its lead, under the cover (Stacked) or over
    /// its foot on the scrim (Full art), its least its own ([S-16521]); a cover alone has no item.
    /// </summary>
    public static PictureSpec Picture(MusicStyle style, IReadOnlyCollection<MusicPart> shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        if (!shown.Any(p => p != MusicPart.Cover))
        {
            return PictureSpec.Bare;
        }

        return new PictureSpec(
            Item: ItemBase.Row,
            At: style == MusicStyle.Stacked ? PictureItemAt.Under : PictureItemAt.Over,
            Shape: Shape(style, shown),
            Controls: Buttons(shown),
            Titled: Texts(shown)) { ItemLeast = Least(style, shown) };
    }

    /// <summary>
    /// [S-16509] [S-18721] Whether the card's light is the picture base's foot item: Full art with an item over its cover, whose
    /// picture covers the card's own light. Everywhere else the card lights (the Side and the Strip on their base, Stacked's
    /// item under the cover on the card's ground).
    /// </summary>
    public static bool LightsFoot(MusicStyle style, IReadOnlyCollection<MusicPart> shown)
        => !OnBase(style, shown) && Picture(style, shown) is { Item: not null, At: PictureItemAt.Over };

    /// <summary>[S-16518] The base a style is drawn on: the Strip the thin row, the Side cover the row item.</summary>
    public static ItemBase Base(MusicStyle style) => style == MusicStyle.Strip ? ItemBase.Thin : ItemBase.Row;

    private static int Buttons(IReadOnlyCollection<MusicPart> shown)
        => (shown.Contains(MusicPart.Previous) ? 1 : 0) + (shown.Contains(MusicPart.PlayPause) ? 1 : 0) + (shown.Contains(MusicPart.Next) ? 1 : 0);

    private static bool Texts(IReadOnlyCollection<MusicPart> shown)
        => shown.Contains(MusicPart.Title) || shown.Contains(MusicPart.Artist) || shown.Contains(MusicPart.Album);

    private static bool Timed(IReadOnlyCollection<MusicPart> shown) => shown.Contains(MusicPart.Elapsed) || shown.Contains(MusicPart.Length);

    /// <summary>
    /// [S-16518] The item's parts as the base draws them: the cover lead (Side), the lines, the times as the value, the transport,
    /// the slider. [S-16525] On the row item the lines' room is two lines whatever shows (a subtitle's room, drawn only where
    /// the artist or album is), so the item stands 60 with any part left out and what it draws is centred in it.
    /// </summary>
    public static ItemShape Shape(MusicStyle style, IReadOnlyCollection<MusicPart> shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        var sub = shown.Contains(MusicPart.Artist) || shown.Contains(MusicPart.Album);
        return new ItemShape(
            Lead: style == MusicStyle.Side && shown.Contains(MusicPart.Cover),
            Subtitle: Base(style) == ItemBase.Row || (sub && shown.Contains(MusicPart.Title)),
            End: Timed(shown),
            Bar: false,
            Note: false,
            Reading: false,
            Controls: Buttons(shown),
            Slider: shown.Contains(MusicPart.Bar));
    }

    /// <summary>
    /// [S-16510] [S-16518] The value: the elapsed time and the length with a "/" between them, or whichever of the two shows;
    /// empty for neither.
    /// </summary>
    public static string Times(string elapsed, string length, bool showElapsed, bool showLength)
        => showElapsed && showLength ? $"{elapsed} / {length}" : showElapsed ? elapsed : showLength ? length : string.Empty;

    /// <summary>[S-16510] The value's room: the times in the track's template (every figure an 8), so they never move (WR-15).</summary>
    public static ReadoutText Held(string template, IReadOnlyCollection<MusicPart> shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        return new ReadoutText(Times(template, template, shown.Contains(MusicPart.Elapsed), shown.Contains(MusicPart.Length)));
    }

    /// <summary>
    /// [S-16518] [S-16520] The value's width for <paramref name="template"/>: estimated in the base's text end's type (Body, the
    /// quiet end on both bases), a slack of 2 for the font's own rounding.
    /// </summary>
    public static double ValueWidth(string template, IReadOnlyCollection<MusicPart> shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        var text = Held(template, shown).Value;
        if (text.Length == 0)
        {
            return 0;
        }

        return Math.Ceiling(HeroFit.Ems(text) * FamilyType.Body.FontSize) + TimeSlack;
    }

    /// <summary>
    /// [S-16521] What gives way as the row narrows, in order: the times first, then previous and next (the transport's
    /// <see cref="ItemControl.Keep"/> 1; play/pause and the title stay last). Between the steps the base's own giving way
    /// runs: the artist and album cut by the line's ellipsis to the line's start, the slider down to its least, and at the
    /// last the title over the slider as narrow as the slider's least travel.
    /// </summary>
    public static IReadOnlyList<MusicPart[]> GiveWay { get; } =
    [
        [MusicPart.Elapsed, MusicPart.Length],
        [MusicPart.Previous, MusicPart.Next],
    ];

    /// <summary>
    /// [S-16521] The parts <paramref name="shown"/> draws at <paramref name="width"/>: each step of <see cref="GiveWay"/> left out
    /// while the row is narrower than the base's least for what is still shown (<see cref="Need"/>); never a step that would
    /// leave the item nothing to draw. Off the bases, or with no width yet, all of them.
    /// </summary>
    public static IReadOnlyCollection<MusicPart> Fit(MusicStyle style, IReadOnlyCollection<MusicPart> shown, double width)
    {
        ArgumentNullException.ThrowIfNull(shown);
        if (!Itemed(style, shown) || !double.IsFinite(width) || width <= 0)
        {
            return shown;
        }

        var at = shown;
        foreach (var step in GiveWay)
        {
            if (width >= Need(style, at))
            {
                break;
            }

            var less = at.Except(step).ToList();
            if (less.Any(p => p != MusicPart.Cover))
            {
                at = less;
            }
        }

        return at;
    }

    /// <summary>
    /// [S-16521] The base's least for <paramref name="shown"/> (<see cref="ItemBases.Face"/>): the start of its lines, the slider's
    /// least travel, the widest times there are (an hour-long track's, WR-14) and the transport beside them.
    /// </summary>
    public static double Need(MusicStyle style, IReadOnlyCollection<MusicPart> shown) => Face(style, shown).Min.Width;

    private static double Start(IReadOnlyCollection<MusicPart> shown) => Texts(shown) ? FamilySpace.ColumnGap * 8 : 0;

    /// <summary>Whether the card draws an item: on its base, or on the picture base with any part but the cover.</summary>
    private static bool Itemed(MusicStyle style, IReadOnlyCollection<MusicPart> shown)
        => OnBase(style, shown) || shown.Any(p => p != MusicPart.Cover);

    /// <summary>
    /// [S-16521] The item's own least for <paramref name="shown"/>: every step of <see cref="GiveWay"/> taken, the line down to
    /// the slider's least travel where the slider shows (else its start), by the base's least rule (the insets, the lead, the
    /// middle, 12 and the end: <see cref="ItemLayout.Face"/>) with no floor of the row's 220; the floor is the card's to add.
    /// </summary>
    public static double Least(MusicStyle style, IReadOnlyCollection<MusicPart> shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        var at = Fit(style, shown, 1);
        var on = Base(style);
        var shape = Shape(style, at);
        var start = shape.Slider && on == ItemBase.Row ? 0 : Start(at);
        var lead = shape.Lead ? ItemBases.LeadSide(on) + FamilySpace.GlyphGap : 0;
        var end = ValueWidth(WidestTemplate, at) + BaseStyles.Beside(ItemControls.Place(on, shape.Controls), shape.Controls);
        return Math.Ceiling(ItemSliders.Middle(on, shape.Slider, ItemLayout.LineRoom(start)) + lead + FamilySpace.S3 + end + (2 * FamilySpace.Inset));
    }

    private static WidgetSizing Face(MusicStyle style, IReadOnlyCollection<MusicPart> shown)
    {
        var on = Base(style);
        var shape = Shape(style, shown);
        var end = ValueWidth(WidestTemplate, shown) + BaseStyles.Beside(ItemControls.Place(on, shape.Controls), shape.Controls);
        return ItemBases.Face(on, shape, Start(shown), end);
    }

    /// <summary>
    /// [S-16518] [S-17103] [S-16520] [S-16521] The card on its base: one item tall; its least what is left when every step of
    /// <see cref="GiveWay"/> has given way (<see cref="Fit"/>); its natural every part's least and the room its middle needs past
    /// that to hold an ordinary track's line whole (<see cref="Line"/>: on the row over the slider, on the thin row the name first
    /// beside the slider's least).
    /// </summary>
    public static WidgetSizing Sizing(MusicStyle style, IReadOnlyCollection<MusicPart> shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        var on = Base(style);
        var shape = Shape(style, shown);
        var start = Start(shown);
        var face = Face(style, shown);
        var least = Math.Max(ItemLayout.LeastWidth, Least(style, shown));
        var line = Line(shown);
        var whole = shape.Slider && on == ItemBase.Thin ? ItemSliders.NameFirstMiddle(line) : ItemSliders.Middle(on, shape.Slider, line);
        var middle = ItemSliders.Middle(on, shape.Slider, ItemLayout.LineRoom(start));
        var natural = Math.Max(face.Natural.Width, Math.Ceiling(face.Min.Width + Math.Max(0, whole - middle)));
        var h = face.Natural.Height;
        return WidgetSizing.Range(face.Min with { Width = least }, new(natural, h), new(Math.Max(face.Max.Width, natural), h)) with { KeepsHeight = true };
    }

    /// <summary>
    /// [S-16520] The room of an ordinary track's line: <see cref="OrdinaryName"/> characters for each name it shows (the title,
    /// the artist, the album) in the lines' type (Body), the gap between the title and the subtitle; 0 for none.
    /// </summary>
    public static double Line(IReadOnlyCollection<MusicPart> shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        var names = new[] { MusicPart.Title, MusicPart.Artist, MusicPart.Album }.Count(shown.Contains);
        if (names == 0)
        {
            return 0;
        }

        var gap = shown.Contains(MusicPart.Title) && names > 1 ? FamilySpace.S2 : 0;
        return Math.Ceiling(FamilyType.EstimateWidth(FamilyType.Body, names * OrdinaryName) + gap);
    }

    /// <summary>
    /// [S-16523] The card on the picture base: a cover alone a square of 160 (<see cref="CoverSide"/>) down to the grid's least
    /// widget, its card the user's on both axes ([S-16507]); with the item its least the item's own (<see cref="Least"/>) over
    /// the base's band of picture, its natural as wide as every part's least and the title whole (an ordinary one,
    /// <see cref="OrdinaryName"/>: the artist and album may cut there), the square cover over the item (Stacked) or under it to
    /// the card's edges (Full art), and its height stopping where the cover is square (<see cref="PictureLayout.Shaped"/>, WR-17);
    /// [S-16524] never shorter than its least width's square cover (and the item under it).
    /// </summary>
    public static WidgetSizing PictureSizing(MusicStyle style, IReadOnlyCollection<MusicPart> shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        var spec = Picture(style, shown);
        if (spec.Item is null)
        {
            var corner = new SizeDip(WidgetSizing.LeastScaled, WidgetSizing.LeastScaled);
            var side = new SizeDip(CoverSide, CoverSide);
            return PictureLayout.Sizing(spec, WidgetSizing.Range(corner, side, side) with { Room = StretchRoom.Picture });
        }

        var title = Texts(shown) ? Math.Ceiling(FamilyType.EstimateWidth(FamilyType.Body, OrdinaryName)) : 0;
        var whole = ItemSliders.Middle(ItemBase.Row, shown.Contains(MusicPart.Bar), title);
        var middle = ItemSliders.Middle(ItemBase.Row, shown.Contains(MusicPart.Bar), ItemLayout.LineRoom(Start(shown)));
        var width = Math.Ceiling(Need(style, shown) + Math.Max(0, whole - middle));
        var under = spec.At == PictureItemAt.Under ? PictureLayout.ItemHeight(spec) : 0;
        var natural = new SizeDip(width, Math.Ceiling(under + (width * CoverShape)));
        // [S-16524] At its least width the cover is whole in its shape: never a strip of picture over the item.
        var floor = PictureLayout.Least(spec);
        var least = floor with { Height = Math.Max(floor.Height, Math.Ceiling(under + (floor.Width * CoverShape))) };
        var most = new SizeDip(SizeStretch.Ceiling, SizeStretch.Ceiling);
        var sizing = PictureLayout.Sizing(spec, WidgetSizing.Range(least, natural, most) with { Room = StretchRoom.Picture });
        return PictureLayout.Shaped(spec, sizing, CoverShape);
    }

    /// <summary>[S-16518] [S-16523] The card of <paramref name="style"/> showing <paramref name="shown"/>: its item base's, or the picture base's.</summary>
    public static WidgetSizing Card(MusicStyle style, IReadOnlyCollection<MusicPart> shown)
        => OnBase(style, shown) ? Sizing(style, shown) : PictureSizing(style, shown);

    /// <summary>
    /// [S-16518] [S-16508] The track as the base's item at <paramref name="position"/> (a held thumb's while scrubbing): its lines
    /// (no title shown: the artist and album in its place, secondary; nothing playing: "--" and why, [S-16508]), the cover lead
    /// (Side), the times, the seek slider (acting where <paramref name="canSeek"/>), the transport as the session allows it
    /// (disabled, never gone, WR-12). A part left out is none of the item's.
    /// </summary>
    public static Item Item(MusicStyle style, IReadOnlyCollection<MusicPart> shown, NowPlaying now, TimeSpan position, bool canSeek, MusicActions act)
    {
        ArgumentNullException.ThrowIfNull(shown);
        ArgumentNullException.ThrowIfNull(act);
        bool Has(MusicPart part) => shown.Contains(part);
        var track = now.HasTrack;
        var subShown = Has(MusicPart.Artist) || Has(MusicPart.Album);
        var (title, subtitle) = MusicWords.Lines(now, Has(MusicPart.Artist), Has(MusicPart.Album), subShown);
        var titled = Has(MusicPart.Title);
        var name = titled ? title : subShown ? subtitle.Length > 0 ? subtitle : title : string.Empty;
        var under = titled && subShown ? subtitle : string.Empty;

        var (elapsed, length) = MusicWords.Times(now, position);
        var times = Times(elapsed, length, Has(MusicPart.Elapsed), Has(MusicPart.Length));
        // [S-16520] The times are the quiet part: the base's text end (Body, regular) in the secondary role, held to the template.
        var end = times.Length > 0 ? ItemEnd.Text(times, track ? ColourRole.TextSecondary : ColourRole.TextDisabled) : null;

        var playing = now.State == MusicState.Playing;
        var controls = new List<ItemControl>();
        if (Has(MusicPart.Previous))
        {
            controls.Add(new ItemControl(Glyphs.Previous, MusicStr.WidgetsB_Music_Previous.Text(), act.Previous, track && now.CanPrevious, Keep: 1) { Main = false });
        }

        if (Has(MusicPart.PlayPause))
        {
            controls.Add(new ItemControl(
                playing ? Glyphs.Pause : Glyphs.Play,
                (playing ? MusicStr.WidgetsB_Music_Pause : MusicStr.WidgetsB_Music_Play).Text(),
                act.PlayPause,
                track && now.CanPlayPause) { Main = true });
        }

        if (Has(MusicPart.Next))
        {
            controls.Add(new ItemControl(Glyphs.Next, MusicStr.WidgetsB_Music_Next.Text(), act.Next, track && now.CanNext, Keep: 1) { Main = false });
        }

        var percent = track ? MusicRules.Progress(position, now.Timeline.Duration) * 100 : 0;
        return new Item(
            "music",
            name,
            style == MusicStyle.Side && Has(MusicPart.Cover) ? new ItemLead(Glyphs.Music, ColourRole.TextTertiary, Key: CoverKey) : null,
            under,
            end,
            Tooltip: track ? $"{now.Title}\n{now.Subtitle}".Trim() : MusicRules.StatusMessage(now.State),
            Strong: track && titled,
            Muted: !track || !titled)
        {
            Controls = controls,
            Slider = Has(MusicPart.Bar)
                ? new ItemSlider(percent, act.Seek, Enabled: track && canSeek, Name: MusicStr.Music_Element_Bar.Text()) { Held = act.Held, KeepsSubtitle = true, Step = SeekStep, NameWhole = true }
                : null,
        };
    }
}
