using Themia.Core.Settings;

namespace Themia.Sdk.WinUI;

/// <summary>
/// [S-3731] An inline slider on the selection's page (a fill's Opacity, the card's Scale, a widget's
/// own number set by feel): one 32-DIP line of its words, the slider and the value as
/// <see cref="Format"/> writes it. While it is dragged the value is only previewed
/// (<see cref="Preview"/>: the line's words, and the widgets where the line says how); the release
/// stores it once (<see cref="Commit"/>). A key steps it and stores each step. The rules are here, so
/// a module's tests can drag one without a window.
/// </summary>
public sealed class MenuSlider
{
    /// <summary>The most steps a double counts one by one (2^53): past them it holds nothing as fine as the grain.</summary>
    private const double WholeSteps = 9007199254740992;

    /// <summary>Under this a double has ten decimals to round to.</summary>
    private const double TenPlaces = 100000;

    private readonly Func<double, string> _format;
    private readonly Action<double> _set;
    private readonly Action<double?>? _preview;

    /// <param name="value">What it holds now; null for a selection whose values differ (it stands at <paramref name="min"/>, its words a dash).</param>
    /// <param name="min">The lowest value.</param>
    /// <param name="max">The highest value.</param>
    /// <param name="step">What − and +, a key or a notch moves it by.</param>
    /// <param name="format">How a value is written at the line's end.</param>
    /// <param name="set">Stores a value (and saves): called once per release or key step, never for the value that holds.</param>
    /// <param name="preview">Shows a value without storing it while it is dragged, then null when the drag ends; none for a line that only previews its words.</param>
    /// <param name="grain">[S-20466] What every value is rounded to, from <paramref name="min"/>; null for <paramref name="step"/>.</param>
    public MenuSlider(double? value, double min, double max, double step, Func<double, string> format, Action<double> set, Action<double?>? preview = null, double? grain = null)
    {
        ArgumentNullException.ThrowIfNull(format);
        ArgumentNullException.ThrowIfNull(set);
        if (!(step > 0) || !((grain ?? step) > 0) || !(max >= min) || !double.IsFinite(min) || !double.IsFinite(max))
        {
            throw new ArgumentOutOfRangeException(nameof(step), "a slider needs a positive step and min ≤ max");
        }

        Min = min;
        Max = max;
        Step = step;
        Grain = grain ?? step;
        _format = format;
        _set = set;
        _preview = preview;
        Value = value is { } v ? Snap(v) : null;
    }

    /// <summary>What it holds, on its grain; null while the selection's values differ.</summary>
    public double? Value { get; }

    public double Min { get; }

    public double Max { get; }

    public double Step { get; }

    /// <summary>[S-20466] What a value is rounded to: the step, or finer.</summary>
    public double Grain { get; }

    /// <summary>[S-20465] The box of <paramref name="line"/> as a page works it: at no value while the selected widgets differ.</summary>
    public static MenuSlider Of(SettingsSlider line)
    {
        ArgumentNullException.ThrowIfNull(line);
        return new MenuSlider(line.Held, line.Min, line.Max, line.Step, line.Format, line.Set, grain: line.Grain);
    }

    /// <summary>A value as the line writes it.</summary>
    public string Format(double value) => _format(Snap(value));

    /// <summary>Inside the range and on the grain from <see cref="Min"/>; anything not a number is <see cref="Min"/>.</summary>
    public double Snap(double value)
    {
        if (!double.IsFinite(value))
        {
            return Min;
        }

        var inside = Math.Clamp(value, Min, Max);
        var steps = Math.Round((inside - Min) / Grain, MidpointRounding.AwayFromZero);
        if (steps >= WholeSteps)
        {
            return inside;
        }

        // A grain that is a part of one (0.05, 0.00000001) divides, so the value is the nearest there is to what was typed.
        var parts = Math.Round(1 / Grain);
        var stepped = Math.Clamp(Min + (parts >= 1 && Math.Abs((parts * Grain) - 1) < 1e-9 ? steps / parts : steps * Grain), Min, Max);

        // Rounded to 10 places so 0.9 is 0.9 and a stored value compares equal to the step it is.
        return Math.Abs(stepped) < TenPlaces ? Math.Round(stepped, 10) : stepped;
    }

    /// <summary>While it is dragged: show <paramref name="value"/> (snapped) without storing it.</summary>
    public void Preview(double value) => _preview?.Invoke(Snap(value));

    /// <summary>
    /// The drag's release or a key's step: store <paramref name="value"/> (snapped) unless it is what
    /// holds, then end the preview. True when it stored.
    /// </summary>
    public bool Commit(double value)
    {
        var snapped = Snap(value);
        var changed = Value is not { } held || Math.Abs(held - snapped) > Grain / 1000;
        if (changed)
        {
            _set(snapped);
        }

        _preview?.Invoke(null);
        return changed;
    }

    /// <summary>A drag that ended without a release that counts (the pointer taken away): nothing stored, the preview ended.</summary>
    public void Cancel() => _preview?.Invoke(null);

    /// <summary>
    /// [S-2361] This box as drawn, its store and its preview bound late: they are those of <paramref name="live"/>'s box (the
    /// newest model's row of the same key), nothing where there is none; a preview still ends there ([S-24824]).
    /// </summary>
    internal MenuSlider Rebound(Func<MenuSlider?> live)
    {
        ArgumentNullException.ThrowIfNull(live);
        return new MenuSlider(Value, Min, Max, Step, _format, v => live()?.Commit(v), _preview is null ? null : v =>
        {
            if (v is { } shown)
            {
                live()?.Preview(shown);
            }
            else
            {
                (live() ?? this).Cancel();
            }
        }, Grain);
    }
}
