using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>
/// What has been copied recently.
/// <para>
/// There is deliberately <b>no persistence setting</b> here, and no field that could grow into one.
/// A clipboard history captures whatever was copied — which regularly includes a password, a
/// recovery code or a card number — so the history lives in memory for the session and is gone when
/// the app closes. Offering to write it to disk would be offering to create a credentials file, and
/// a default-off switch is still a switch somebody turns on without reading it.
/// </para>
/// <para>
/// What <i>is</i> configurable is how much is kept and how it reads, because a shorter history is
/// the one control that genuinely reduces exposure.
/// </para>
/// </summary>
public sealed class ClipboardConfig : WidgetConfig, IKeepsClipboardHistory, Themia.Sdk.Kit.IKitLocalConfig, Themia.Sdk.Kit.IKitRows, Themia.Sdk.Items.IListDensity
{
    /// <summary>[S-11405] A new clipboard list's rows.</summary>
    public const int DefaultRows = 5;

    /// <summary>[S-11405] How many entries show; the rest of what is kept scrolls inside them.</summary>
    public int Rows { get; set; } = DefaultRows;

    /// <summary>
    /// [S-11405] [S-17330] The entries' density: Compact (one line: the preview, how much it is after it, the time) by default,
    /// or Regular (the marker at 28, the preview over how much it is). It took the Lines per entry's place.
    /// </summary>
    public Themia.Sdk.Items.ItemDensity Density { get; set; } = Themia.Sdk.Items.ItemDensity.Compact;

    /// <summary>[S-17330] The lines follow the density: no Lines line, none shared.</summary>
    int Themia.Sdk.Kit.IKitRows.Lines
    {
        get => Density == Themia.Sdk.Items.ItemDensity.Regular ? 2 : 1;
        set => Density = value >= 2 ? Themia.Sdk.Items.ItemDensity.Regular : Themia.Sdk.Items.ItemDensity.Compact;
    }

    bool Themia.Sdk.Kit.IKitRows.OffersLines => false;

    /// <summary>[S-11405] The rows as drawn, in their density.</summary>
    [JsonIgnore]
    public Themia.Sdk.Kit.KitRowsChoice RowsShown => Themia.Sdk.Kit.KitRowsChoice.Of(Rows, Density);

    public override IReadOnlyList<string> Repair()
    {
        if (Rows == Themia.Sdk.Kit.KitSizing.ClampRows(Rows) && Enum.IsDefined(Density))
        {
            return [];
        }

        (Rows, Density) = (Themia.Sdk.Kit.KitSizing.ClampRows(Rows), Enum.IsDefined(Density) ? Density : Themia.Sdk.Items.ItemDensity.Compact);
        return ["clipboard: rows or density out of range"];
    }

    /// <summary>[S-1441] The marker and how much it is always; when it was copied as the timestamps switch says.</summary>
    [JsonIgnore]
    public Themia.Sdk.Kit.KitShow Shows => Themia.Sdk.Kit.KitShow.Lead | Themia.Sdk.Kit.KitShow.Subtitle | (ShowTimestamp ? Themia.Sdk.Kit.KitShow.When : Themia.Sdk.Kit.KitShow.None);

    /// <summary>[S-1440] How many entries to keep, 1 to 200 (default 50, as the original).</summary>
    public int Capacity { get; set; } = ClipboardHistory.DefaultCapacity;

    /// <summary>Show how long ago each entry was copied.</summary>
    public bool ShowTimestamp { get; set; } = true;

    [JsonIgnore]
    public int EffectiveCapacity
        => Math.Clamp(Capacity, ClipboardHistory.MinCapacity, ClipboardHistory.MaxCapacity);

    /// <summary>[S-1458] What it asks the host's history to keep.</summary>
    int IKeepsClipboardHistory.KeptEntries => EffectiveCapacity;

    /// <summary>
    /// The history is fed by a clipboard listener, not by polling, so this only keeps the relative
    /// timestamps ("4m", "2h") honest.
    /// </summary>
    [JsonIgnore]
    public TimeSpan TickInterval => TimeSpan.FromMinutes(1);

    public override WidgetConfig Clone() => new ClipboardConfig
    {
        Capacity = Capacity,
        ShowTimestamp = ShowTimestamp,
        Rows = Rows,
        Density = Density,
    };
}
