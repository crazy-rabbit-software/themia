using System.Text.Json.Serialization;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.Parts;

namespace Themia.Widget.ScreenTimeApps;

/// <summary>
/// [S-7400] [S-3350] [S-11510] The screen-time apps widget: the period, the rows a new card stands and what each app's item
/// says. Like every screen-time config it holds no usage and no hidden apps: the history and the preferences every
/// screen-time widget shares live in their own file on this machine ([S-459], [S-3322]). Every property is stored; copy each
/// in <see cref="Clone"/>.
/// </summary>
public sealed class ScreenTimeAppsConfig : WidgetConfig, IScreenTimePeriod, IKitRows, IHasParts<ScreenTimeAppsPart>
{
    /// <summary>[S-11510] A new list's rows.</summary>
    public const int DefaultRows = 5;

    /// <summary>[S-3321] Day, Week (a new one's) or Month.</summary>
    public ScreenTimePeriod Period { get; set; } = ScreenTimePeriod.Week;

    /// <summary>[S-11510] The items a new card stands (1..20, its natural height): the busiest apps, the last one Other when apps are left over.</summary>
    public int Rows { get; set; } = DefaultRows;

    /// <summary>[S-19000] [S-7401] The parts left out; a new card leaves out Percent.</summary>
    [JsonConverter(typeof(PartsJsonConverter<ScreenTimeAppsPart>))]
    public List<ScreenTimeAppsPart> HiddenParts { get; set; } = PartRules.Initial<ScreenTimeAppsPart, ScreenTimeAppsParts>();

    /// <summary>[S-3356] [S-19002] The daily average only over a window (a day's average is its time).</summary>
    bool IHasParts<ScreenTimeAppsPart>.Offers(ScreenTimeAppsPart part)
        => part != ScreenTimeAppsPart.Average || ScreenTimeRules.ClampPeriod(Period) != ScreenTimePeriod.Day;

    /// <summary>[S-3350] An app's item has one face on the row base: no lines to choose.</summary>
    [JsonIgnore]
    bool IKitRows.OffersLines => false;

    [JsonIgnore]
    public int Lines
    {
        get => 1;
        set
        {
            // ignore: an app's item is the row item; the page offers no lines.
        }
    }

    public override WidgetConfig Clone() => new ScreenTimeAppsConfig
    {
        Period = Period,
        Rows = Rows,
        HiddenParts = [.. HiddenParts ?? []],
    };

    public override IReadOnlyList<string> Repair()
    {
        var repairs = new List<string>();
        repairs.AddRange(PartRules.Repair<ScreenTimeAppsPart, ScreenTimeAppsParts>(this, "screen-time apps"));
        if (Rows != KitSizing.ClampRows(Rows))
        {
            repairs.Add($"screen-time apps rows {Rows} are out of range; clamped to {KitSizing.ClampRows(Rows)}");
            Rows = KitSizing.ClampRows(Rows);
        }

        return repairs;
    }
}

/// <summary>[S-19000] [S-7401] A figure of an app's item that can be left out.</summary>
public enum ScreenTimeAppsPart
{
    /// <summary>[S-453] In a window, each app's average per day under its name.</summary>
    Average = 0,

    /// <summary>[S-453] Each app's share of the shown total under its name; left out on a new card.</summary>
    Percent = 1,
}

/// <summary>[S-19001] [S-7401] The app list's part table: each app's figures are details.</summary>
public sealed class ScreenTimeAppsParts : IPartTable<ScreenTimeAppsPart>
{
    private ScreenTimeAppsParts()
    {
    }

    public static PartGroup Group(ScreenTimeAppsPart part) => part switch
    {
        ScreenTimeAppsPart.Average => PartGroup.Details,
        ScreenTimeAppsPart.Percent => PartGroup.Details,
    };

    public static string Name(ScreenTimeAppsPart part) => part switch
    {
        ScreenTimeAppsPart.Average => ScreenTimeAppsStr.Screentime_Metric_Average.Text(),
        ScreenTimeAppsPart.Percent => ScreenTimeAppsStr.Screentime_Metric_Percent.Text(),
    };

    public static bool StartsHidden(ScreenTimeAppsPart part) => part is ScreenTimeAppsPart.Percent;
}
