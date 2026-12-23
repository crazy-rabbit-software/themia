using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Themia.Widget.Text;

[assembly: ThemiaWidget("text", typeof(TextElementModule))]

namespace Themia.Widget.Text;

/// <summary>
/// [S-10100] [S-10101] Own text (owner, 2026-11-21: "there should also be additional design elements that you can add too. like icons or own
/// text"): a widget that shows no data, only the person's words. SPEC.md beside this file.
/// </summary>
public sealed class TextElementModule : IWidgetModule
{
    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("text"),
        ConfigType = typeof(TextElementConfig),
        CreateDefault = () => new TextElementConfig(),
        Json = ElementsJsonContext.Default,
        Label = TextStr.Text_Label.Local(),
        Description = TextStr.Text_Desc.Local(),
        Glyph = Glyphs.Font,
        Keywords = ["text", "label", "words", "caption", "note", "title", "design"],
        Sizing = _ => WidgetSizing.Of(300, 60),
        Traits = WidgetTraits.HasItems | WidgetTraits.OneReadout,
        Add = new(AddFolderId.Notes, 0, 10),
    };

    public FrameworkElement CreateView(IWidgetHost host) => new TextElementView();

    /// <summary>[S-21288] The words in a box of several lines, then how they are set: the weight, whether the first line leads.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        if (config is not TextElementConfig text)
        {
            return;
        }

        menu.Lines.Add(menu.Paragraph(Glyphs.Rename, TextStr.Text_Words.Text(), text.Text, typed => text.Text = TextElementConfig.Clean(typed)));
        menu.Lines.Add(Themia.Core.Settings.SettingsLine.Separator);
        menu.Lines.Add(menu.Choice(null, TextStr.Text_Weight.Text(), [(TextWeight.Semibold, TextStr.Text_Semibold.Text()), (TextWeight.Regular, TextStr.Text_Regular.Text())], text.Weight, weight => text.Weight = weight));
        menu.Lines.Add(menu.Toggle(null, TextStr.Text_Headline.Text(), text.Headline, on => text.Headline = on));
    }
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(TextElementConfig))]
internal sealed partial class ElementsJsonContext : JsonSerializerContext;
