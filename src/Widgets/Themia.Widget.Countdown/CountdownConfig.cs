using System.Text.Json.Serialization;
using Themia.Core.Accounts;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Widget.Countdown;

namespace Themia.Core.Model;

/// <summary>How a countdown renders the time it has left. [C-11]</summary>
[JsonConverter(typeof(JsonStringEnumConverter<CountdownFormat>))]
public enum CountdownFormat
{
    /// <summary>Pick the coarsest unit that still says something useful.</summary>
    Auto = 0,

    /// <summary>Whole days only.</summary>
    Days = 1,

    /// <summary>Days, hours and minutes.</summary>
    DaysHoursMinutes = 2,

    /// <summary>Days, hours, minutes and seconds — the only format that needs a one-second tick.</summary>
    DaysHoursMinutesSeconds = 3,
}

/// <summary>
/// [S-6036] One countdown: a target, its name and how it reads. A widget counts to one target;
/// several countdowns are several widgets. A new widget has no target and asks to be set up.
/// </summary>
public sealed class CountdownConfig : WidgetConfig, IHeaded, ISetupRule, IShowsFormats
{
    /// <summary>[S-24370] The moment it counts to.</summary>
    WidgetFormats IShowsFormats.Formats => WidgetFormats.Clock;

    /// <summary>[S-6906] It waits for setup while this holds.</summary>
    public bool NeedsSetup(FeatureSet signedIn) => Target is null;

    /// <summary>[S-1862] Its Set up row says what it waits for.</summary>
    string? ISetupRule.SetupSentence => CountdownStr.Countdown_Setup.Text();

    /// <summary>The most a name says, in characters.</summary>
    public const int MostLabel = 60;

    /// <summary>[S-21530] What its title bar remembers (WR-172). Its title is the countdown's own name.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-24837] Its title is its own setting's.</summary>
    bool IHeaded.HasTitleLine => true;

    /// <summary>Its name ("Holiday"); empty reads "Untitled".</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>[S-6036] The instant counted to, stored in UTC; null until it is set ([S-1860]). [C-53]</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateTimeOffset? Target { get; set; }

    public CountdownFormat Format { get; set; } = CountdownFormat.Auto;

    /// <summary>
    /// [S-1448] When the target was set, so the tile can show how far along it is. The default
    /// (unset) means "unknown": no progress is drawn rather than one measured from year one.
    /// </summary>
    public DateTimeOffset Created { get; set; }

    /// <summary>[S-6036] Point the countdown at <paramref name="target"/>, set <paramref name="now"/>: its progress starts again.</summary>
    public void Retarget(DateTimeOffset target, DateTimeOffset now)
    {
        Target = target.ToUniversalTime();
        Created = now.ToUniversalTime();
    }

    public override WidgetConfig Clone() => new CountdownConfig
    {
        Head = Head.Clone(),
        Label = Label,
        Target = Target,
        Format = Format,
        Created = Created,
    };

    /// <summary>[S-6036] A hand-edited file: an unknown format reads Auto, a name is one line of at most <see cref="MostLabel"/>.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var repairs = new List<string>();

        if (!Enum.IsDefined(Format))
        {
            repairs.Add($"countdown: format {(int)Format} is not one; Auto");
            Format = CountdownFormat.Auto;
        }

        var name = (Label ?? string.Empty).ReplaceLineEndings(" ").Trim();
        name = name.Length <= MostLabel ? name : name[..MostLabel].TrimEnd();
        if (name != Label)
        {
            repairs.Add("countdown: the name was not one short line");
            Label = name;
        }

        repairs.AddRange(RollUps.Repair(this, "countdown"));
        return repairs;
    }
}
