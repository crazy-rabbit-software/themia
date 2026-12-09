using System.Text.Json.Serialization;
using Themia.Core.Localization;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Widget.WeatherNow;

namespace Themia.Core.Model;

/// <summary>[S-6160] The current conditions' styles: the same reading, three looks.</summary>
[JsonConverter(typeof(StyleJsonConverter<WeatherNowStyle>))]
public enum WeatherNowStyle
{
    /// <summary>[S-723] One item: the sky's glyph, the condition and how it feels, the temperature at its end.</summary>
    Standard = 0,

    /// <summary>[S-6161] The sky's glyph large, the temperature beside it.</summary>
    LargeIcon = 1,

    /// <summary>[S-6162] The temperature alone.</summary>
    Minimal = 2,
}

/// <summary>[S-11100] The reading right now, from open-meteo's <c>current</c> block: the sky, the temperature, the condition.</summary>
public sealed class WeatherNowConfig : WeatherConfig, IStyled, IContentAligned, IInterests, Themia.Sdk.Bases.IItemBase
{
    /// <summary>[S-18645] The item base Standard's item is drawn in; the readout styles draw a face of their own.</summary>
    public Themia.Sdk.Bases.ItemBase Base { get; set; }

    bool Themia.Sdk.Bases.IItemBase.OffersBase => Style == WeatherNowStyle.Standard;

    [JsonIgnore]
    public override bool ReadsWeather => true;

    /// <summary>[S-2608] What the background sync keeps fresh for it.</summary>
    public void AddInterests(InterestsBuilder interests)
    {
        if (WeatherInterests.For(this, interests.Unit, UpdateCadence.Interval(interests.Refresh, HostCadences.Weather)) is { } wants)
        {
            interests.Of<WeatherInterest>().Add(wants);
        }
    }

    private static readonly StyleOption[] NowStyles =
    [
        StyleOption.Of(WeatherNowStyle.Standard, WeatherNowStr.Styles_WeatherNow_Standard.Local(), 0xE753),
        StyleOption.Of(WeatherNowStyle.LargeIcon, WeatherNowStr.Styles_WeatherNow_LargeIcon.Local(), 0xE706),
        StyleOption.Of(WeatherNowStyle.Minimal, WeatherNowStr.Styles_WeatherNow_Minimal.Local(), 0xE738),
    ];


    /// <summary>
    /// [S-6581] Its one block aligns; where it sits when nothing was chosen: centred in every style ([S-16454]; docs/WIDGET-
    /// RULES.md, owner 2026-11-20: "Centred is fine", the leftover shared alike on both sides; Standard stood from the start,
    /// 253 DIP left over at its end at 350 × 70). Left and Right stay the person's choice.
    /// </summary>
    ContentAlign IContentAligned.DefaultAlign => ContentAlign.Center;

    /// <summary>[S-723] Standard is an item: its parts stand where the item base puts them; the readout styles align.</summary>
    bool IContentAligned.AlignApplies => Style != WeatherNowStyle.Standard;

    /// <summary>[S-6160] The widget's look.</summary>
    public WeatherNowStyle Style { get; set; } = WeatherNowStyle.Standard;

    IReadOnlyList<StyleOption> IStyled.Styles => NowStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (WeatherNowStyle)value;
    }

    public override WidgetConfig Clone()
    {
        var copy = new WeatherNowConfig { Style = Style, Base = Base };
        CopyTo(copy);
        return copy;
    }
}
