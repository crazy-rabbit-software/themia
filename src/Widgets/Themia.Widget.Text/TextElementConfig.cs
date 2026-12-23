using System.Text.Json.Serialization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Widget.Text;

/// <summary>[S-21288] How heavy the words that lead stand.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<TextWeight>))]
public enum TextWeight
{
    Semibold = 0,
    Regular = 1,
}

/// <summary>[S-10101] What an own text remembers: its words, and how the person wants them set.</summary>
public sealed class TextElementConfig : WidgetConfig, IContentAligned
{
    /// <summary>[S-16430] The first line begins at the inset, as every other widget's title, until an alignment is chosen.</summary>
    ContentAlign IContentAligned.DefaultAlign => ContentAlign.Left;

    /// <summary>The words it shows, their line breaks as line feeds; empty shows its name, unavailable, until some are typed.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>[S-21288] The first line's weight.</summary>
    public TextWeight Weight { get; set; } = TextWeight.Semibold;

    /// <summary>[S-21287] The first line leads and the others stand quieter under it; off: every line alike.</summary>
    public bool Headline { get; set; } = true;

    /// <summary>[S-21282] The words as typed, trimmed, their breaks line feeds.</summary>
    internal static string Clean(string? typed) => (typed ?? string.Empty).ReplaceLineEndings("\n").Trim();

    /// <summary>[S-21282] The typed lines, each trimmed; the first is never blank (<see cref="Clean"/>).</summary>
    internal static IReadOnlyList<string> Lines(string words)
        => Clean(words) is { Length: > 0 } clean ? clean.Split('\n', StringSplitOptions.TrimEntries) : [];

    public override WidgetConfig Clone() => new TextElementConfig { Text = Text, Weight = Weight, Headline = Headline };
}
