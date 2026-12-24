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
public sealed class ClipboardConfig : WidgetConfig, IKeepsClipboardHistory, Themia.Sdk.Kit.IKitLocalConfig, Themia.Sdk.Kit.IKitRows, Themia.Sdk.Items.IListLayout, Themia.Sdk.Items.IListDensity, IHasParts<ClipboardPart>, IHeaded
{
    /// <summary>[S-20010] The entries a new card stands, the compact lists' seven (WR-19); its size alone decides how many are seen (root [S-19929]).</summary>
    public const int NaturalItems = 7;

    int Themia.Sdk.Kit.IKitRows.Rows => NaturalItems;

    /// <summary>[S-20160] [S-20290] What its head remembers: where it stands, whether and how it rolls up.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>
    /// [S-11405] [S-22105] The entries' density: Compact (the text on one line, the time) by default, or Regular (up to two lines
    /// of the text). A stored Dense draws Compact.
    /// </summary>
    public Themia.Sdk.Items.ItemDensity Density { get; set; } = Themia.Sdk.Items.ItemDensity.Compact;

    /// <summary>[S-22105] One line of a text or two: a size between them would add no line of it.</summary>
    IReadOnlyList<Themia.Sdk.Items.ItemDensity> Themia.Sdk.Items.IListDensity.Densities => [Themia.Sdk.Items.ItemDensity.Compact, Themia.Sdk.Items.ItemDensity.Regular];

    /// <summary>[S-17330] The lines follow the density: no Lines line, none shared.</summary>
    int Themia.Sdk.Kit.IKitRows.Lines
    {
        get => Themia.Sdk.Items.ItemDensities.Lines(Density);
        set => Density = Themia.Sdk.Items.ItemDensities.WithLines(Density, value);
    }

    bool Themia.Sdk.Kit.IKitRows.OffersLines => false;

    /// <summary>[S-11405] The rows as drawn, in their density.</summary>
    [JsonIgnore]
    public Themia.Sdk.Kit.KitRowsChoice RowsShown => Themia.Sdk.Kit.KitRowsChoice.Of(NaturalItems, Themia.Sdk.Items.ItemDensities.Drawn(this));

    public override IReadOnlyList<string> Repair()
    {
        var notes = new List<string>(PartRules.Repair<ClipboardPart, ClipboardParts>(this, "clipboard"));
        notes.AddRange(Themia.Sdk.Items.ListLayouts.Repair(this, "clipboard", Themia.Sdk.Items.ItemDensity.Compact));
        return notes;
    }

    /// <summary>[S-22106] A colour's swatch always; when it was copied as its part says ([S-19000]).</summary>
    [JsonIgnore]
    public Themia.Sdk.Kit.KitShow Shows => Themia.Sdk.Kit.KitShow.Lead | (PartRules.Shows(this, ClipboardPart.Timestamp) ? Themia.Sdk.Kit.KitShow.When : Themia.Sdk.Kit.KitShow.None);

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
        Density = Density,
        Head = Head.Clone(),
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
