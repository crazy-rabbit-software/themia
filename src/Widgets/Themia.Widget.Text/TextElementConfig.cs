using System.Text.Json.Serialization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;

namespace Themia.Widget.Text;

/// <summary>[S-21288] How heavy the words stand.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<TextWeight>))]
public enum TextWeight
{
    Regular = 0,
    Semibold = 1,
}

/// <summary>[S-10101] [S-24280] What an own text remembers: its body, its header (<see cref="HeadConfig.Title"/>), and how the person wants them set.</summary>
public sealed class TextElementConfig : WidgetConfig, IContentAligned, IHeaded, ILightsAlone
{
    /// <summary>[S-16430] The first line begins at the inset, as every other widget's title, until an alignment is chosen.</summary>
    ContentAlign IContentAligned.DefaultAlign => ContentAlign.Left;

    /// <summary>[S-24280] The body, its line breaks as line feeds. The header is a text of its own (<see cref="Title"/>): neither is ever read from the other.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>[S-24280] The header as typed; empty: none, and no title bar.</summary>
    [JsonIgnore]
    public string Title
    {
        get => Head.Title;
        set => Head.Title = HeadLayout.CleanTitle(value, string.Empty);
    }

    /// <summary>[S-21288] The words' weight; the title bar's is every bar's.</summary>
    public TextWeight Weight { get; set; } = TextWeight.Regular;

    /// <summary>[S-20160] What its title bar remembers: hidden, all of the words stand alike.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-24837] Its title is its own setting's.</summary>
    bool IHeaded.HasTitleLine => true;

    /// <summary>[S-21282] The words as typed, trimmed, their breaks line feeds.</summary>
    internal static string Clean(string? typed) => (typed ?? string.Empty).ReplaceLineEndings("\n").Trim();

    /// <summary>[S-21282] The typed lines, each trimmed; the first is never blank (<see cref="Clean"/>).</summary>
    internal static IReadOnlyList<string> Lines(string words)
        => Clean(words) is { Length: > 0 } clean ? clean.Split('\n', StringSplitOptions.TrimEntries) : [];

    public override IReadOnlyList<string> Repair() => [.. RollUps.Repair(this, "text")];

    public override WidgetConfig Clone() => new TextElementConfig { Text = Text, Weight = Weight, Head = Head.Clone() };
}
