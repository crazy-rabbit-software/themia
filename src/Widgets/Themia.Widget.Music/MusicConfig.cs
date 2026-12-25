using System.Text.Json;
using System.Text.Json.Serialization;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Parts;
using Themia.Widget.Music;

namespace Themia.Core.Model;

/// <summary>[S-16500] Now playing's styles: the track beside its cover, or the cover itself.</summary>
[JsonConverter(typeof(MusicStyleJson))]
public enum MusicStyle
{
    /// <summary>[S-21080] The cover at the left, the artist, the buttons and the progress bar beside it.</summary>
    Side = 0,

    /// <summary>[S-21086] The cover from side to side over the artist, the buttons and the progress bar.</summary>
    Cover = 1,
}

/// <summary>
/// [S-21080] The style on the wire. The three cut on 2026-12-23 read as what they became, which <see cref="MusicConfig.Repair"/>
/// settles and says in the log: Stacked and Full art are Cover, Strip is Side without its cover.
/// </summary>
public sealed class MusicStyleJson : JsonConverter<MusicStyle>
{
    internal const MusicStyle WasCover = (MusicStyle)(-2), WasStrip = (MusicStyle)(-3);

    private static readonly StyleJsonConverter<MusicStyle> Names = new();

    public override MusicStyle Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => (reader.TokenType == JsonTokenType.String ? reader.GetString()?.ToUpperInvariant() : null) switch
        {
            "STACKED" or "FULLART" => WasCover,
            "STRIP" => WasStrip,
            _ => Names.Read(ref reader, typeToConvert, options),
        };

    public override void Write(Utf8JsonWriter writer, MusicStyle value, JsonSerializerOptions options) => Names.Write(writer, value, options);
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
/// [S-16500] Now playing: what Windows is playing, from its own media session, as one widget in two styles
/// (<see cref="MusicStyle"/>), every part of its face shown or hidden on its own (<see cref="HiddenParts"/>, [S-19000]), and when it
/// hides ([S-1464]).
/// </summary>
public sealed class MusicConfig : WidgetConfig, IStyled, IHidesWhenIdle, IDrawsItems, IHasParts<MusicPart>, IHeaded
{
    /// <summary>[S-22640] What its title bar remembers: shown, at the foot or hidden, as every widget's.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-16509] Its one item is the face's light: a fill, no text of the item layer's.</summary>
    bool IDrawsItems.DrawsItemText => false;

    /// <summary>[S-16500] The layout; a new card's is Side.</summary>
    public MusicStyle Style { get; set; } = MusicStyle.Side;

    private static readonly StyleOption[] MusicStyles =
    [
        StyleOption.Of(MusicStyle.Side, MusicStr.Styles_Music_Side.Local(), 0xE93C),
        StyleOption.Of(MusicStyle.Cover, MusicStr.Music_Element_Cover.Local(), 0xEA37),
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

    /// <summary>[S-1464] When the widget paints nothing at all; edit mode always shows it.</summary>
    public MusicHideWhenIdle HideWhenIdle { get; set; } = MusicHideWhenIdle.Never;

    /// <summary>[S-21080] A cut style becomes what replaced it; an unknown hide-when-idle mode reads Never; the parts are repaired ([S-19006]): hiding every one shows every one again.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var notes = new List<string>();
        if (Style is MusicStyleJson.WasCover or MusicStyleJson.WasStrip)
        {
            var strip = Style == MusicStyleJson.WasStrip;
            Style = strip ? MusicStyle.Side : MusicStyle.Cover;
            if (strip && HiddenParts is not null && !HiddenParts.Contains(MusicPart.Cover))
            {
                HiddenParts.Insert(0, MusicPart.Cover);
            }

            notes.Add(strip ? "Music widget had the cut style Strip; side without its cover" : "Music widget had a cut picture style; cover");
        }

        if (!Enum.IsDefined(HideWhenIdle))
        {
            HideWhenIdle = MusicHideWhenIdle.Never;
            notes.Add("Music widget had an unknown hide-when-idle mode");
        }

        notes.AddRange(PartRules.Repair<MusicPart, MusicParts>(this, "Music widget"));
        notes.AddRange(RollUps.Repair(this, "music"));
        return notes;
    }

    public override WidgetConfig Clone() => new MusicConfig
    {
        Style = Style,
        Head = Head.Clone(),
        HiddenParts = [.. HiddenParts ?? []],
        HideWhenIdle = HideWhenIdle,
    };
}
