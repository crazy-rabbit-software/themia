using Themia.App.Shell;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;

namespace Themia.Sdk.WinUI;

/// <summary>
/// [S-3724] What a colour line of the selection's page holds and what a pick in its submenu does: a
/// colour (<c>#RRGGBB</c>, or empty for the default) or a fill (<see cref="FillChoice"/>: Default,
/// Transparent or a colour at an opacity). The host draws every one as the same colour submenu,
/// the card's own Background, Item background and Item text among them ([S-3723]): Default (and a
/// fill's Transparent) with the dot, the swatches, a fill's Opacity slider ([S-3731]), Custom colour… and Pick a colour
/// from the screen. The rules are here, so a module's tests can run a pick without a window.
/// </summary>
public sealed class MenuColour
{
    /// <summary>[S-3731] A fill's Opacity slider: from 10 % (fully clear is Transparent) to 100 %, in steps of 5 %.</summary>
    public const double OpacityMin = 0.1;

    public const double OpacityMax = 1.0;

    private readonly Action<string>? _setColour;
    private readonly Action<FillChoice>? _setFill;
    private readonly Action<FillChoice?>? _previewFill;

    private MenuColour(string? hex, FillChoice? fill, bool isFill, bool allowTransparent, bool dark, ColorChoiceOptions options, Action<string>? setColour, Action<FillChoice>? setFill, Action<FillChoice?>? previewFill)
    {
        Hex = hex;
        Fill = fill;
        IsFill = isFill;
        AllowTransparent = allowTransparent;
        Dark = dark;
        Options = options;
        _setColour = setColour;
        _setFill = setFill;
        _previewFill = previewFill;
    }

    /// <summary>
    /// A colour: <paramref name="current"/> as stored (<c>#RRGGBB</c>, empty for the default, null for
    /// a selection whose colours differ). A setting that must hold a colour
    /// (<see cref="ColorChoiceOptions.DefaultLabel"/> null) but holds none shows its first swatch, as
    /// the settings' colour control does.
    /// </summary>
    public static MenuColour Of(string? current, Action<string> set, ColorChoiceOptions options)
    {
        ArgumentNullException.ThrowIfNull(set);
        ArgumentNullException.ThrowIfNull(options);

        var hex = current is null ? null : HexColor.Normalise(current);
        if (hex is { Length: 0 } && options.DefaultLabel is null && options.Presets.Count > 0)
        {
            hex = HexColor.Normalise(options.Presets[0].Hex);
        }

        return new MenuColour(hex, null, false, false, false, options, set, null, null);
    }

    /// <summary>
    /// [S-24341] A light and a dark colour as the one colour of the mode in sight (<paramref name="dark"/>): it shows that
    /// mode's, a pick sets that mode's alone, Default clears both. <paramref name="shared"/>: a colour that stands for itself in
    /// both modes (an accent, <see cref="ColourPair.Shared"/>). Null for a selection whose colours differ.
    /// </summary>
    public static MenuColour OfPair(ColourPair? current, bool dark, Action<ColourPair> set, ColorChoiceOptions options, bool shared = false)
    {
        ArgumentNullException.ThrowIfNull(set);
        return Of(
            shared ? current?.Shared(dark) : current?.In(dark),
            hex => set(hex.Length == 0 ? ColourPair.None : (current ?? ColourPair.None).With(dark, hex)),
            options);
    }

    /// <summary>
    /// A fill: <paramref name="current"/> as stored, null for a selection whose fills differ.
    /// <paramref name="preview"/> shows a fill on the widgets without storing it while the Opacity
    /// slider is dragged ([S-3731]), then null; none for a fill that shows its value only on the line.
    /// </summary>
    public static MenuColour OfFill(FillChoice? current, Action<FillChoice> set, FillChoiceOptions options, Action<FillChoice?>? preview = null)
    {
        ArgumentNullException.ThrowIfNull(set);
        ArgumentNullException.ThrowIfNull(options);

        var fill = current?.Clone();

        // ignore: what Repair reports was logged when the state loaded; here it only keeps the line total.
        _ = fill?.Repair("menu fill");
        var colour = new ColorChoiceOptions { DefaultLabel = options.DefaultLabel, DefaultColor = options.DefaultColor, Presets = options.Presets, Use = options.Use, ClearLabel = options.ClearLabel };
        return new MenuColour(null, fill, true, options.AllowTransparent, options.Dark, colour, null, set, preview) { HasOpacity = options.HasOpacity };
    }

    /// <summary>A fill (Default, Transparent, Opacity), not a plain colour.</summary>
    public bool IsFill { get; }

    /// <summary>[S-25016] The picker has the slider of the fill's opacity.</summary>
    public bool HasOpacity { get; private init; }

    /// <summary>[S-20053] A fill that offers Transparent among its choices (<see cref="FillChoiceOptions.AllowTransparent"/>).</summary>
    public bool AllowTransparent { get; }

    /// <summary>[S-24341] The mode whose colour this shows and sets; read only for a fill.</summary>
    public bool Dark { get; }

    /// <summary>A colour's value, normalised (empty: the default); null when mixed or for a fill.</summary>
    public string? Hex { get; }

    /// <summary>A fill's value; null when mixed or for a colour.</summary>
    public FillChoice? Fill { get; }

    /// <summary>What the submenu offers and how Default is painted: its label (none: a colour is required), its colour, the swatches, Custom colour.</summary>
    public ColorChoiceOptions Options { get; }

    /// <summary>The selection's values differ: the line reads as a dash and nothing holds.</summary>
    public bool Mixed => IsFill ? Fill is null : Hex is null;

    /// <summary>The swatch that holds (ringed and ticked), or empty for none.</summary>
    public string Chosen => IsFill
        ? (Fill is { Kind: FillKind.Colour } colour ? HexColor.Normalise(colour.Colours.Ground(Dark)) : string.Empty)
        : Hex ?? string.Empty;

    /// <summary>[S-24846] The colours picked from its row itself, the one that holds among them; [S-24848] those in use first.</summary>
    public IReadOnlyList<ColorPreset> Dots => ColorPresets.Dots(Options.Presets, Chosen, ColorChoice.Used(Options.Use));

    /// <summary>Default holds (the app-wide fill, or the colour that follows the theme).</summary>
    public bool DefaultHolds => IsFill ? Fill is { Kind: FillKind.Default or FillKind.Card } : Hex is { Length: 0 };

    /// <summary>A fill's Transparent holds.</summary>
    public bool TransparentHolds => Fill is { Kind: FillKind.Transparent };

    /// <summary>A fill's colour's opacity; 1 when it is not a colour (a colour picked next starts opaque).</summary>
    public double Opacity => Fill is { Kind: FillKind.Colour } colour ? colour.Opacity : 1.0;

    /// <summary>A swatch or the eyedropper: that colour (a fill keeps its opacity). The one that holds changes nothing.</summary>
    public void Choose(string hex)
    {
        var picked = HexColor.Normalise(hex);
        if (IsFill)
        {
            Store((Fill ?? FillChoice.Default()).With(Dark, picked, Opacity));
        }
        else if (picked != Hex)
        {
            _setColour!(picked);
        }
    }

    /// <summary>Default: the app-wide fill, or the colour that follows the theme. Nothing for a colour that is required.</summary>
    public void ChooseDefault()
    {
        if (IsFill)
        {
            Store(FillChoice.Default());
        }
        else if (Options.DefaultLabel is not null && Hex is not { Length: 0 })
        {
            _setColour!(string.Empty);
        }
    }

    /// <summary>A fill's Transparent, where it is offered.</summary>
    public void ChooseTransparent()
    {
        if (AllowTransparent)
        {
            Store(FillChoice.Transparent());
        }
    }

    /// <summary>What the custom colour dialog gave: the colour, and for a fill its alpha as the opacity.</summary>
    public void ChooseCustom(string hex, double alpha)
    {
        if (IsFill)
        {
            Store((Fill ?? FillChoice.Default()).With(Dark, hex, HasOpacity ? alpha : Opacity));
        }
        else
        {
            Choose(hex);
        }
    }

    private void Store(FillChoice next)
    {
        if (!next.SameAs(Fill))
        {
            _setFill!(next);
        }
    }

    /// <summary>
    /// [S-2361] This picker as drawn, its stores and its preview bound late: they are those of <paramref name="live"/>'s picker
    /// (the newest model's row of the same key), nothing where there is none.
    /// </summary>
    internal MenuColour Rebound(Func<MenuColour?> live)
    {
        ArgumentNullException.ThrowIfNull(live);
        return new MenuColour(
            Hex,
            Fill,
            IsFill,
            AllowTransparent,
            Dark,
            Options,
            _setColour is null ? null : hex => live()?._setColour?.Invoke(hex),
            _setFill is null ? null : fill => live()?._setFill?.Invoke(fill),
            _previewFill is null ? null : fill => live()?._previewFill?.Invoke(fill))
        {
            HasOpacity = HasOpacity,
        };
    }
}
