using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Parts;
using Themia.Widget.Clipboard;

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
public sealed class ClipboardConfig : WidgetConfig, IKeepsClipboardHistory, Themia.Sdk.Kit.IKitLocalConfig, Themia.Sdk.Kit.IKitRows, Themia.Sdk.Items.IListDensity, IHasParts<ClipboardPart>
{
    /// <summary>[S-11405] A new clipboard list's rows: the compact lists' seven (WR-19).</summary>
    public const int DefaultRows = 7;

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
        get => Themia.Sdk.Items.ItemDensities.Lines(Density);
        set => Density = Themia.Sdk.Items.ItemDensities.WithLines(Density, value);
    }

    bool Themia.Sdk.Kit.IKitRows.OffersLines => false;

    /// <summary>[S-11405] The rows as drawn, in their density.</summary>
    [JsonIgnore]
    public Themia.Sdk.Kit.KitRowsChoice RowsShown => Themia.Sdk.Kit.KitRowsChoice.Of(Rows, Density);

    public override IReadOnlyList<string> Repair()
    {
        var notes = new List<string>(PartRules.Repair<ClipboardPart, ClipboardParts>(this, "clipboard"));
        if (Rows == Themia.Sdk.Kit.KitSizing.ClampRows(Rows) && Enum.IsDefined(Density))
        {
            return notes;
        }

        (Rows, Density) = (Themia.Sdk.Kit.KitSizing.ClampRows(Rows), Enum.IsDefined(Density) ? Density : Themia.Sdk.Items.ItemDensity.Compact);
        notes.Add("clipboard: rows or density out of range");
        return notes;
    }

    /// <summary>[S-1441] The marker and how much it is always; when it was copied as its part says ([S-19000]).</summary>
    [JsonIgnore]
    public Themia.Sdk.Kit.KitShow Shows => Themia.Sdk.Kit.KitShow.Lead | Themia.Sdk.Kit.KitShow.Subtitle | (PartRules.Shows(this, ClipboardPart.Timestamp) ? Themia.Sdk.Kit.KitShow.When : Themia.Sdk.Kit.KitShow.None);

    /// <summary>[S-1440] How many entries to keep, 1 to 200 (default 50, as the original).</summary>
    public int Capacity { get; set; } = ClipboardHistory.DefaultCapacity;

    /// <summary>[S-19000] The parts left out.</summary>
    [JsonConverter(typeof(PartsJsonConverter<ClipboardPart>))]
    public List<ClipboardPart> HiddenParts { get; set; } = [];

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
        HiddenParts = [.. HiddenParts ?? []],
        Rows = Rows,
        Density = Density,
    };
}

/// <summary>[S-19000] A part of the clipboard's entries that can be left out.</summary>
public enum ClipboardPart
{
    /// <summary>How long ago each entry was copied.</summary>
    Timestamp = 0,
}

/// <summary>[S-19001] The clipboard's part table: when an entry was copied is a detail.</summary>
public sealed class ClipboardParts : IPartTable<ClipboardPart>
{
    private ClipboardParts()
    {
    }

    public static PartGroup Group(ClipboardPart part) => part switch
    {
        ClipboardPart.Timestamp => PartGroup.Details,
    };

    public static string Name(ClipboardPart part) => part switch
    {
        ClipboardPart.Timestamp => ClipboardStr.WidgetsA_Clipboard_Settings_Timestamp_Label.Text(),
    };
}
