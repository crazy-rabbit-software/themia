using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>[S-18706] The focus session's look: its one item on a base (WR-59, WR-63).</summary>
[JsonConverter(typeof(StyleJsonConverter<FocusSessionStyle>))]
public enum FocusSessionStyle
{
    /// <summary>The row item.</summary>
    Row = 0,

    /// <summary>The thin row item.</summary>
    Thin = 1,

    /// <summary>The tile.</summary>
    Tile = 2,

    /// <summary>The gauge: the session's progress.</summary>
    Gauge = 3,
}

/// <summary>[S-4420] A focus session: a length, and whether it holds Windows' do not disturb while it runs.</summary>
public sealed class FocusSessionConfig : WidgetConfig, IStyled, Themia.Sdk.Bases.IItemBase
{
    private static readonly StyleOption[] FocusStyles =
    [
        Themia.Sdk.Bases.BaseStyles.Row(FocusSessionStyle.Row),
        Themia.Sdk.Bases.BaseStyles.Thin(FocusSessionStyle.Thin),
        Themia.Sdk.Bases.BaseStyles.Tile(FocusSessionStyle.Tile),
        Themia.Sdk.Bases.BaseStyles.Gauge(FocusSessionStyle.Gauge),
    ];

    /// <summary>[S-18706] Its look: Row (the default), Thin row, Tile, Gauge.</summary>
    public FocusSessionStyle Style { get; set; } = FocusSessionStyle.Row;

    IReadOnlyList<StyleOption> IStyled.Styles => FocusStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (FocusSessionStyle)value;
    }

    /// <summary>[S-18700] The base its item stands on; null on the gauge.</summary>
    [JsonIgnore]
    public Themia.Sdk.Bases.ItemBase? OnBase => Style switch
    {
        FocusSessionStyle.Thin => Themia.Sdk.Bases.ItemBase.Thin,
        FocusSessionStyle.Tile => Themia.Sdk.Bases.ItemBase.Tile,
        FocusSessionStyle.Gauge => null,
        _ => Themia.Sdk.Bases.ItemBase.Row,
    };

    Themia.Sdk.Bases.ItemBase Themia.Sdk.Bases.IItemBase.Base
    {
        get => OnBase ?? Themia.Sdk.Bases.ItemBase.Row;
        set => Style = value switch
        {
            Themia.Sdk.Bases.ItemBase.Thin => FocusSessionStyle.Thin,
            Themia.Sdk.Bases.ItemBase.Tile => FocusSessionStyle.Tile,
            _ => FocusSessionStyle.Row,
        };
    }

    // [S-18686] Its base is its Style picker: no base line beside it.
    bool Themia.Sdk.Bases.IItemBase.OffersBase => false;

    Themia.Sdk.Kit.ReadoutText? Themia.Sdk.Bases.ITileValue.TileWidest(Locale locale) => FocusSessionLayout.Worst(this);

    /// <summary>[S-4421] How long a session started here runs, in minutes (Windows' own default is 30).</summary>
    public int Minutes { get; set; } = FocusSessionRules.DefaultMinutes;

    /// <summary>[S-4423] Turn on Windows' do not disturb while the session runs, as Windows' Focus does.</summary>
    public bool DoNotDisturb { get; set; } = true;

    public override WidgetConfig Clone() => new FocusSessionConfig { Style = Style, Minutes = Minutes, DoNotDisturb = DoNotDisturb };

    /// <summary>A hand-edited length outside the range is pulled back into it, and said so.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var repairs = new List<string>();
        var clamped = FocusSessionRules.ClampMinutes(Minutes);
        if (clamped != Minutes)
        {
            repairs.Add($"focus session length {Minutes} min was outside {FocusSessionRules.MinMinutes}..{FocusSessionRules.MaxMinutes}; now {clamped}");
            Minutes = clamped;
        }

        return repairs;
    }
}
