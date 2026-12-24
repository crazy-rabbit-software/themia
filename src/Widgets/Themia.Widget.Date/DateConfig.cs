using System.Text.Json.Serialization;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Widget.Date;

namespace Themia.Core.Model;

/// <summary>
/// [S-10801] The date widget's styles. The first is the default; an unknown stored name is repaired to it ([S-6004]), a retired one
/// to its successor (<see cref="RetiredDateStyles"/>).
/// </summary>
[JsonConverter(typeof(StyleJsonConverter<DateWidgetStyle, RetiredDateStyles>))]
public enum DateWidgetStyle
{
    /// <summary>The weekday over the date in words.</summary>
    Written = 0,

    /// <summary>A calendar page: the day of the month, large, with its weekday and month.</summary>
    Page = 1,

    /// <summary>"17.11.2026", "11/17/2026": the language's numeric date.</summary>
    Numbers = 2,
}

/// <summary>[S-21479] The date's styles that went: Written says the same long or short, on one line or several, as its card holds it.</summary>
public sealed class RetiredDateStyles : IRetiredStyles<DateWidgetStyle>
{
    private RetiredDateStyles()
    {
    }

    public static IReadOnlyDictionary<string, DateWidgetStyle> Retired { get; } = new Dictionary<string, DateWidgetStyle>(StringComparer.OrdinalIgnoreCase)
    {
        ["long"] = DateWidgetStyle.Written,
        ["short"] = DateWidgetStyle.Written,
        ["thin"] = DateWidgetStyle.Written,
        ["row"] = DateWidgetStyle.Written,
        ["tile"] = DateWidgetStyle.Written,
        ["numeric"] = DateWidgetStyle.Numbers,
    };
}

/// <summary>
/// [S-10800] What one date widget remembers: its style. How big it is is the card's (no Size, [S-2449] retired).
/// Every property is stored; copied in <see cref="Clone"/>.
/// </summary>
public sealed class DateConfig : WidgetConfig, IStyled, IContentAligned
{
    private static readonly StyleOption[] DateStyles =
    [
        StyleOption.Of(DateWidgetStyle.Written, DateStr.Styles_Date_Written.Local(), 0xE8BF),
        StyleOption.Of(DateWidgetStyle.Page, DateStr.Styles_Date_Page.Local(), 0xE8D1),
        StyleOption.Of(DateWidgetStyle.Numbers, DateStr.Styles_Date_Numeric.Local(), 0xE8EF),
    ];

    /// <summary>[S-10801] The look.</summary>
    public DateWidgetStyle Style { get; set; } = DateWidgetStyle.Written;

    IReadOnlyList<StyleOption> IStyled.Styles => DateStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (DateWidgetStyle)value;
    }

    /// <summary>[S-6581] Its block aligns: when nothing was chosen, words read from the left and a page or figures stand in the middle.</summary>
    ContentAlign IContentAligned.DefaultAlign => Style == DateWidgetStyle.Written ? ContentAlign.Left : ContentAlign.Center;

    public override WidgetConfig Clone() => new DateConfig { Style = Style };
}
