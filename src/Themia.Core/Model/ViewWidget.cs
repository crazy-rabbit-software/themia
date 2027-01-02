using System.Text.Json.Serialization;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>
/// [S-19600] What a view's arrangement and every one scaled from it share of one widget: its id, its config ([S-13]) and its own look (background,
/// item fill, text colour, its own colours, scale, alignment). A layout places it through a <see cref="WidgetInstance"/>, which holds the
/// box alone and forwards the rest here, so a config or look written through any placement is the widget's.
/// </summary>
public sealed class ViewWidget
{
    public required string Id { get; set; }

    /// <summary>[S-6908] Which widget this is: its config's id ([S-6903]).</summary>
    [JsonIgnore]
    public WidgetId Kind => Config.Kind;

    /// <summary>[S-6562] The widget's own background ([S-6560]); see <see cref="WidgetInstance.Background"/>.</summary>
    public FillChoice Background { get; set; } = new();

    /// <summary>[S-6590] The widget's own background image, or null; see <see cref="WidgetInstance.BackgroundImage"/>.</summary>
    public string? BackgroundImage { get; set; }

    /// <summary>[S-24839] How much of <see cref="BackgroundImage"/> shows; see <see cref="WidgetInstance.BackgroundImageOpacity"/>.</summary>
    public double BackgroundImageOpacity { get; set; } = 1.0;

    /// <summary>[S-6512] The widget's own item background; see <see cref="WidgetInstance.ItemBackground"/>.</summary>
    public FillChoice ItemBackground { get; set; } = new();

    /// <summary>[S-6540] The widget's own item text colours, or none; see <see cref="WidgetInstance.ItemTextColours"/>.</summary>
    public ColourPair ItemTextColours { get; set; } = ColourPair.None;

    /// <summary>[S-25016] The tone the widget's file icons are drawn in; see <see cref="WidgetInstance.IconTint"/>.</summary>
    [JsonIgnore]
    public FillChoice IconTint { get; set; } = new();

    /// <summary>[S-25016] <see cref="IconTint"/> as the file has it: not written while it follows the app.</summary>
    [JsonInclude]
    [JsonPropertyName("iconTint")]
    internal FillChoice? StoredIconTint { get => IconTint.Kind == FillKind.Default ? null : IconTint; set => IconTint = value ?? new FillChoice(); }

    /// <summary>[S-25020] Whether it stays whole where the others fade unused; see <see cref="WidgetInstance.NeverFades"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool NeverFades { get; set; }

    /// <summary>[S-25025] The font of its title bar's title, as the app's is named (<see cref="DesignState.FontFamily"/>); empty: the one its card is in.</summary>
    [JsonIgnore]
    public string TitleFont { get; set; } = string.Empty;

    /// <summary>[S-25025] <see cref="TitleFont"/> as the file has it: not written while it is the card's.</summary>
    [JsonInclude]
    [JsonPropertyName("titleFont")]
    internal string? StoredTitleFont { get => TitleFont.Length == 0 ? null : TitleFont; set => TitleFont = value?.Trim() ?? string.Empty; }

    /// <summary>[S-25026] The colour of that title, or none for the theme's.</summary>
    [JsonIgnore]
    public ColourPair TitleColours { get; set; } = ColourPair.None;

    /// <summary>[S-25026] <see cref="TitleColours"/> as the file has it: not written while it is the theme's.</summary>
    [JsonInclude]
    [JsonPropertyName("titleColours")]
    internal ColourPair? StoredTitleColours { get => TitleColours.IsSet ? TitleColours : null; set => TitleColours = value ?? ColourPair.None; }

    /// <summary>[S-25027] The title bar shows its buttons only while the widget is used.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool TitleButtonsOnHover { get; set; }

    /// <summary>[S-24916] The colours the widget was given of its own; see <see cref="WidgetInstance.Colours"/>.</summary>
    [JsonIgnore]
    public WidgetColours Colours { get; set; } = WidgetColours.None;

    /// <summary>[S-24916] <see cref="Colours"/> as the file has it: not written while none is set.</summary>
    [JsonInclude]
    [JsonPropertyName("colours")]
    internal WidgetColours? StoredColours { get => Colours.IsSet ? Colours : null; set => Colours = value ?? WidgetColours.None; }

    /// <summary>[S-6530] The widget's own content scale; see <see cref="WidgetInstance.Scale"/>.</summary>
    public double Scale { get; set; } = 1.0;

    /// <summary>[S-6580] Where the widget's content sits across its card, or null; see <see cref="WidgetInstance.Align"/>.</summary>
    public ContentAlign? Align { get; set; }

    /// <summary>Never null after a successful load; a missing or mismatched config is repaired to the kind's default.</summary>
    public required WidgetConfig Config { get; set; }

    /// <summary>
    /// [S-886] Take <paramref name="source"/>'s own look: every stored property but its id and its config. The look half
    /// of <see cref="WidgetInstance.CopyArrangementFrom"/>; a guard test fails on a stored property it leaves out.
    /// </summary>
    public void CopyLookFrom(ViewWidget source)
    {
        ArgumentNullException.ThrowIfNull(source);

        Background = source.Background.Clone();
        BackgroundImage = source.BackgroundImage;
        BackgroundImageOpacity = source.BackgroundImageOpacity;
        ItemBackground = source.ItemBackground.Clone();
        ItemTextColours = source.ItemTextColours;
        IconTint = source.IconTint.Clone();
        NeverFades = source.NeverFades;
        TitleFont = source.TitleFont;
        TitleColours = source.TitleColours;
        TitleButtonsOnHover = source.TitleButtonsOnHover;
        Colours = source.Colours;
        Scale = source.Scale;
        Align = source.Align;
    }

    /// <summary>[S-15660] Whether the two have the same own look: every property <see cref="CopyLookFrom"/> copies is equal.</summary>
    public bool SameLook(ViewWidget other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return Background.SameAs(other.Background)
            && string.Equals(BackgroundImage, other.BackgroundImage, StringComparison.Ordinal)
            && BackgroundImageOpacity.Equals(other.BackgroundImageOpacity)
            && ItemBackground.SameAs(other.ItemBackground)
            && ItemTextColours.SameAs(other.ItemTextColours)
            && IconTint.SameAs(other.IconTint)
            && NeverFades == other.NeverFades
            && string.Equals(TitleFont, other.TitleFont, StringComparison.OrdinalIgnoreCase)
            && TitleColours.SameAs(other.TitleColours)
            && TitleButtonsOnHover == other.TitleButtonsOnHover
            && Colours.SameAs(other.Colours)
            && Scale.Equals(other.Scale)
            && Align == other.Align;
    }

    /// <summary>A copy under a new id, its config copied too and its look taken: a paste, a duplicate.</summary>
    public ViewWidget Clone()
    {
        var copy = new ViewWidget { Id = Guid.NewGuid().ToString("n"), Config = Config.Clone() };
        copy.CopyLookFrom(this);
        return copy;
    }
}
