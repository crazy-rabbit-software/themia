using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Themia.Widget.Quote;
using Themia.Sdk.Kit;

[assembly: ThemiaWidget("quote", typeof(QuoteModule))]

namespace Themia.Widget.Quote;

/// <summary>
/// [S-1495] The quote: a line worth rereading, from the user's own list, on a rotation. SPEC.md beside this file. [S-11306] A face
/// of the text base driven from its own module, not a <see cref="TextModule"/>: its sizing is its config's (its list, its Lines,
/// its author, its style), where a text module's is its kind's alone, and its menu and styles are its own.
/// </summary>
public sealed class QuoteModule : IWidgetModule
{
    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("quote"),
        ConfigType = QuoteText.Kind.ConfigType,
        CreateDefault = QuoteText.Kind.Create,
        Json = QuoteJsonContext.Default,
        Keywords = QuoteText.Kind.Keywords,
        Label = QuoteText.Kind.Label,
        Description = QuoteText.Kind.Description,
        Glyph = QuoteText.Kind.Glyph,

        Sizing = c => QuoteText.Sizing((QuoteConfig)c),
        Traits = WidgetTraits.HasItems,
        Add = new(AddFolderId.Notes, 1, 2),
    };

    /// <summary>[S-3719] Every option is on the selection's page: the widget has no settings page.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
        => QuoteMenu.Lines(menu, (QuoteConfig)config);

    public FrameworkElement CreateView(IWidgetHost host) => new QuoteView(host);
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(QuoteConfig))]
internal sealed partial class QuoteJsonContext : JsonSerializerContext;
