using System.Globalization;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Widget.AirQuality;

/// <summary>[S-22961] The air's index as the meters' facts: its band and the index in the title bar, where it stands among the bands under it. Pure.</summary>
public static class AirIndexFacts
{
    public static IReadOnlyList<string> Titles(Locale locale) => [AirQualityStr.Online_Air_Label.Text(locale), AirQualityStr.Online_Air_Short.Text(locale)];

    /// <param name="stale">Since when an old reading holds; null: it is a new one.</param>
    /// <param name="gauge">[S-23391] Its scale is the gauge's band, not the bar.</param>
    public static MeterFacts Of(Locale locale, AirQualityScale scale, double index, TimeOnly? stale = null, bool gauge = false)
    {
        var titles = Titles(locale);
        var read = Math.Round(index, MidpointRounding.AwayFromZero);
        var figure = LocaleFormat.Digits(locale, read.ToString(CultureInfo.InvariantCulture));
        string Word(AirBand band) => FactLevels.AirShort(locale, scale, band) ?? FactLevels.AirWords(locale, scale)[(int)band];
        var band = AirQualityRules.Band(scale, read);
        return new MeterFacts(titles[0], new MeterWord(figure, Held: "888"))
        {
            ShortTitles = [.. titles.Skip(1)],
            Role = stale is null ? ColourRole.TextPrimary : ColourRole.TextTertiary,
            Detail = new MeterWord(Word(band), Held: Enum.GetValues<AirBand>().Select(Word).MaxBy(static w => w.Length)),
            Picture = FactMeter.Point(FactSegments.Air(scale, index), (int)band, gauge),
            Stale = stale is { } at ? AnswerSay.From(locale, at) : null,
            StaleShort = stale is { } then ? LocaleFormat.Time(locale, then) : string.Empty,
            Tooltip = $"{titles[0]}: {FactLevels.AirWords(locale, scale)[(int)band]}, {figure}\n{(scale == AirQualityScale.Us ? AirQualityStr.Online_Air_Index_Us : AirQualityStr.Online_Air_Index_Eu).Text(locale)}",
        };
    }
}
