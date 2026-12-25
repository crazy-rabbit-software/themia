using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Facts;

/// <summary>
/// [S-21968] The one table of levels: every judgement a one-fact card makes, its word and where the word begins, and the colour past a level.
/// A kind that is not here has no level, so it says no such word. A level is taken from the number as the card writes it, so the figure and
/// the word never disagree. The rules other widgets have are asked, not repeated; the numbers that stand here have their reason beside them.
/// Null: nothing to say. Pure.
/// </summary>
public static class FactLevels
{
    /// <summary>Processors throttle at about 95 to 105 °C.</summary>
    public const double CpuWarm = 85, CpuHot = 95;

    /// <summary>Just under the usual throttle points, where the adapter names none of its own.</summary>
    public const double GpuWarm = 80, GpuHot = 90;

    /// <summary>45 °C is the usual charging limit of Li-ion cells.</summary>
    public const double BatteryWarm = 45, BatteryHot = 55;

    /// <summary>80 % of its first capacity is the usual rated end of a cell's life.</summary>
    public const int HealthWorn = 80, HealthPoor = 60;

    /// <summary>The WHO's guides of 2021, in µg/m³: PM2.5 and PM10 over a day, ozone over 8 hours.</summary>
    public const double Pm25Guide = 15, Pm10Guide = 45, OzoneGuide = 100;

    /// <summary>The share of lost pings that is critical.</summary>
    private const double LossCritical = 0.05;

    /// <summary>Memory in use of what there is (the PC's, the limit it may commit, a graphics card's own).</summary>
    public static FactLevel? Memory(Locale locale, double used) => Full(locale, MeterPressures.For(PressureScale.Usage, used), Str.Facts_Level_Tight);

    /// <summary>A drive's used share.</summary>
    public static FactLevel? Drive(Locale locale, DriveEntry drive) => Full(locale, DriveRules.Pressure(drive), Str.Facts_Level_FillingUp);

    private static FactLevel? Full(Locale locale, MeterPressure pressure, Str elevated) => pressure switch
    {
        MeterPressure.Critical => Say(locale, Str.Facts_Level_NearlyFull, ColourRole.Critical),
        MeterPressure.Elevated => Say(locale, elevated, ColourRole.Caution),
        _ => null,
    };

    /// <summary>A battery's charge while it runs the PC, as the battery meter's critical end.</summary>
    public static FactLevel? Charge(Locale locale, double charge, bool onBattery)
        => onBattery && MeterPressures.For(PressureScale.Charge, charge) == MeterPressure.Critical ? Say(locale, Str.Facts_Level_Low, ColourRole.Critical) : null;

    /// <summary>What a battery still holds of what it held when new.</summary>
    public static FactLevel Health(Locale locale, double share) => Among(locale, [Str.Facts_Level_Good, Str.Facts_Level_Worn, Str.Facts_Level_Poor], (MeterPressures.AsRead(share) * 100) switch
    {
        >= HealthWorn => Say(locale, Str.Facts_Level_Good),
        >= HealthPoor => Say(locale, Str.Facts_Level_Worn, ColourRole.Caution),
        _ => Say(locale, Str.Facts_Level_Poor, ColourRole.Critical),
    });

    public static FactLevel CpuTemperature(Locale locale, double celsius) => Heat(locale, celsius, CpuWarm, CpuHot);

    /// <summary>A graphics card's temperature by its own warning and limit, where it states them.</summary>
    public static FactLevel GpuTemperature(Locale locale, double celsius, double? warm = null, double? hot = null) => Heat(locale, celsius, warm ?? GpuWarm, hot ?? GpuHot);

    public static FactLevel BatteryTemperature(Locale locale, double celsius) => Heat(locale, celsius, BatteryWarm, BatteryHot);

    private static FactLevel Heat(Locale locale, double celsius, double warm, double hot)
    {
        var read = Math.Round(celsius, MidpointRounding.AwayFromZero);
        return Among(locale, [Str.Facts_Level_Normal, Str.Facts_Level_Warm, Str.Facts_Level_Hot], read >= hot ? Say(locale, Str.Facts_Level_Hot, ColourRole.Critical)
            : read >= warm ? Say(locale, Str.Facts_Level_Warm, ColourRole.Caution)
            : Say(locale, Str.Facts_Level_Normal));
    }

    /// <summary>A processor's speed against its base: at it within 3 %. A base not known says nothing.</summary>
    public static FactLevel? Speed(Locale locale, double megahertz, double @base)
        => !(@base > 0) || !double.IsFinite(megahertz) ? null
            : Among(locale, [Str.Facts_Level_Boosting, Str.Facts_Level_BelowBase, Str.Facts_Level_AtBase],
                Say(locale, megahertz > @base * 1.03 ? Str.Facts_Level_Boosting : megahertz < @base * 0.97 ? Str.Facts_Level_BelowBase : Str.Facts_Level_AtBase));

    /// <summary>A mean answer time, as the ping meter's words.</summary>
    public static FactLevel Latency(Locale locale, double milliseconds) => Among(locale, [Str.Facts_Level_Quick, Str.Facts_Level_Fine, Str.Facts_Level_Slow, Str.Facts_Level_VerySlow],
        Math.Round(milliseconds, MidpointRounding.AwayFromZero) switch
    {
        <= 30 => Say(locale, Str.Facts_Level_Quick),
        <= 80 => Say(locale, Str.Facts_Level_Fine),
        <= 150 => Say(locale, Str.Facts_Level_Slow),
        _ => Say(locale, Str.Facts_Level_VerySlow),
    });

    /// <summary>How much the answers vary: calls stay clean to about 30 ms.</summary>
    public static FactLevel Jitter(Locale locale, double milliseconds) => Among(locale, [Str.Facts_Level_Steady, Str.Facts_Level_Uneven, Str.Facts_Level_Unsteady],
        Math.Round(milliseconds, MidpointRounding.AwayFromZero) switch
    {
        < 10 => Say(locale, Str.Facts_Level_Steady),
        < 30 => Say(locale, Str.Facts_Level_Uneven),
        _ => Say(locale, Str.Facts_Level_Unsteady),
    });

    /// <summary>Lost pings of those sent.</summary>
    public static FactLevel? Loss(Locale locale, int lost, int sent)
        => lost <= 0 || sent <= 0 ? null
            : new FactLevel(Strings.Format(locale, Str.Facts_Level_Lost, ("count", LocaleFormat.Integer(locale, lost))), lost >= sent * LossCritical ? ColourRole.Critical : ColourRole.Caution);

    /// <summary>The five steps of the UV index, for a scale that shows them all.</summary>
    public static IReadOnlyList<string> UvWords(Locale locale) => [.. Enum.GetValues<UvLevel>().Select(l => Strings.Get(locale, UvWord(l)))];

    /// <summary>The UV index; the level is the whole number's the card writes.</summary>
    public static FactLevel Uv(Locale locale, double index)
    {
        var level = UvStep(index);
        return Say(locale, UvWord(level), Colour(AirQualityRules.Tone(level))) with { Held = [.. UvWords(locale).Select(w => new FactWords(w))] };
    }

    /// <summary>[S-22958] A level's word and what comes ("Low, up to 2 at 1 PM"), the word alone where that has no room.</summary>
    public static FactWords With(FactWords level, FactWords? more)
    {
        ArgumentNullException.ThrowIfNull(level);
        if (more is null)
        {
            return level;
        }

        static IReadOnlyList<string> Both(FactWords first, FactWords second) => [.. second.Ways.Select(way => Str.Facts_With.Format(("fact", first.Ways[0]), ("more", way))), .. first.Ways];
        var levels = level.Held.Append(level).ToList();
        var coming = more.Held.Append(more).ToList();
        return new FactWords([.. Both(level, more)]) { Held = [.. levels.SelectMany(l => coming.Select(c => new FactWords([.. Both(l, c)])))] };
    }

    /// <summary>Which of <see cref="UvWords"/> it is.</summary>
    public static UvLevel UvStep(double index) => AirQualityRules.Uv(Math.Round(index, MidpointRounding.AwayFromZero));

    private static Str UvWord(UvLevel level) => level switch
    {
        UvLevel.Low => Str.Facts_Level_Uv_Low,
        UvLevel.Moderate => Str.Facts_Level_Uv_Moderate,
        UvLevel.High => Str.Facts_Level_Uv_High,
        UvLevel.VeryHigh => Str.Facts_Level_Uv_VeryHigh,
        _ => Str.Facts_Level_Uv_Extreme,
    };

    /// <summary>The six bands of <paramref name="scale"/>, for a scale that shows them all.</summary>
    public static IReadOnlyList<string> AirWords(Locale locale, AirQualityScale scale) => [.. Enum.GetValues<AirBand>().Select(b => Strings.Get(locale, AirWord(scale, b)))];

    /// <summary>The air quality index on <paramref name="scale"/>.</summary>
    public static FactLevel Air(Locale locale, AirQualityScale scale, double index)
    {
        var band = AirQualityRules.Band(scale, Math.Round(index, MidpointRounding.AwayFromZero));
        return Say(locale, AirWord(scale, band), Colour(AirQualityRules.Tone(band))) with
        {
            Short = AirShort(locale, scale, band),
            Held = [.. Enum.GetValues<AirBand>().Select(b => new FactWords(Strings.Get(locale, AirWord(scale, b)), AirShort(locale, scale, b) ?? string.Empty))],
        };
    }

    /// <summary>A shorter word for the two longest bands of the US index; null: its word is short enough.</summary>
    public static string? AirShort(Locale locale, AirQualityScale scale, AirBand band) => (scale, band) switch
    {
        (AirQualityScale.Us, AirBand.Third) => Strings.Get(locale, Str.Facts_Level_Us_Band2Short),
        (AirQualityScale.Us, AirBand.Fifth) => Strings.Get(locale, Str.Facts_Level_Us_Band4Short),
        _ => null,
    };

    private static Str AirWord(AirQualityScale scale, AirBand band) => scale == AirQualityScale.Us
        ? band switch
        {
            AirBand.Best => Str.Facts_Level_Us_Band0,
            AirBand.Second => Str.Facts_Level_Us_Band1,
            AirBand.Third => Str.Facts_Level_Us_Band2,
            AirBand.Fourth => Str.Facts_Level_Us_Band3,
            AirBand.Fifth => Str.Facts_Level_Us_Band4,
            _ => Str.Facts_Level_Us_Band5,
        }
        : band switch
        {
            AirBand.Best => Str.Facts_Level_Eu_Band0,
            AirBand.Second => Str.Facts_Level_Eu_Band1,
            AirBand.Third => Str.Facts_Level_Eu_Band2,
            AirBand.Fourth => Str.Facts_Level_Eu_Band3,
            AirBand.Fifth => Str.Facts_Level_Eu_Band4,
            _ => Str.Facts_Level_Eu_Band5,
        };

    /// <summary>The four steps of a pollen, for a scale that shows them all.</summary>
    public static IReadOnlyList<string> PollenWords(Locale locale) => [.. Enum.GetValues<PollenLevel>().Select(l => Strings.Get(locale, PollenWord(l)))];

    /// <summary>A pollen's grains/m³ by its type; only a high one has a colour.</summary>
    public static FactLevel Pollen(Locale locale, PollenType type, double grains)
    {
        var level = AirQualityRules.Level(type, grains);
        return Say(locale, PollenWord(level), level == PollenLevel.High ? ColourRole.Caution : null) with { Held = [.. PollenWords(locale).Select(w => new FactWords(w))] };
    }

    private static Str PollenWord(PollenLevel level) => level switch
    {
        PollenLevel.High => Str.Facts_Level_Pollen_High,
        PollenLevel.Moderate => Str.Facts_Level_Pollen_Moderate,
        PollenLevel.Low => Str.Facts_Level_Pollen_Low,
        _ => Str.Facts_Level_Pollen_None,
    };

    /// <summary>A pollutant's mean over the time its guide is for, against that guide: a comparison, never a colour.</summary>
    public static FactLevel Guide(Locale locale, double mean, double guide)
        => new(Strings.Format(locale, mean > guide ? Str.Facts_Level_OverGuide : Str.Facts_Level_UnderGuide, ("limit", LocaleFormat.Number(locale, guide, 0))));

    /// <summary>A wind in km/h, on Beaufort's scale.</summary>
    public static FactLevel Wind(Locale locale, double speed) => Among(locale, [Str.Facts_Level_Wind_Calm, Str.Facts_Level_Wind_Light, Str.Facts_Level_Wind_Moderate, Str.Facts_Level_Wind_Fresh, Str.Facts_Level_Wind_Strong, Str.Facts_Level_Wind_Gale, Str.Facts_Level_Wind_Storm],
        Math.Round(speed, MidpointRounding.AwayFromZero) switch
    {
        < 2 => Say(locale, Str.Facts_Level_Wind_Calm),
        < 20 => Say(locale, Str.Facts_Level_Wind_Light),
        < 29 => Say(locale, Str.Facts_Level_Wind_Moderate),
        < 39 => Say(locale, Str.Facts_Level_Wind_Fresh),
        < 62 => Say(locale, Str.Facts_Level_Wind_Strong),
        < 89 => Say(locale, Str.Facts_Level_Wind_Gale, ColourRole.Caution),
        _ => Say(locale, Str.Facts_Level_Wind_Storm, ColourRole.Critical),
    });

    /// <summary>Rain that falls, by the rain's own steps; null: none falls.</summary>
    public static FactLevel? Rain(Locale locale, RainIntensity intensity) => intensity switch
    {
        RainIntensity.Light => Say(locale, Str.Facts_Level_Rain_Light),
        RainIntensity.Moderate => Say(locale, Str.Facts_Level_Rain_Moderate),
        RainIntensity.Heavy => Say(locale, Str.Facts_Level_Rain_Heavy),
        _ => null,
    };

    /// <summary>Where the air's pressure goes: what it changed by in 3 hours, in hPa. A direction, not a judgement.</summary>
    public static FactLevel Pressure(Locale locale, double change)
        => Among(locale, [Str.Facts_Level_Falling, Str.Facts_Level_Rising, Str.Facts_Level_Steady],
            Say(locale, change <= -1 ? Str.Facts_Level_Falling : change >= 1 ? Str.Facts_Level_Rising : Str.Facts_Level_Steady));

    private static ColourRole? Colour(AirTone tone) => tone switch
    {
        AirTone.Caution => ColourRole.Caution,
        AirTone.Critical => ColourRole.Critical,
        _ => null,
    };

    /// <summary>[S-21976] <paramref name="level"/> with the room of every word its reading can get.</summary>
    private static FactLevel Among(Locale locale, IReadOnlyList<Str> words, FactLevel level) => level with { Held = [.. words.Select(w => new FactWords(Strings.Get(locale, w)))] };

    private static FactLevel Say(Locale locale, Str word, ColourRole? colour = null) => new(Strings.Get(locale, word), colour);
}
