using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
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
        Sizing = config => HeadLayout.Over(WidgetSizing.Of(300, 130 - HeadLayout.NaturalBand), ((TextElementConfig)config).Head),
        Traits = WidgetTraits.HasItems | WidgetTraits.OneReadout,
        Add = new(AddFolderId.Notes, 0, 10),
    };

    public FrameworkElement CreateView(IWidgetHost host) => new TextElementView();

    /// <summary>[S-21288] [S-24280] The header in a box of one line, the body in one of several, then the body's weight.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        if (config is not TextElementConfig text)
        {
            return;
        }

        menu.Lines.Add(menu.Text(Glyphs.Font, TextStr.Text_Header.Text(), text.Title, typed => text.Title = typed));
        menu.Lines.Add(menu.Paragraph(Glyphs.Rename, TextStr.Text_Body.Text(), text.Text, typed => text.Text = TextElementConfig.Clean(typed)));
        menu.Lines.Add(Themia.Core.Settings.SettingsLine.Separator);
        menu.Lines.Add(menu.Choice(Glyphs.Bold, TextStr.Text_Weight.Text(), [(TextWeight.Regular, TextStr.Text_Regular.Text()), (TextWeight.Semibold, TextStr.Text_Semibold.Text())], text.Weight, weight => text.Weight = weight));
    }
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(TextElementConfig))]
internal sealed partial class ElementsJsonContext : JsonSerializerContext;
