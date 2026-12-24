using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.ScreenTime.Tests;

/// <summary>What every laid-out screen-time face keeps, whatever its card: whole DIP, family steps, inside the card, nothing over another.</summary>
internal static class FaceChecks
{
    private const double Hair = 0.001;

    private const string Known = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz ,.%-";

    /// <summary>The advances of those characters in Segoe UI Variable Small, in hundredths of an em.</summary>
    private static readonly int[] Regular = [55, 40, 55, 55, 55, 55, 55, 55, 55, 55, 66, 59, 63, 71, 52, 50, 70, 72, 28, 38, 60, 48, 91, 76, 76, 58, 76, 61, 55, 54, 70, 64, 95, 61, 57, 58, 53, 61, 48, 61, 54, 33, 61, 59, 26, 26, 52, 26, 89, 59, 61, 61, 61, 37, 44, 36, 59, 50, 75, 48, 51, 47, 27, 23, 23, 84, 41];

    private static readonly int[] Strong = [57, 42, 57, 57, 58, 57, 57, 56, 57, 57, 68, 62, 64, 73, 53, 51, 71, 75, 30, 41, 62, 50, 94, 78, 77, 60, 77, 63, 56, 56, 71, 65, 98, 63, 59, 60, 54, 62, 49, 62, 55, 36, 62, 60, 28, 28, 54, 27, 91, 60, 62, 62, 62, 39, 45, 38, 60, 53, 78, 52, 53, 48, 28, 25, 25, 85, 41];

    /// <summary>The sample history up to a Wednesday: its amounts differ from day to day, so a test names its day.</summary>
    public static SampleScreenTime Sample(string day = "2026-12-23") => new(today: LocalDay.TryParse(day, out var today) ? today : throw new ArgumentException(day, nameof(day)));

    /// <summary>The width the app draws the sample's words with.</summary>
    public static double Measure(string words, TypeStep step)
        => words.Sum(c => Known.IndexOf(c, StringComparison.Ordinal) is var at and >= 0 ? (step.SemiBold ? Strong : Regular)[at] : 100 * HeroFit.Ems(c.ToString())) * step.FontSize / 100;

    /// <summary>The lengths walked on both axes, with those either side of every threshold.</summary>
    public static IReadOnlyList<int> Lengths { get; } =
        [.. Enumerable.Range(2, 38).Select(i => i * 10).Concat([49, 99, 109, 129, 149, 159, 179, 199, 239, 259, 279, 289, 389, 409, 410, 450, 500, 559, 560, 599, 600, 650, 699, 700, 800]).Order()];

    /// <summary>Check every card there is of <see cref="Lengths"/> each way, and say all that fail, not the first alone.</summary>
    public static void Every(Action<int, int> check)
    {
        var wrong = Lengths.SelectMany(w => Lengths.Select(h => (w, h)))
            .Select(card => Record.Exception(() => check(card.w, card.h))?.Message.ReplaceLineEndings(" "))
            .OfType<string>().ToList();
        Assert.True(wrong.Count == 0, $"{wrong.Count} cards: {string.Join(" | ", wrong.Take(12))}");
    }

    /// <summary>A text's size for comparing the forms of two times: under 24 wide a figure of three digits stands at 9 where a shorter one has 12, as it is its words that fit there.</summary>
    public static double Size(FaceText text) => text.Says == FaceSay.Figure && text.Step.FontSize == 9 ? 12 : text.Step.FontSize;

    /// <summary>Every part inside the card and none over another; 9 is the size of the least card's figure alone.</summary>
    public static void Whole(ScreenTimeFace face, double width, double height, string at, params double[] icons)
    {
        ArgumentNullException.ThrowIfNull(face);
        var steps = FamilyType.StepsAt(1).Select(s => (s.FontSize, s.LineHeight)).ToHashSet();
        foreach (var text in face.Texts)
        {
            var what = $"{at}: \"{text.Words}\" at {text.Box}";
            if (!steps.Contains((text.Step.FontSize, text.Step.LineHeight)) && !(width < 24 && text.Says == FaceSay.Figure && text.Step.FontSize == 9))
            {
                Assert.Fail($"{what} is on no step");
            }

            // Fixed words are whole; an app's name alone may be cut.
            if (text.Lines == 1 && text.Says is not (FaceSay.Subject or FaceSay.App) && Math.Ceiling(Measure(text.Words, text.Step)) > text.Box.Width + Hair)
            {
                Assert.Fail($"{what} is cut");
            }

            Inside(text.Box, width, height, what);
        }

        foreach (var icon in face.Icons)
        {
            Inside(icon.Box, width, height, $"{at}: icon {icon.App} at {icon.Box}");
            Assert.Contains(icon.Box.Width, icons is [] ? [FamilyShape.Icon] : icons);
        }

        foreach (var fill in face.Fills)
        {
            Inside(fill.Box, width, height, $"{at}: fill at {fill.Box}");
        }

        var parts = face.Texts.Select(t => (What: t.Words, t.Box)).Concat(face.Icons.Select(i => (What: i.App, i.Box))).ToList();
        for (var i = 0; i < parts.Count; i++)
        {
            for (var j = i + 1; j < parts.Count; j++)
            {
                if (Over(parts[i].Box, parts[j].Box))
                {
                    Assert.Fail($"{at}: \"{parts[i].What}\" {parts[i].Box} over \"{parts[j].What}\" {parts[j].Box}");
                }
            }

            foreach (var fill in face.Fills)
            {
                if (Over(parts[i].Box, fill.Box))
                {
                    Assert.Fail($"{at}: \"{parts[i].What}\" {parts[i].Box} over a bar {fill.Box}");
                }
            }
        }
    }

    /// <summary>The room left of the first part and right of the last: the same, where a face runs from side to side.</summary>
    public static (double Left, double Right) Sides(ScreenTimeFace face, double width)
    {
        var boxes = face.Texts.Select(t => t.Box).Concat(face.Icons.Select(i => i.Box)).Concat(face.Fills.Select(f => f.Box)).ToList();
        return (boxes.Min(b => b.X), width - boxes.Max(b => b.X + b.Width));
    }

    private static void Inside(DipRect box, double width, double height, string what)
    {
        if (!new[] { box.X, box.Y, box.Width, box.Height }.All(v => Math.Abs(v - Math.Round(v)) < Hair))
        {
            Assert.Fail($"{what} is off the whole DIP");
        }

        if (!(box.X >= 0 && box.Y >= 0 && box.X + box.Width <= width + Hair && box.Y + box.Height <= height + Hair))
        {
            Assert.Fail($"{what} leaves the {width} x {height} body");
        }
    }

    private static bool Over(DipRect a, DipRect b)
        => Math.Min(a.X + a.Width, b.X + b.Width) - Math.Max(a.X, b.X) > Hair && Math.Min(a.Y + a.Height, b.Y + b.Height) - Math.Max(a.Y, b.Y) > Hair;
}

/// <summary>A history of days that were all as long, spent in two apps.</summary>
internal sealed class EvenDays(long seconds) : IScreenTimeSource
{
    public LocalDay Today { get; } = new(new DateOnly(2026, 12, 23));

    public ScreenTimePreferences Preferences { get; } = new();

    public event Action? Changed
    {
        add { }
        remove { }
    }

    public ScreenTimeDay Day(string? date) => Of(date is not null && LocalDay.TryParse(date, out var day) ? day : Today);

    public IReadOnlyList<ScreenTimeDay> Range(int days) => [.. Enumerable.Range(0, days).Select(i => Of(Today.AddDays(i - days + 1)))];

    public void SetPreferences(ScreenTimePreferences preferences) => throw new NotSupportedException();

    private ScreenTimeDay Of(LocalDay day)
        => seconds == 0 ? new(day.Key, 0, [], 0) : new(day.Key, seconds, [new ScreenTimeApp("code", "Visual Studio Code", seconds - 60, null), new ScreenTimeApp("edge", "Microsoft Edge", 60, null)], 0);
}
