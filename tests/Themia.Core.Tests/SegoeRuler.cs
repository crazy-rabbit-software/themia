using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Core.Tests;

/// <summary>
/// A <see cref="WordMeasure"/> with the drawn type's own advances (Segoe UI Variable at the small optical size, its widest, regular and
/// semibold), for the walks that ask whether a word stands whole: an even width a letter lets a cut word pass.
/// </summary>
internal static class SegoeRuler
{
    private const string More = "“”’…·éü";

    /// <summary>Thousandths of an em from the space on, then <see cref="More"/>.</summary>
    private static readonly int[] Regular =
    [
        274, 292, 403, 597, 550, 828, 805, 239, 312, 312, 425, 691, 226, 406, 226, 398, 547, 389, 547, 547, 547, 547,
        547, 547, 547, 547, 226, 226, 691, 691, 691, 457, 961, 654, 583, 627, 709, 513, 496, 693, 719, 275, 369, 590,
        479, 907, 756, 760, 569, 760, 606, 541, 533, 695, 629, 944, 599, 562, 578, 312, 387, 312, 691, 421, 276, 521,
        602, 476, 603, 536, 324, 603, 579, 254, 254, 510, 250, 879, 579, 600, 602, 603, 360, 436, 352, 579, 494, 741,
        475, 499, 465, 312, 250, 312, 691, 389, 389, 238, 749, 226, 536, 579,
    ];

    private static readonly int[] SemiBold =
    [
        275, 311, 445, 597, 564, 848, 749, 266, 339, 339, 441, 701, 248, 408, 249, 420, 562, 412, 562, 562, 577, 562,
        564, 548, 562, 564, 249, 248, 701, 701, 701, 452, 960, 678, 611, 629, 724, 524, 509, 704, 742, 298, 405, 618,
        496, 932, 774, 762, 591, 762, 629, 553, 559, 710, 648, 973, 626, 584, 593, 339, 412, 339, 701, 421, 295, 533,
        615, 484, 615, 543, 355, 615, 594, 272, 272, 537, 268, 902, 595, 610, 615, 615, 381, 442, 373, 595, 520, 772,
        514, 521, 477, 339, 286, 339, 701, 438, 438, 264, 823, 248, 543, 595,
    ];

    public static double Wide(string text, TypeStep step)
    {
        var table = step.SemiBold ? SemiBold : Regular;
        return text.Sum(c => table[c < 127 ? c - 32 : 95 + More.IndexOf(c, StringComparison.Ordinal)]) * step.FontSize / 1000;
    }

    /// <summary>Lines broken at spaces; a word wider than the line stands over as many as it takes, as the text engine sets it.</summary>
    public static WordBox Measure(string words, TypeStep step, double width)
    {
        var whole = Wide(words, step);
        if (whole <= width)
        {
            return new WordBox(whole, 1, whole, false);
        }

        var space = Wide(" ", step);
        var (lines, line, widest, broken) = (1, 0.0, 0.0, false);
        foreach (var word in words.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(w => Wide(w, step)))
        {
            if (line > 0 && line + space + word > width)
            {
                lines++;
                line = 0;
            }

            line += (line > 0 ? space : 0) + word;
            if (word > width)
            {
                broken = true;
                lines += (int)Math.Ceiling(word / width) - 1;
                line = word - (Math.Floor(word / width) * width);
            }

            widest = Math.Max(widest, broken ? width : line);
        }

        return new WordBox(widest, lines, line, broken);
    }
}
