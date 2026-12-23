using Themia.Core.Localization;
using Themia.Sdk;
using Themia.Core.Model;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>
/// The clock's faces on the family's steps (one-readout, [S-6737]): the family's one-readout step, which its
/// sizing made the card's natural size for (no Size setting: the card's size is the user's, [S-2449] retired),
/// their sizes at it and the words of its line under. What a card holds of a face is <see cref="ClockForms"/>'s.
/// </summary>
public static class ClockFace
{
    /// <summary>[S-15815] The least dial that draws all twelve hour marks; a smaller one its quarters alone.</summary>
    public const double DialAllHours = 64;

    /// <summary>[S-6743] The gap between a dial and its line under it.</summary>
    public const double DialGap = FamilySpace.S2;

    /// <summary>A part of the time at its widest: two figures.</summary>
    public const string Figures = "88";

    /// <summary>
    /// [S-15800] The lines of a stacked readout, set solid: each line as tall as its figures' size, so the hours and the
    /// minutes stand together (WR-7, owner 2026-11-19: "Keep them together"). On the step's own line (68 on 92) the gap
    /// between the "10" and the "42" was 85 % of a figure's height and grew with the card.
    /// </summary>
    public static TypeStep Solid(TypeStep step) => step with { LineHeight = step.FontSize };

    /// <summary>The time faces' step: the family's one-readout step, 68 ([S-6702]).</summary>
    public static TypeStep Step => FamilyType.Hero68;

    /// <summary>The analog dial: three times the readout's 48 DIP grid.</summary>
    public const double DialSide = 144;

    /// <summary>[S-6024] The words' step: a sentence stops one step below the readout's.</summary>
    public static TypeStep Words => FamilyType.Big40;

    /// <summary>The words' column: about a dozen characters of its step to a line.</summary>
    public static double WordsWidth => FamilyType.EstimateWidth(Words, 12);

    /// <summary>
    /// The clock's sizing ([S-2438]): its face on the family's one-readout step (68; the words 40; the dial 144), with the
    /// line under it where the face has one, in the card's inset of 12. A larger box
    /// scales the face up as one to fill it ([S-12804]). <paramref name="meridiem"/> is the widest AM/PM of the language when the region writes
    /// 12-hour time, else empty: the face is as wide as its widest time.
    /// <para>
    /// [S-20763] Any other box takes the form it holds (<see cref="ClockForms"/>), down to the figures alone.
    /// </para>
    /// </summary>
    public static WidgetSizing Sizing(ClockConfig config, string meridiem)
    {
        ArgumentNullException.ThrowIfNull(config);

        // [S-15801] WR-8 (owner, 2026-11-19: "the clock widget has too big of a space at the top and bottom"): the natural
        // card is the face's ink in the inset, not its lines' leading: a 68 line is 92 tall over 48 of figures, which left
        // 32 DIP of card over and under the digits of a new clock.
        var face = Face(config, meridiem);
        var box = new SizeDip(
            Math.Ceiling(face.Width) + (2 * FamilySpace.Inset) + LayoutMath.Slack,
            Math.Ceiling(face.Ink) + (2 * FamilySpace.Inset) + LayoutMath.Slack);
        return WidgetSizing.Of(box.Width, box.Height);
    }

    /// <summary>The step of the face's main reading: the words' for the words, the figures' for the rest.</summary>
    private static TypeStep MainStep(ClockConfig config) => config.Style == ClockStyle.Word ? Words : Step;

    /// <summary>Whether the face draws a meridiem: a time face in a region that writes 12-hour time.</summary>
    private static bool Meridiem(ClockConfig config, string meridiem)
        => !string.IsNullOrEmpty(meridiem) && config.Style is not (ClockStyle.Analog or ClockStyle.Word);

    /// <summary>Whether the face has a line under: a world clock's city or the offset, never on the minimal clock ([S-6014]).</summary>
    private static bool Under(ClockConfig config)
        => config.Style != ClockStyle.Minimal && (config.IsWorldClock || config.ZoneMissing || config.OffsetMode != ClockOffsetMode.None);

    /// <summary>
    /// The face at its step with every part its config asks for: its width and its ink
    /// (its height, its lines and the line under, less the leading over its first ink and under its last: the figures' capitals and baseline, a flip
    /// card's whole box, the line under's baseline), no inset.
    /// </summary>
    private static (double Width, double Ink) Face(ClockConfig config, string meridiem)
    {
        var step = MainStep(config);
        var withMeridiem = Meridiem(config, meridiem);
        var unit = withMeridiem ? " " + meridiem : string.Empty;
        var under = Under(config);
        var underStep = FamilyType.Under(step);
        var underLine = under ? underStep.LineHeight : 0;
        var seconds = config.DrawsSeconds;

        // The leading over the first ink and under the last: a text line's, none over a flip card (its box is its ink).
        double Ink(double height, bool cards, TypeStep line) => height - (cards ? 0 : LineInk.Of(line).Over) - (under ? LineInk.Of(underStep).Under : cards ? 0 : LineInk.Of(line).Under);
        double Inked(double height, bool cards) => Ink(height, cards, step);

        switch (config.Style)
        {
            case ClockStyle.Stacked:
                // [S-15800] Its lines set solid.
                var solid = Solid(step);
                var stacked = ((seconds ? 3 : 2) * solid.LineHeight) + underLine;
                return (ReadoutRules.Width(step, new ReadoutText(Figures, unit, OneReadout: true)), Ink(stacked, cards: false, solid));
            case ClockStyle.Flip:
                var flip = step.LineHeight + underLine;
                var beside = withMeridiem ? FamilySpace.S2 + (HeroFit.Ems(meridiem) * FamilyType.Unit(step).FontSize) : 0;
                return (FlipRules.RowWidth(step, seconds ? 3 : 2, Figures) + beside, Inked(flip, cards: true));
            case ClockStyle.Analog:
                var dial = DialSide;
                var tall = dial + (under ? DialGap + FamilyType.Body.LineHeight : 0);
                return (dial, tall);
            case ClockStyle.Word:
                var width = WordsWidth;
                var words = (WordClock.Lines(WordClock.Longest(Strings.Current), width * WordClock.WidthMargin, step) * step.LineHeight) + underLine;
                return (width, Inked(words, cards: false));
            default:
                var line = step.LineHeight + underLine;
                return (ReadoutRules.Width(step, new ReadoutText(seconds ? "88:88:88" : "88:88", unit, OneReadout: true)), Inked(line, cards: false));
        }
    }

    /// <summary>
    /// [S-6741] The one line under a clock's face: the city of a world clock and the offset, " · " between them,
    /// as the line's room (<paramref name="width"/>) holds them as they are drawn (<paramref name="drawn"/>: a line's width,
    /// measured by the view), else the city alone; the line is cut with an ellipsis past that. Null when there is nothing
    /// to say. The date is the Date widget's ([S-12805]).
    /// </summary>
    public static string? Under(double width, Func<string, double> drawn, string? label, string? offset)
    {
        string? Join(params string?[] parts)
        {
            var shown = parts.Where(p => !string.IsNullOrEmpty(p)).ToArray();
            return shown.Length == 0 ? null : string.Join(" · ", shown);
        }

        string?[] candidates =
        [
            Join(label, offset),
            Join(label) ?? Join(offset),
        ];

        foreach (var candidate in candidates)
        {
            if (candidate is not null && drawn(candidate) <= width)
            {
                return candidate;
            }
        }

        return candidates.LastOrDefault(c => c is not null);
    }
}
