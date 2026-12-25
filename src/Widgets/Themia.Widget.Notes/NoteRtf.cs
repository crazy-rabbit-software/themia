using System.Globalization;
using System.Text;

namespace Themia.Core.Notes;

/// <summary>How a run is set, in the units a rich text holds: a drawn line has to be set in the same ones, or it would move beside it.</summary>
/// <param name="Font">Its face, a place in the fonts.</param>
/// <param name="HalfPoints">Its size.</param>
/// <param name="Bold">The control's own bold, 700: it reads no other weight in a rich text.</param>
/// <param name="Tracking">In twentieths of a point.</param>
/// <param name="Italic">Slanted.</param>
/// <param name="Strike">Struck.</param>
/// <param name="Underline">Underlined.</param>
/// <param name="Colour">Its colour, a place in the colours.</param>
public readonly record struct NoteRunLook(int Font, int HalfPoints, bool Bold, int Tracking, bool Italic, bool Strike, bool Underline, int Colour);

/// <summary>A line of the note as it is set: its pitch, the gap over and under it and its hanging indent in twentieths of a point, its runs and its end's.</summary>
public sealed record NoteParagraph(int Pitch, int Gap, int Hang, IReadOnlyList<(string Text, NoteRunLook Look)> Runs, NoteRunLook End);

/// <summary>
/// [S-1361] A whole note as one rich text, which the text control takes in a few milliseconds: a long note set run by run took seconds, and
/// brought the control down. Pure.
/// </summary>
public static class NoteRtf
{
    public static string Of(IReadOnlyList<string> fonts, IReadOnlyList<(byte R, byte G, byte B)> colours, IReadOnlyList<NoteParagraph> paragraphs)
    {
        ArgumentNullException.ThrowIfNull(fonts);
        ArgumentNullException.ThrowIfNull(colours);
        ArgumentNullException.ThrowIfNull(paragraphs);

        var rtf = new StringBuilder(@"{\rtf1\ansi\ansicpg1252\deff0\uc1{\fonttbl");
        for (var i = 0; i < fonts.Count; i++)
        {
            Say(rtf, $@"{{\f{i}\fnil ");
            Write(rtf, fonts[i].Replace(";", string.Empty, StringComparison.Ordinal));
            rtf.Append(";}");
        }

        rtf.Append(@"}{\colortbl ;");
        foreach (var (r, g, b) in colours)
        {
            Say(rtf, $@"\red{r}\green{g}\blue{b};");
        }

        rtf.Append('}');
        for (var i = 0; i < paragraphs.Count; i++)
        {
            var line = paragraphs[i];
            Say(rtf, $@"\pard\fi{-line.Hang}\li{line.Hang}\sb{line.Gap}\sa{line.Gap}\sl{-line.Pitch}\slmult0");
            foreach (var (text, look) in line.Runs)
            {
                if (text.Length > 0)
                {
                    Set(rtf, look);
                    Write(rtf, text);
                }
            }

            // No end after the last line: the control has one of its own, and would hold a line more.
            Set(rtf, line.End);
            if (i < paragraphs.Count - 1)
            {
                rtf.Append(@"\par ");
            }
        }

        return rtf.Append('}').ToString();
    }

    private static void Set(StringBuilder rtf, NoteRunLook look)
    {
        // \plain first: nothing of the run before stays on this one.
        Say(rtf, $@"\plain\f{look.Font}\fs{look.HalfPoints}\cf{look.Colour + 1}");
        if (look.Tracking != 0)
        {
            Say(rtf, $@"\expndtw{look.Tracking}");
        }

        rtf.Append(look.Bold ? @"\b" : string.Empty).Append(look.Italic ? @"\i" : string.Empty).Append(look.Strike ? @"\strike" : string.Empty).Append(look.Underline ? @"\ul" : string.Empty).Append(' ');
    }

    private static void Write(StringBuilder rtf, string text)
    {
        foreach (var c in text)
        {
            switch (c)
            {
                case '\\' or '{' or '}':
                    rtf.Append('\\').Append(c);
                    break;
                case '\t':
                    rtf.Append(@"\tab ");
                    break;
                case < ' ' or > '~':
                    // One UTF-16 unit each, signed: an emoji is its two halves.
                    Say(rtf, $@"\u{(short)c}?");
                    break;
                default:
                    rtf.Append(c);
                    break;
            }
        }
    }

    private static void Say(StringBuilder rtf, FormattableString words) => rtf.Append(words.ToString(CultureInfo.InvariantCulture));
}
