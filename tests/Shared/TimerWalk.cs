using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Readings;
using Themia.Sdk.Timers;

namespace Themia.Tests;

/// <summary>
/// [S-21512] What a timer's card says at every box a user can drag it to, 20 to 800 both ways, with its title bar, with it hidden and on a transparent
/// card. The frame's tests hold made-up cards to it, these the kinds' real words.
/// </summary>
internal static class TimerWalk
{
    public const double Band = 30;

    private const int Least = 20, Most = 800;

    private static readonly int[] Steps = [.. Enumerable.Range(2, 30).Select(i => i * 10), .. Enumerable.Range(7, 10).Select(i => i * 50)];

    /// <summary>A text's width as the walk measures it: close to Segoe UI's, a little over.</summary>
    public static double Wide(string text, MeterStep step)
        => text.Sum(c => char.IsLetterOrDigit(c) ? step is MeterStep.BodyStrong or MeterStep.CaptionStrong ? 0.55 : 0.5 : 0.22) * MeterSteps.Of(step).FontSize;

    /// <summary>The body of a card <paramref name="width"/> by <paramref name="height"/>: under its title bar from 100 by 60 on, where that is not <paramref name="hidden"/>.</summary>
    public static MeterRoom Room(double width, double height, bool hidden = false, bool bare = false)
        => new(width, height, !hidden && width >= CardForms.Of(100) && height >= CardForms.Of(60) ? Band : 0, !hidden, bare);

    public static IReadOnlyList<TimeSpot> Fit(TimeShown shown, double width, double height, bool hidden = false, bool bare = false)
        => TimeFrameLayout.Fit(shown, Room(width, height, hidden, bare), Wide);

    /// <summary>Every fault of <paramref name="shown"/>, each with its box; none where the card is right: every part whole, inside the body, clear of the others and in whole DIPs, and a card of the same form one step larger never says less.</summary>
    public static IReadOnlyList<string> Faults(TimeShown shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        List<string> faults = [];
        foreach (var (hidden, bare) in new[] { (false, false), (true, false), (false, true) })
        {
            var before = new Dictionary<(int, int), (string Form, int Said)>();
            for (var x = 0; x < Steps.Length; x++)
            {
                for (var y = 0; y < Steps.Length; y++)
                {
                    var (width, height) = (Steps[x], Steps[y]);
                    var room = Room(width, height, hidden, bare);
                    var at = $"{width}x{height}{(hidden ? " without its bar" : bare ? " transparent" : string.Empty)}";
                    var spots = TimeFrameLayout.Fit(shown, room, Wide);
                    foreach (var spot in spots)
                    {
                        var (box, slot) = (spot.Box, spot.Slot);
                        if (box.X < 0 || box.Y < 0 || box.X + box.Width > width || box.Y + box.Height > height - room.Bar || box.Width < 1 || box.Height < 1)
                        {
                            faults.Add($"{at} {slot} leaves the card: {box}");
                        }

                        if (box != new GraphBox(Math.Round(box.X), Math.Round(box.Y), Math.Round(box.Width), Math.Round(box.Height)))
                        {
                            faults.Add($"{at} {slot} on no whole DIP: {box}");
                        }

                        if (spot.Runs.Sum(r => Wide(r.Text, r.Step)) > box.Width + 1)
                        {
                            faults.Add($"{at} {slot} is cut: {string.Concat(spot.Runs.Select(r => r.Text))}");
                        }
                    }

                    faults.AddRange(from a in spots from b in spots where !ReferenceEquals(a, b) && Over(a.Box, b.Box) select $"{at} {a.Slot} over {b.Slot}");

                    // A bar's line comes and goes with its form alone: titled, a tile, a line, or the hidden bar's.
                    var form = room.Bar > 0 ? "titled" : width < 100 ? "tile" : height < 60 && !hidden ? "line" : "bare";
                    var said = spots.Count(s => s.Slot is TimeSlot.Button or TimeSlot.Answer or TimeSlot.Bar or TimeSlot.Figure or TimeSlot.Name) + (spots.Any(s => s.Slot == TimeSlot.Line) ? 1 : 0);
                    before[(x, y)] = (form, said);
                    foreach (var smaller in new[] { (x - 1, y), (x, y - 1) })
                    {
                        if (before.TryGetValue(smaller, out var less) && less.Form == form && less.Said > said)
                        {
                            faults.Add($"{at} says less than {Steps[smaller.Item1]}x{Steps[smaller.Item2]}");
                        }
                    }
                }
            }
        }

        return faults;
    }

    /// <summary>[S-21549] Every box in which a phase stands its bar or a button elsewhere than the first one does: the box alone decides, never the phase.</summary>
    public static IReadOnlyList<string> Moves(bool hidden, params (string Phase, TimeShown Shown)[] phases)
    {
        List<string> moves = [];

        // From 30 wide: in the least card of all "25\u2032" has no room where "9\u2032" has.
        foreach (var width in Steps.Skip(1))
        {
            foreach (var height in Steps)
            {
                var first = Stands(phases[0].Shown);
                moves.AddRange(phases.Skip(1).Where(p => !Stands(p.Shown).SequenceEqual(first)).Select(p => $"{width}x{height} {p.Phase}"));
                IEnumerable<(TimeSlot, int, GraphBox)> Stands(TimeShown shown)
                    => [.. Fit(shown, width, height, hidden).Where(s => s.Slot is TimeSlot.Bar or TimeSlot.Button or TimeSlot.Label).Select(s => (s.Slot, s.Index, s.Box))];
            }
        }

        return moves;
    }

    private static bool Over(GraphBox a, GraphBox b) => a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;
}
