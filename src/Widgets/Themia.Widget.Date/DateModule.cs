using Themia.Core.Links;
using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Widget.Date;
using Themia.App.Shell;

[assembly: ThemiaWidget("date", typeof(DateModule))]

namespace Themia.Widget.Date;

/// <summary>
/// [S-10800] Today's date, a widget of its own (owner, 2026-11-17: "the clock widget should not have a date style
/// as this should be moved into its own widget"). Its behaviour is SPEC.md beside this file.
/// </summary>
public sealed class DateModule : IWidgetModule
{
    /// <summary>Its glyph (Segoe Fluent Icons U+E787, Calendar day), the module's own.</summary>
    internal static readonly string Glyph = Glyphs.Calendar;

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("date"),
        ConfigType = typeof(DateConfig),
        CreateDefault = () => new DateConfig(),
        Json = DateJsonContext.Default,
        Keywords = ["date", "day", "today", "weekday", "month", "calendar page"],
        Label = DateStr.Date_Label.Local(),
        Description = DateStr.Date_Desc.Local(),
        Glyph = Glyph,
        Sizing = config => Sizing(config as DateConfig ?? new DateConfig()),
        Traits = WidgetTraits.OneReadout,
        Colours = static c => ((DateConfig)c).Style switch
        {
            DateWidgetStyle.Written or DateWidgetStyle.Page or DateWidgetStyle.Numbers or DateWidgetStyle.BigDay or DateWidgetStyle.Wheels or DateWidgetStyle.Neighbours => [],
            DateWidgetStyle.DeskCalendar or DateWidgetStyle.Block or DateWidgetStyle.Watch => [new(ColourRole.PaperMark, Str.Shell_Appearance_Accent.Local())],
            DateWidgetStyle.Rings => [CommonSlots.Main(Str.Widget_Colours_Year), new(ColourRole.Gain, Str.Widget_Colours_Month.Local()), new(ColourRole.Caution, Str.Widget_Colours_Week.Local())],
            _ => [CommonSlots.Main(Str.Shell_Appearance_Accent)],
        },
        Links = LinkUse.Of([LinkTopicId.HoveredDate], []),
        // [S-6907] Beside the clock, among the time's widgets.
        Add = new(AddFolderId.Time, 0, 4),
    };

    /// <remarks>[S-10802] No lines of its own beside the style: how big the date is is the card's ([S-2449] retired).</remarks>
    public FrameworkElement CreateView(IWidgetHost host) => new DateView(host);

    /// <summary>[S-10802] A new card of each style; every other size is its plan's (<c>DateFace</c>).</summary>
    internal static SizeDip Natural(DateWidgetStyle style) => style switch
    {
        DateWidgetStyle.Page => new(110, 100),
        DateWidgetStyle.Numbers => new(200, 60),
        DateWidgetStyle.BigDay => new(240, 100),
        DateWidgetStyle.Stack => new(120, 120),
        DateWidgetStyle.Cropped or DateWidgetStyle.Outline => new(220, 120),
        DateWidgetStyle.Line => new(220, 50),
        DateWidgetStyle.Columns or DateWidgetStyle.Week => new(300, 100),
        DateWidgetStyle.DeskCalendar or DateWidgetStyle.Block => new(120, 130),
        DateWidgetStyle.Flip => new(260, 100),
        DateWidgetStyle.Wheels => new(300, 120),
        DateWidgetStyle.Watch or DateWidgetStyle.Stamp or DateWidgetStyle.YearRing => new(130, 130),
        DateWidgetStyle.Dots or DateWidgetStyle.Digital => new(240, 120),
        DateWidgetStyle.Month or DateWidgetStyle.Rings => new(300, 130),
        DateWidgetStyle.Neighbours => new(260, 110),
        _ => new(300, 60),
    };

    private static WidgetSizing Sizing(DateConfig config)
    {
        var natural = Natural(config.Style);
        return WidgetSizing.Of(natural.Width, natural.Height);
    }
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(DateConfig))]
internal sealed partial class DateJsonContext : JsonSerializerContext;
