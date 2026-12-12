using System.Text.Json;
using System.Text.Json.Serialization;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Parts;
using Themia.Widget.Music;

namespace Themia.Core.Model;

/// <summary>[S-16500] Now playing's styles: the same track and controls, a few deliberate layouts.</summary>
[JsonConverter(typeof(StyleJsonConverter<MusicStyle>))]
public enum MusicStyle
{
    /// <summary>[S-16503] The cover at the left as tall as the texts, the progress line and the transport beside it.</summary>
    Side = 0,

    /// <summary>[S-16504] The cover on top, the texts, the progress line and the transport under it.</summary>
    Stacked = 1,

    /// <summary>[S-16505] The cover is the card's band; the texts and controls stand over a scrim at its foot.</summary>
    FullArt = 2,

    /// <summary>[S-16506] One line: the title and artist, the progress, the transport; no cover.</summary>
    Strip = 3,
}

/// <summary>[S-16501] [S-19000] A part of Now playing's face that can be hidden on its own (owner, 2026-11-22: "hide almost every element separately").</summary>
public enum MusicPart
{
    Cover = 0,
    Title = 1,
    Artist = 2,
    Album = 3,
    Elapsed = 4,
    Bar = 5,
    Length = 6,
    Previous = 7,
    PlayPause = 8,
    Next = 9,
}

/// <summary>
/// [S-16501] [S-19001] Now playing's part table: the track (the cover, the title, the artist, the album) is its content, then the
/// progress (the elapsed time, the bar, the length) and the controls (previous, play or pause, next). Its face is its parts:
/// the last one shown stays.
/// </summary>
public sealed class MusicParts : IPartTable<MusicPart>
{
    private MusicParts()
    {
    }

    public static bool KeepsOne => true;

    public static PartGroup Group(MusicPart part) => part switch
    {
        MusicPart.Cover => PartGroup.Content,
        MusicPart.Title => PartGroup.Content,
        MusicPart.Artist => PartGroup.Content,
        MusicPart.Album => PartGroup.Content,
        MusicPart.Elapsed => PartGroup.Progress,
        MusicPart.Bar => PartGroup.Progress,
        MusicPart.Length => PartGroup.Progress,
        MusicPart.Previous => PartGroup.Controls,
        MusicPart.PlayPause => PartGroup.Controls,
        MusicPart.Next => PartGroup.Controls,
    };

    public static string Name(MusicPart part) => part switch
    {
        MusicPart.Cover => MusicStr.Music_Element_Cover.Text(),
        MusicPart.Title => MusicStr.Music_Element_Title.Text(),
        MusicPart.Artist => MusicStr.Music_Element_Artist.Text(),
        MusicPart.Album => MusicStr.Music_Element_Album.Text(),
        MusicPart.Elapsed => MusicStr.Music_Element_Elapsed.Text(),
        MusicPart.Bar => MusicStr.Music_Element_Bar.Text(),
        MusicPart.Length => MusicStr.Music_Element_Length.Text(),
        MusicPart.Previous => MusicStr.WidgetsB_Music_Previous.Text(),
        MusicPart.PlayPause => MusicStr.WidgetsB_Music_PlayPause.Text(),
        MusicPart.Next => MusicStr.WidgetsB_Music_Next.Text(),
    };
}

/// <summary>
/// [S-16500] Now playing: what Windows is playing, from its own media session, as one widget in a few deliberate styles
/// (<see cref="MusicStyle"/>), every part of its face shown or hidden on its own (<see cref="HiddenParts"/>, [S-19000]), and when it
/// hides ([S-1464]).
/// </summary>
public sealed class MusicConfig : WidgetConfig, IStyled, IHidesWhenIdle, IDrawsItems, IHasParts<MusicPart>
{
    /// <summary>[S-16509] Its one item is the face's light: a fill, no text of the item layer's.</summary>
    bool IDrawsItems.DrawsItemText => false;

    /// <summary>[S-16500] The layout; a new card's the side cover.</summary>
    public MusicStyle Style { get; set; } = MusicStyle.Side;

    private static readonly StyleOption[] MusicStyles =
    [
        StyleOption.Of(MusicStyle.Side, MusicStr.Styles_Music_Side.Local(), 0xE93C),
        StyleOption.Of(MusicStyle.Stacked, MusicStr.Styles_Music_Stacked.Local(), 0xEA37),
        StyleOption.Of(MusicStyle.FullArt, MusicStr.Styles_Music_FullArt.Local(), 0xE740),
        StyleOption.Of(MusicStyle.Strip, MusicStr.Styles_Music_Strip.Local(), 0xE76F),
    ];

    IReadOnlyList<StyleOption> IStyled.Styles => MusicStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (MusicStyle)value;
    }

    /// <summary>[S-16501] [S-19000] The parts left out; a new card shows every one.</summary>
    [JsonConverter(typeof(PartsJsonConverter<MusicPart>))]
    public List<MusicPart> HiddenParts { get; set; } = [];

    /// <summary>[S-16506] [S-19002] The strip draws no cover.</summary>
    bool IHasParts<MusicPart>.Offers(MusicPart part) => !(part == MusicPart.Cover && Style == MusicStyle.Strip);

    /// <summary>[S-1464] When the widget paints nothing at all; edit mode always shows it.</summary>
    public MusicHideWhenIdle HideWhenIdle { get; set; } = MusicHideWhenIdle.Never;

    /// <summary>An unknown hide-when-idle mode reads Never; the parts are repaired ([S-19006]): hiding every one shows every one again.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var notes = new List<string>();
        if (!Enum.IsDefined(HideWhenIdle))
        {
            HideWhenIdle = MusicHideWhenIdle.Never;
            notes.Add("Music widget had an unknown hide-when-idle mode");
        }

        notes.AddRange(PartRules.Repair<MusicPart, MusicParts>(this, "Music widget"));
        return notes;
    }

    public override WidgetConfig Clone() => new MusicConfig
    {
        Style = Style,
        HiddenParts = [.. HiddenParts ?? []],
        HideWhenIdle = HideWhenIdle,
    };
}
