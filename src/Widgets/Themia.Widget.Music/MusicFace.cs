using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.Music;

/// <summary>[S-16518] What a press on the item's parts does: the transport, the seek slider's value (0..100) and its thumb taken or let go.</summary>
public sealed record MusicActions(Action Previous, Action PlayPause, Action Next, Action<double> Seek, Action<bool> Held);

/// <summary>
/// [S-16518] [S-16519] [S-16506] [S-16503] Now playing on the item bases (WR-101, owner 2026-12-16: "you should basically move all
/// to a similar design"): the Strip is the thin row, the Side cover the row item; the widget maps its track to the base's record
/// (<see cref="Item"/>) and lays nothing out. The cover leads (Side), the title and the artist and album are the item's lines,
/// the seek bar its slider part, the elapsed time and the length its value ("1:14 / 3:42", held to the track's template, WR-15),
/// previous, play/pause (the primary) and next its controls at the row's end (owner, 2026-11-23: "move the action buttons on
/// the right side of the text and right align them"). Every part stays an option (WR-81): one left out is no part of the item
/// and its room closes. A cover alone is still the picture filling the card ([S-16507], <see cref="MusicPlan"/>), as Stacked
/// and Full art are until the picture base. Pure.
/// </summary>
public static class MusicFace
{
    /// <summary>The cover lead's key: the view draws the picture in the lead's slot (<c>ItemList.Lead</c>).</summary>
    public const string CoverKey = "cover";

    /// <summary>[S-16518] The seek slider's step on its 0..100: a tenth of a percent, a second of a track of a quarter hour.</summary>
    public const double SeekStep = 0.1;

    /// <summary>
    /// [S-16518] Whether <paramref name="style"/> showing <paramref name="shown"/> is drawn on the item bases: the Side cover and
    /// the Strip, unless the cover is all it shows (the picture filling the card, [S-16507]).
    /// </summary>
    public static bool OnBase(MusicStyle style, IReadOnlyCollection<MusicPart> shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        return style is MusicStyle.Side or MusicStyle.Strip && shown.Any(p => p != MusicPart.Cover);
    }

    /// <summary>[S-16518] The base a style is drawn on: the Strip the thin row, the Side cover the row item.</summary>
    public static ItemBase Base(MusicStyle style) => style == MusicStyle.Strip ? ItemBase.Thin : ItemBase.Row;

    private static int Buttons(IReadOnlyCollection<MusicPart> shown)
        => (shown.Contains(MusicPart.Previous) ? 1 : 0) + (shown.Contains(MusicPart.PlayPause) ? 1 : 0) + (shown.Contains(MusicPart.Next) ? 1 : 0);

    private static bool Texts(IReadOnlyCollection<MusicPart> shown)
        => shown.Contains(MusicPart.Title) || shown.Contains(MusicPart.Artist) || shown.Contains(MusicPart.Album);

    private static bool Timed(IReadOnlyCollection<MusicPart> shown) => shown.Contains(MusicPart.Elapsed) || shown.Contains(MusicPart.Length);

    /// <summary>[S-16518] The item's parts as the base draws them: the cover lead (Side), the lines, the times as the value, the transport, the slider.</summary>
    public static ItemShape Shape(MusicStyle style, IReadOnlyCollection<MusicPart> shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        var sub = shown.Contains(MusicPart.Artist) || shown.Contains(MusicPart.Album);
        return new ItemShape(
            Lead: style == MusicStyle.Side && shown.Contains(MusicPart.Cover),
            Subtitle: sub && shown.Contains(MusicPart.Title),
            End: Timed(shown),
            Bar: false,
            Note: false,
            Reading: Timed(shown),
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
    /// [S-16518] The value's width on <paramref name="itemBase"/> for <paramref name="template"/>: estimated in its value type
    /// (the row's 16, the thin row's Body), a slack of 2 for the font's own rounding.
    /// </summary>
    public static double ValueWidth(ItemBase itemBase, string template, IReadOnlyCollection<MusicPart> shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        var text = Held(template, shown).Value;
        if (text.Length == 0)
        {
            return 0;
        }

        var size = itemBase == ItemBase.Thin ? FamilyType.BodyStrong.FontSize : ItemLayout.ValueType.FontSize;
        return Math.Ceiling(HeroFit.Ems(text) * size) + MusicPlan.TimeSlack;
    }

    /// <summary>
    /// [S-16518] [S-17103] The card on its base (<see cref="ItemBases.Face"/>): one item tall, its least holding the start of its
    /// lines, the slider's least travel, the widest times there are (an hour-long track's, WR-14) and the transport beside them.
    /// </summary>
    public static WidgetSizing Sizing(MusicStyle style, IReadOnlyCollection<MusicPart> shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        var on = Base(style);
        var shape = Shape(style, shown);
        var line = Texts(shown) ? FamilySpace.ColumnGap * 8 : 0;
        var end = ValueWidth(on, MusicPlan.WidestTemplate, shown) + BaseStyles.Beside(ItemControls.Place(on, shape.Controls), shape.Controls);
        return ItemBases.Face(on, shape, line, end);
    }

    /// <summary>[S-16518] The card of <paramref name="style"/> showing <paramref name="shown"/>: the base's where it is drawn on one, else the plan's.</summary>
    public static WidgetSizing Card(MusicStyle style, IReadOnlyCollection<MusicPart> shown)
        => OnBase(style, shown) ? Sizing(style, shown) : MusicPlan.Sizing(style, shown);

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
        var end = times.Length > 0 ? new ItemEnd(ItemEndKind.Reading, times, Role: track ? ColourRole.TextPrimary : ColourRole.TextDisabled) : null;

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
                ? new ItemSlider(percent, act.Seek, Enabled: track && canSeek, Name: MusicStr.Music_Element_Bar.Text()) { Held = act.Held, KeepsSubtitle = true, Step = SeekStep }
                : null,
        };
    }
}
