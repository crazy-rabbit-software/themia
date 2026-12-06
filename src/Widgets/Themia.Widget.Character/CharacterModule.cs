using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Themia.Widget.Character;

[assembly: ThemiaWidget("character", typeof(CharacterModule))]

namespace Themia.Widget.Character;

/// <summary>
/// [S-10200] The character widget: an animated character on the desktop that plays with the mouse (owner, 2026-12-06). Its
/// behaviour is SPEC.md beside this file; its characters are its styles ([S-10201]).
/// </summary>
public sealed class CharacterModule : IWidgetModule
{
    /// <summary>Its glyph: a smiling face.</summary>
    internal static readonly string Glyph = Glyphs.Emoji;

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("character"),
        ConfigType = typeof(CharacterConfig),
        CreateDefault = () => new CharacterConfig(),
        Json = CharacterJsonContext.Default,
        Label = CharacterStr.Character_Label.Local(),
        Description = CharacterStr.Character_Desc.Local(),
        Glyph = Glyph,
        Keywords = ["pet", "mascot", "buddy", "companion", "cute", "animated", "robot", "mouse", "fun"],
        // [S-10200] A square drawing scaled as one: its height follows its width ([S-17100]).
        Sizing = _ => WidgetSizing.Range(new(80, 80), new(140, 140), new(480, 480)).ScalesAsOne(),

        // [S-10200] It stands straight on the wallpaper, as a desktop icon does, until a background is given it.
        Traits = WidgetTraits.StartsTransparent,
        Add = new(AddFolderId.Media, 2, 0),
    };

    public FrameworkElement CreateView(IWidgetHost host) => new CharacterView(host.IsPreview);

    /// <summary>[S-10201] No lines of its own: which character it is, is its style (the page's Style picker).</summary>
    public void MenuLines(WidgetMenuLines menu, Themia.Core.Model.WidgetConfig config)
    {
    }
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(CharacterConfig))]
internal sealed partial class CharacterJsonContext : JsonSerializerContext;