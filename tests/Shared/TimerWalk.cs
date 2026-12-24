using Themia.Sdk.Timers;

namespace Themia.Tests;

/// <summary>
/// [S-21512] What a timer's own card says at every box a user can drag it to, 20 to 800 both ways, with its title bar, with it hidden and on a
/// transparent card: no text is cut, and a card one step wider or higher never says less. The frame's tests hold made-up cards to it, these the kinds' real words.
/// </summary>
internal static class TimerWalk
{
    private const int Least = 20, Most = 800, Step = 10;

    private const double Band = 30;

    /// <summary>A text's width as the walk measures it: close to Segoe UI's, a little over.</summary>
    public static double Wide(string text, double size, bool strong) => text.Sum(c => char.IsLetterOrDigit(c) ? strong ? 0.55 : 0.5 : 0.22) * size;

    /// <summary>What a card says: its name, how exact its figure is (0: the least card's), what the figure means, whether a button stands.</summary>
    private readonly record struct Said(bool Name, int Figure, bool Means, bool Button)
    {
        public bool Holds(Said other) => (Name || !other.Name) && Figure >= other.Figure && (Means || !other.Means) && (Button || !other.Button);
    }

    /// <summary>Every fault of <paramref name="shown"/>, each with its box; none where the card is right.</summary>
    public static IReadOnlyList<string> Faults(TimeShown shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        List<string> faults = [];
        foreach (var (hidden, bare) in new[] { (false, false), (true, false), (false, true) })
        {
            var ground = hidden ? " without its bar" : bare ? " transparent" : string.Empty;
            var said = new Dictionary<(int Width, int Height), Said>();
            for (var width = Least; width <= Most; width += Step)
            {
                for (var height = Least; height <= Most; height += Step)
                {
                    var barred = !hidden && width >= TimeFrameLayout.PanelWidth && height >= TimeFrameLayout.PanelHeight;
                    var plan = TimeFrameLayout.Lay(shown, width, barred ? height - Band : height, new TimeMeasures(Wide, Edgeless: bare, Barred: barred, Band: barred ? Band : 0));
                    faults.AddRange(plan.Texts.Where(t => !Whole(t)).Select(t => $"{width}x{height}{ground} cuts \"{t.Text}\" ({Wide(t.Text, t.Size, t.Strong):0.##} in {t.Box.Width:0.##})"));
                    var now = Of(shown, plan, barred);
                    said[(width, height)] = now;
                    foreach (var smaller in new[] { (width - Step, height), (width, height - Step) })
                    {
                        if (said.TryGetValue(smaller, out var before) && !now.Holds(before))
                        {
                            faults.Add($"{width}x{height}{ground} says {now}, {smaller} {before}");
                        }
                    }
                }
            }
        }

        return faults;
    }

    /// <summary>[S-21549] Every row in which a wider one calls the card by a shorter name with no more of its words beside it. From 110 wide: under 100 the name has a line of its own.</summary>
    public static IReadOnlyList<string> Shortened(TimeShown shown, bool bare = false)
    {
        ArgumentNullException.ThrowIfNull(shown);
        List<string> faults = [];
        foreach (var height in new[] { 30, 40, 50, 60, 80 })
        {
            (string Name, string Beside) before = (string.Empty, string.Empty);
            for (var width = 110; width <= Most; width++)
            {
                var plan = TimeFrameLayout.Lay(shown, width, height, new TimeMeasures(Wide, Edgeless: bare));
                var now = (Of(TimePart.Name), Of(TimePart.Context));
                if (plan.Texts.All(t => t.Part != TimePart.Sentence) && now.Item1.Length < before.Name.Length && now.Item2.Length <= before.Beside.Length)
                {
                    faults.Add($"{width}x{height} says {now}, one narrower {before}");
                }

                before = now;
                string Of(TimePart part) => string.Concat(plan.Texts.Where(t => t.Part == part).Select(t => t.Text));
            }
        }

        return faults;
    }

    /// <summary>
    /// [S-21512] Every box in which one of <paramref name="phases"/> stands in another form than the first one does: the box alone decides the form,
    /// where the figure, the facts, the strip, the rows and the buttons stand, never the phase or the value of the moment.
    /// </summary>
    public static IReadOnlyList<string> Moves(bool hidden, params IReadOnlyList<(string Phase, Func<int, int, TimeShown> Shown)> phases)
    {
        ArgumentNullException.ThrowIfNull(phases);
        List<string> moves = [];
        for (var width = Least; width <= Most; width += Step)
        {
            for (var height = Least; height <= Most; height += Step)
            {
                var barred = !hidden && width >= TimeFrameLayout.PanelWidth && height >= TimeFrameLayout.PanelHeight;
                var stands = phases.Select(p => Stands(TimeFrameLayout.Lay(p.Shown(width, height), width, barred ? height - Band : height, new TimeMeasures(Wide, Barred: barred, Band: barred ? Band : 0)))).ToList();
                moves.AddRange(phases.Skip(1).Select((p, i) => (p.Phase, At: stands[i + 1])).Where(p => p.At != stands[0]).Select(p => $"{width}x{height} {p.Phase}: {p.At} not {stands[0]}"));
            }
        }

        return moves;
    }

    /// <summary>Where a card's parts stand, with nothing of what they say nor how many rows there are.</summary>
    private static string Stands(TimePlan plan)
    {
        var facts = string.Join(',', plan.Texts.Where(t => t.Part == TimePart.FactLabel).Select(t => $"{t.Box.X}/{t.Box.Y}"));
        var strip = plan.Bars.Where(b => b.Part == TimePart.Strip).Select(b => (double?)b.Box.Y).FirstOrDefault();

        // A row's words are as long as the phase makes them; its figure's step, its height and its buttons are the box's alone.
        if (plan.Form is TimeForm.Row or TimeForm.Thin)
        {
            return $"{plan.Form} {plan.Size} buttons {plan.Buttons.Count}";
        }

        return $"{plan.Form} {plan.Size} facts {facts} strip {strip} foot {plan.Running.Y > 0 || plan.Bars.Any(b => b.Part == TimePart.Foot)} rows {plan.Rows?.Box.X}/{plan.Rows?.Box.Y} buttons {string.Join(',', plan.Buttons.Select(b => b.Box.X))}";
    }

    private static bool Whole(TimeText text) => text.Glyph || text.Wraps || Math.Ceiling(Wide(text.Text, text.Size, text.Strong)) <= text.Box.Width;

    private static Said Of(TimeShown shown, TimePlan plan, bool barred)
    {
        var sentence = plan.Texts.Any(t => t.Part == TimePart.Sentence) || (shown.Says is not null && plan.Texts.Any(t => t.Part == TimePart.Context));
        return new Said(
            sentence || plan.Form == TimeForm.Panel || plan.Texts.Any(t => t.Part == TimePart.Name),
            sentence || plan.Size > 0 || plan.Texts.Any(t => t.Part == TimePart.Figure && t.Text == shown.Short.Text) ? 1 : 0,
            sentence || plan.Texts.Any(t => t.Part is TimePart.Context or TimePart.FactValue or TimePart.StripLabel or TimePart.Sentence),
            plan.Buttons.Count > 0 || (barred && shown.Actions.Count > 0));
    }
}
