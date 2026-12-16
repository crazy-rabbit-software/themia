using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Themia.Widget.Header;

[assembly: ThemiaWidget("header", typeof(HeaderModule))]

namespace Themia.Widget.Header;

/// <summary>
/// [S-9600] The Header widget: a title of the person's own over the widgets under it (no card has a header of
/// its own, [S-12480]). Its behaviour is SPEC.md beside this file.
/// </summary>
public sealed class HeaderModule : IWidgetModule
{
    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("header"),
        ConfigType = HeaderText.Kind.ConfigType,
        CreateDefault = HeaderText.Kind.Create,
        Json = HeaderJsonContext.Default,
        Label = HeaderText.Kind.Label,
        Description = HeaderText.Kind.Description,
        Glyph = HeaderText.Kind.Glyph,
        Keywords = HeaderText.Kind.Keywords,
        Sizing = config => HeaderText.Sizing(config as HeaderConfig ?? new HeaderConfig()),
        // [S-14935] The text base's face is one item, the card edge to edge (it lights nothing: a header opens nothing).
        Traits = WidgetTraits.HasItems,
        // [S-9603] Among the notes' words, a family of its own after them: a title is text the person writes.
        Add = new(AddFolderId.Notes, 2, 0),
    };

    public FrameworkElement CreateView(IWidgetHost host) => new HeaderView(host);

    /// <summary>
    /// [S-9602] Its lines: the title and the caption, each typed in place in its box ([S-2332]), and the icon, the one
    /// icon picker inline; [S-9604] then, apart from them, the place it names: its Location alone (no Show the place, no
    /// Use my location), shared with the widgets it heads.
    /// </summary>
    public void MenuLines(WidgetMenuLines menu, Themia.Core.Model.WidgetConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        if (config is not HeaderConfig header)
        {
            return;
        }

        menu.Lines.Add(Text(menu, Glyphs.Rename, HeaderStr.Header_Title.Text(), header.Text, typed => header.Text = typed));
        menu.Lines.Add(Text(menu, Glyphs.Font, HeaderStr.Header_Caption.Text(), header.Caption, typed => header.Caption = typed));
        menu.Lines.Add(menu.Icon(HeaderStr.Header_Icon.Text(), header.Glyph, HeaderStr.Header_NoIcon.Text(), glyph => header.Glyph = glyph ?? string.Empty));
        menu.Lines.Add(SettingsLine.Separator);
        menu.Lines.Add(WeatherPlaceRows.Named(menu, header));
    }

    /// <summary>[S-2332] A line of text typed in place, kept as load repair keeps it; an empty one clears it.</summary>
    private static SettingsLine Text(WidgetMenuLines menu, string glyph, string text, string current, Action<string> set)
        => menu.Text(glyph, text, current, typed => set(HeaderText.Clean(typed)));
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(HeaderConfig))]
internal sealed partial class HeaderJsonContext : JsonSerializerContext;
