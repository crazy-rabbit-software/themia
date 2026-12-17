using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Themia.Widget.Text;

[assembly: ThemiaWidget("text", typeof(TextElementModule))]

namespace Themia.Widget.Text;

/// <summary>
/// [S-10100] The design elements (owner, 2026-11-21: "there should also be additional design elements that you can add too.
/// like icons or own text or dividers ... if there is nothing add this widget type to the widgets too"): widgets that show no
/// data, only what the person puts there: a text of their own here, the Icon widget ([S-15010]) beside it. Each is a widget like any other. SPEC.md beside this file.
/// </summary>
internal static class ElementKinds
{
    /// <summary>[S-10101] Own text: one line of the person's words on the one text face, no lead (it is what it says).</summary>
    public static TextKind Text { get; } = new("text", "text", Glyphs.Font,
        TextStr.Text_Label.Local(), TextStr.Text_Desc.Local(),
        ["text", "label", "words", "caption", "note", "title", "design"], () => new TextElementConfig())
    {
        Lead = false,
    };

    /// <summary>
    /// [S-10101] [S-16431] What own text shows for <paramref name="config"/>: its words; with none yet its name, unavailable,
    /// and why (WR-10, owner 2026-11-19: "not set up ... says why in a compact line"), the text face's line at its foot or
    /// beside it.
    /// </summary>
    internal static TextShown Shown(WidgetConfig config)
        => config is TextElementConfig { Text.Length: > 0 } text
            ? new TextShown(text.Text)
            : new TextShown(Text.Label.Text(), Available: false) { Why = TextStr.Text_Why.Text() };
}

/// <summary>[S-10101] What an own text remembers: its words.</summary>
public sealed class TextElementConfig : WidgetConfig, IContentAligned
{
    /// <summary>
    /// [S-16430] Without a chosen alignment its line stands centred (docs/WIDGET-RULES.md, owner 2026-11-20: "Centred is
    /// fine"; the leftover across a line the height stops is shared alike on both sides); Left and Right stay the person's.
    /// </summary>
    ContentAlign IContentAligned.DefaultAlign => ContentAlign.Center;

    /// <summary>The words it shows; empty shows its name, unavailable, until some are typed.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>Its words as the text face shows them: one line, kept as typed but its line breaks.</summary>
    internal static string Clean(string? typed) => (typed ?? string.Empty).ReplaceLineEndings(" ").Trim();

    public override IReadOnlyList<string> Repair()
    {
        var clean = Clean(Text);
        if (clean == Text)
        {
            return [];
        }

        Text = clean;
        return [$"{nameof(TextElementConfig)}: its words held a line break; one line"];
    }

    public override WidgetConfig Clone() => new TextElementConfig { Text = Text };
}

/// <summary>[S-10101] Own text as a module: the text face's sizing and view; its words typed in place on its page.</summary>
public sealed class TextElementModule() : TextModule(ElementKinds.Text, ElementsJsonContext.Default, AddFolderId.Notes, 10)
{
    protected override void SourceLines(WidgetMenuLines menu, WidgetConfig config)
    {
        if (config is TextElementConfig text)
        {
            menu.Lines.Add(menu.Text(Glyphs.Rename, TextStr.Text_Words.Text(), text.Text, typed => text.Text = TextElementConfig.Clean(typed)));
        }
    }

    public override FrameworkElement CreateView(IWidgetHost host) => new TextElementView(host);
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(TextElementConfig))]
internal sealed partial class ElementsJsonContext : JsonSerializerContext;
