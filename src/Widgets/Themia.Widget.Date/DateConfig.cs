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

    /// <summary>The day large, its weekday and month beside it.</summary>
    BigDay = 3,

    /// <summary>The weekday, the month and the day one over the other, each as wide as the block.</summary>
    Stack = 4,

    /// <summary>A day so large that it runs off the card.</summary>
    Cropped = 5,

    /// <summary>One quiet line, the day in the accent.</summary>
    Line = 6,

    /// <summary>The day as a line round its digits.</summary>
    Outline = 7,

    /// <summary>The weekday, the day and the month as equals.</summary>
    Columns = 8,

    /// <summary>A desk calendar's page.</summary>
    DeskCalendar = 9,

    /// <summary>A tear-off block, the pages to come under today's.</summary>
    Block = 10,

    /// <summary>Split-flap leaves that turn at midnight.</summary>
    Flip = 11,

    /// <summary>Three wheels, yesterday above and tomorrow below.</summary>
    Wheels = 12,

    /// <summary>A watch's rim with the date in its window.</summary>
    Watch = 13,

    /// <summary>The day in lit dots.</summary>
    Dots = 14,

    /// <summary>A digital watch: day and month in lit bars under the week.</summary>
    Digital = 15,

    /// <summary>A round postmark.</summary>
    Stamp = 16,

    /// <summary>This week as pills.</summary>
    Week = 17,

    /// <summary>Yesterday, today and tomorrow.</summary>
    Neighbours = 18,

    /// <summary>The day large beside its month.</summary>
    Month = 19,

    /// <summary>The year's months round the day.</summary>
    YearRing = 20,

    /// <summary>Year, month and week as three rings.</summary>
    Rings = 21,
}

/// <summary>[S-21479] The date's style that went and is not the default's: the others are Written, which says the same long or short as its card holds it.</summary>
public sealed class RetiredDateStyles : IRetiredStyles<DateWidgetStyle>
{
    private RetiredDateStyles()
    {
    }

    public static IReadOnlyDictionary<string, DateWidgetStyle> Retired { get; } = new Dictionary<string, DateWidgetStyle>(StringComparer.OrdinalIgnoreCase)
    {
        ["numeric"] = DateWidgetStyle.Numbers,
    };
}

/// <summary>
/// [S-10800] What one date widget remembers: its style. How big it is is the card's (no Size, [S-2449] retired).
/// Every property is stored; copied in <see cref="Clone"/>.
/// </summary>
public sealed class DateConfig : WidgetConfig, IStyled, IContentAligned, IShowsFormats
{
    /// <summary>[S-24370] Every style numbers the week or draws its days or the month's, but these.</summary>
    WidgetFormats IShowsFormats.Formats => Style is DateWidgetStyle.BigDay or DateWidgetStyle.Stack or DateWidgetStyle.Cropped or DateWidgetStyle.Line or DateWidgetStyle.Outline
        or DateWidgetStyle.Flip or DateWidgetStyle.Dots or DateWidgetStyle.Neighbours or DateWidgetStyle.YearRing ? WidgetFormats.None : WidgetFormats.WeekStart;

    private static readonly StyleOption[] DateStyles =
    [
        StyleOption.Of(DateWidgetStyle.Written, DateStr.Styles_Date_Written.Local(), 0xE8BF),
        StyleOption.Of(DateWidgetStyle.Page, DateStr.Styles_Date_Page.Local(), 0xE8D1),
        StyleOption.Of(DateWidgetStyle.Numbers, DateStr.Styles_Date_Numeric.Local(), 0xE8EF),
        StyleOption.Of(DateWidgetStyle.BigDay, DateStr.Styles_Date_BigDay.Local(), 0xE8D2),
        StyleOption.Of(DateWidgetStyle.Stack, DateStr.Styles_Date_Stack.Local(), 0xE8E4),
        StyleOption.Of(DateWidgetStyle.Cropped, DateStr.Styles_Date_Cropped.Local(), 0xE7A8),
        StyleOption.Of(DateWidgetStyle.Line, DateStr.Styles_Date_Line.Local(), 0xE738),
        StyleOption.Of(DateWidgetStyle.Outline, DateStr.Styles_Date_Outline.Local(), 0xE76D),
        StyleOption.Of(DateWidgetStyle.Columns, DateStr.Styles_Date_Columns.Local(), 0xE89A),
        StyleOption.Of(DateWidgetStyle.DeskCalendar, DateStr.Styles_Date_DeskCalendar.Local(), 0xE787),
        StyleOption.Of(DateWidgetStyle.Block, DateStr.Styles_Date_Block.Local(), 0xE8A5),
        StyleOption.Of(DateWidgetStyle.Flip, DateStr.Styles_Date_Flip.Local(), 0xE8EE),
        StyleOption.Of(DateWidgetStyle.Wheels, DateStr.Styles_Date_Wheels.Local(), 0xE8CB),
        StyleOption.Of(DateWidgetStyle.Watch, DateStr.Styles_Date_Watch.Local(), 0xE823),
        StyleOption.Of(DateWidgetStyle.Dots, DateStr.Styles_Date_Dots.Local(), 0xF16A),
        StyleOption.Of(DateWidgetStyle.Digital, DateStr.Styles_Date_Digital.Local(), 0xF146),
        StyleOption.Of(DateWidgetStyle.Stamp, DateStr.Styles_Date_Stamp.Local(), 0xE8EC),
        StyleOption.Of(DateWidgetStyle.Week, DateStr.Styles_Date_Week.Local(), 0xE8C0),
        StyleOption.Of(DateWidgetStyle.Neighbours, DateStr.Styles_Date_Neighbours.Local(), 0xE8AB),
        StyleOption.Of(DateWidgetStyle.Month, DateStr.Styles_Date_Month.Local(), 0xEA89),
        StyleOption.Of(DateWidgetStyle.YearRing, DateStr.Styles_Date_YearRing.Local(), 0xEA3A),
        StyleOption.Of(DateWidgetStyle.Rings, DateStr.Styles_Date_Rings.Local(), 0xEB05),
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
    ContentAlign IContentAligned.DefaultAlign => Style is DateWidgetStyle.Written or DateWidgetStyle.BigDay ? ContentAlign.Left : ContentAlign.Center;

    /// <summary>[S-22982] A face that spans its card has no place to choose.</summary>
    bool IContentAligned.AlignApplies => Style is not (DateWidgetStyle.Cropped or DateWidgetStyle.Outline or DateWidgetStyle.Columns or DateWidgetStyle.Flip or DateWidgetStyle.Wheels or DateWidgetStyle.Week or DateWidgetStyle.Neighbours);

    public override WidgetConfig Clone() => new DateConfig { Style = Style };
}
