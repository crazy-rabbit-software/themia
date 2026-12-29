using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Core.Notes;

/// <summary>What a run of the note's text is set in.</summary>
public enum NoteLetters
{
    Body,

    /// <summary>A bold run, and a heading that is not larger.</summary>
    Strong,

    /// <summary>A heading of the first level.</summary>
    Title,
    Code,
}

/// <summary>[S-23541] The type of the note's markdown, from the family's steps; the marks of a run are set as the run is. Pure.</summary>
public static class NoteType
{
    /// <summary>Half of what stands between two lines, over and under each.</summary>
    public const double Half = 2;

    /// <summary>[S-23543] The most a wrapped line stands in under its words.</summary>
    public const double HangMost = 80;

    /// <summary>What most of a note is.</summary>
    public const NoteLetters Plain = NoteLetters.Body;

    /// <summary>The step of a line: a heading of the first level is larger, one of the others bold.</summary>
    /// <param name="line">The line.</param>
    /// <param name="narrow">The card has no room for a title bar: a larger heading would stand a word a line, so it is bold alone.</param>
    public static NoteLetters Of(NoteLine line, bool narrow)
    {
        ArgumentNullException.ThrowIfNull(line);
        return line.Kind == NoteLineKind.Heading1 && !narrow ? NoteLetters.Title : Plain;
    }

    public static NoteLetters Of(NoteLine line, NoteSpan span, bool narrow)
    {
        ArgumentNullException.ThrowIfNull(line);
        return span.Has(NoteSpanStyle.Code) || line.Kind is NoteLineKind.Code or NoteLineKind.Fence ? NoteLetters.Code
            : line.Kind == NoteLineKind.Heading1 && !narrow ? NoteLetters.Title
            : line.Kind is NoteLineKind.Heading1 or NoteLineKind.Heading2 or NoteLineKind.Heading3 || span.Has(NoteSpanStyle.Bold) ? NoteLetters.Strong
            : Plain;
    }

    public static TypeStep Step(NoteLetters letters) => letters switch
    {
        NoteLetters.Title => FamilyType.Title,
        NoteLetters.Strong => FamilyType.BodyStrong,
        _ => FamilyType.Body,
    };

    /// <summary>The one face to name for the design's font: the first of its families, or Windows' own where the design has none.</summary>
    public static string Face(string? font)
        => (font ?? string.Empty).Split(',')[0].Trim() is { Length: > 0 } first ? first : WindowsFonts.Text;
}
