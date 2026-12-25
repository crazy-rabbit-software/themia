using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Widget.ScreenTimeApps;

/// <summary>[S-22661] One app of the period.</summary>
/// <param name="Time">"7h 40m".</param>
/// <param name="Tip">"Figma, 1h 49m".</param>
public sealed record ScreenTimeAppsApp(string Key, string Name, string? Path, long Seconds, string Time, string Tip)
{
    /// <summary>[S-22691] What it is drawn in (<c>#RRGGBB</c>), its icon's; null while that is read: the glyph's grey.</summary>
    public string? Colour { get; init; }
}

/// <summary>
/// [S-22661] What the screen-time apps say and draw: the period's whole time in the title bar, its apps busiest first in the body, in the
/// style. Pure.
/// </summary>
/// <param name="Apps">Every app of the period, busiest first.</param>
/// <param name="Total">All their time together.</param>
/// <param name="Reasons">Why there are none, longest first; empty while there are.</param>
/// <param name="Longest">The widest an app's time gets in the period: what the bars leave room for, whatever the time is.</param>
public sealed record ScreenTimeAppsFacts(IReadOnlyList<ScreenTimeAppsApp> Apps, long Total, IReadOnlyList<string> Reasons, string Longest)
{
    /// <summary>[S-22662] A row of the bars, from the field's top; with room over they are as much higher as this lets them.</summary>
    public const double Row = 30, MostRow = 40;

    /// <summary>[S-22662] From this field's width on a time stands at the bars' ends.</summary>
    public const double TimedFrom = 200;

    /// <summary>[S-22663] The columns stand at least this far apart, and there are never more.</summary>
    public const double Column = 27;

    public const int MostColumns = 10;

    /// <summary>[S-22664] The apps that have a part of their own in a split bar, gauge or areas; the others are one part.</summary>
    public const int Parted = 7;

    /// <summary>[S-22663] The icons at the foot with the gap over them, in a field that is high enough.</summary>
    private const double Foot = FamilyShape.Icon + FamilySpace.S1, FootFrom = 3 * FamilyShape.Icon;

    /// <summary>The widget's name, then its short one.</summary>
    public static IReadOnlyList<string> Titles => [ScreenTimeAppsStr.ScreenTimeApps_Label.Text(), ScreenTimeAppsStr.ScreenTimeApps_Short.Text()];

    /// <summary>
    /// The list of <paramref name="period"/> from the history; <paramref name="pinned"/>: the day stepped back to, null for today.
    /// <paramref name="colours"/>: the colours of apps, busiest first, by their keys ([S-22691]).
    /// </summary>
    public static ScreenTimeAppsFacts Of(
        IScreenTimeSource? source, ScreenTimePeriod period, string? pinned, Func<IReadOnlyList<ScreenTimeApp>, IReadOnlyDictionary<string, string>>? colours = null)
    {
        var longest = ScreenTimeRules.Length((ScreenTimeRules.RangeLength(ScreenTimeRules.ClampPeriod(period)) - 1) * 24L * 3600 + ScreenTimeRules.FullDay);
        if (source is null)
        {
            return new([], 0, [Str.WidgetsC_ScreenTime_Recorded.Text(), Str.WidgetsC_ScreenTime_NotRecorded.Text(), Str.Message_Off.Text()], longest);
        }

        var data = ScreenTimeData.Build(source, period, pinned);
        List<ScreenTimeApp> used = [.. data.Apps.Where(a => a.Seconds > 0)];
        var drawn = colours?.Invoke(used);
        List<ScreenTimeAppsApp> apps = [.. used.Select(a => App(a) with { Colour = drawn?.GetValueOrDefault(a.App) })];
        return apps.Count > 0 ? new(apps, data.Total, [], longest)
            : new([], 0, [(data.Window ? Str.WidgetsC_ScreenTime_NoActivityPeriod : Str.Screentime_NoActivity).Text(), Str.Screentime_NoActivity.Text()], longest);
    }

    private static ScreenTimeAppsApp App(ScreenTimeApp app)
    {
        var time = ScreenTimeRules.Length(app.Seconds);
        return new(app.App, app.Name, app.Path, app.Seconds, time, Str.WidgetsC_ScreenTime_PeriodTotal.Format(("period", app.Name), ("value", time)));
    }

    /// <summary>The whole time, held at its widest.</summary>
    public MeterWord Figure => Reasons.Count > 0 ? new("--") : new(ScreenTimeRules.Length(Total), Held: Longest);

    /// <summary>
    /// The card in <paramref name="style"/>. <paramref name="pointed"/>, <paramref name="picked"/>: the apps of the view's links; the others step back
    /// ([S-11902]). <paramref name="ruler"/> measures what a time needs.
    /// </summary>
    public MeterFacts Card(ScreenTimeAppsStyle style, string? pointed, string? picked, MeterRuler ruler)
    {
        ArgumentNullException.ThrowIfNull(ruler);
        var facts = new MeterFacts(Titles[0], Figure) { ShortTitles = [.. Titles.Skip(1)] };
        if (Reasons.Count > 0)
        {
            return facts with { Bare = true, Contexts = [.. Reasons.Select(MeterWording.FromString)], Tooltip = Reasons[0] };
        }

        var keys = Apps.Select(a => a.Key).ToHashSet(StringComparer.Ordinal);
        var (at, on) = (LinkEmphasis.Shown(pointed, keys), LinkEmphasis.Shown(picked, keys));
        double Lit(string key) => LinkEmphasis.Strength(key, at, on);
        return facts with
        {
            Picture = new MeterMarks((w, h) => style switch
            {
                ScreenTimeAppsStyle.Columns => Columns(w, h, Lit),
                ScreenTimeAppsStyle.Split => Split(w, h, Lit),
                ScreenTimeAppsStyle.Gauge => Gauge(w, h, Lit),
                ScreenTimeAppsStyle.Areas => Areas(w, h, Lit),
                _ => Bars(w, h, Math.Ceiling(ruler(Longest, MeterStep.BodyStrong)), Lit),
            }),
        };
    }

    /// <summary>[S-22662] An app a row, as many as stand whole: its icon, its bar against the busiest one's, and where there is room its time.</summary>
    public IReadOnlyList<MeterMark> Bars(double width, double height, double timed, Func<string, double> lit)
    {
        ArgumentNullException.ThrowIfNull(lit);
        var count = Math.Clamp((int)Math.Round(height / Row), 1, Apps.Count);
        var pitch = Math.Min(MostRow, height / count);
        var thick = Math.Max(1, Math.Round(Math.Min(FamilySpace.S6, pitch * 0.6)));
        var icon = Math.Min(FamilyShape.Icon, Math.Floor(pitch));
        var from = icon + FamilySpace.GlyphGap;

        // A field with no room for a bar beside the icon has the bar.
        var pictured = width - from >= icon;
        from = pictured ? from : 0;
        var room = width - from - (width >= TimedFrom ? timed + FamilySpace.S2 : 0);
        var marks = new List<MeterMark>();
        for (var i = 0; i < count; i++)
        {
            var (app, top) = (Apps[i], i * pitch);
            var strength = lit(app.Key);
            if (pictured)
            {
                marks.Add(new MeterIcon(new(0, Math.Round(top + ((pitch - icon) / 2)), icon, icon), app.Path));
            }

            marks.Add(new MeterFill(
                new(from, Math.Round(top + ((pitch - thick) / 2)), Math.Max(FamilyShape.Stroke, Math.Round(room * app.Seconds / Apps[0].Seconds)), thick),
                ColourRole.TextSecondary, strength, MeterMarkLayout.Thick) { Colour = app.Colour });
            if (width >= TimedFrom)
            {
                marks.Add(new MeterName(new(width - timed, top, timed, pitch), app.Time, MeterStep.BodyStrong, AtEnd: true));
            }
        }

        return [.. marks, .. Apps.Take(count).Select((app, i) => new MeterTarget(new(0, i * pitch, width, pitch), app.Key, app.Tip))];
    }

    /// <summary>[S-22663] The apps' bars side by side, each over its icon.</summary>
    public IReadOnlyList<MeterMark> Columns(double width, double height, Func<string, double> lit)
    {
        ArgumentNullException.ThrowIfNull(lit);
        var count = Math.Clamp((int)Math.Floor((width + MeterMarkLayout.Gap) / Column), 1, Math.Min(MostColumns, Apps.Count));
        var foot = height >= FootFrom ? height - Foot : height;
        var marks = new List<MeterMark>();
        var targets = new List<MeterMark>();
        for (var i = 0; i < count; i++)
        {
            var (app, slot) = (Apps[i], MeterMarkLayout.Slot(i, count, width, MeterMarkLayout.Gap));
            var high = Math.Max(FamilyShape.Stroke, Math.Round(foot * app.Seconds / Apps[0].Seconds));
            marks.Add(new MeterFill(new(slot.From, foot - high, slot.Length, high), ColourRole.TextSecondary, lit(app.Key), MeterMarkLayout.Radius) { Colour = app.Colour });
            Under(marks, app, slot, height, foot);
            targets.Add(new MeterTarget(new(slot.From, 0, slot.Length, height), app.Key, app.Tip));
        }

        return [.. marks, .. targets];
    }

    /// <summary>An app's icon at the foot, under what is its; none where it would stand wider than that.</summary>
    private static void Under(List<MeterMark> marks, ScreenTimeAppsApp app, (double From, double Length) slot, double height, double foot)
    {
        if (foot < height && slot.Length >= FamilyShape.Icon)
        {
            marks.Add(new MeterIcon(new(Math.Round(slot.From + ((slot.Length - FamilyShape.Icon) / 2)), height - FamilyShape.Icon, FamilyShape.Icon, FamilyShape.Icon), app.Path));
        }
    }

    /// <summary>[S-22664] The parts of a whole: the busiest apps, then what is left of the period as one.</summary>
    private (IReadOnlyList<ScreenTimeAppsApp> Apps, IReadOnlyList<double> Values) Parts()
    {
        List<ScreenTimeAppsApp> named = [.. Apps.Take(Apps.Count == Parted + 1 ? Parted + 1 : Parted)];
        var rest = Total - named.Sum(a => a.Seconds);
        return (named, [.. named.Select(a => (double)a.Seconds), .. rest > 0 ? new double[] { rest } : []]);
    }

    /// <summary>What a part is filled with: an app its own colour, the rest of the apps the track.</summary>
    private static (ColourRole Role, string? Colour, double Strength) Shade(IReadOnlyList<ScreenTimeAppsApp> apps, int i, Func<string, double> lit)
        => i < apps.Count ? (ColourRole.TextSecondary, apps[i].Colour, lit(apps[i].Key)) : (ColourRole.Track, null, 1);

    /// <summary>[S-22664] One thick bar split by app, the icons under the parts that are wide enough for one.</summary>
    public IReadOnlyList<MeterMark> Split(double width, double height, Func<string, double> lit)
    {
        ArgumentNullException.ThrowIfNull(lit);
        var (apps, values) = Parts();
        var marks = new List<MeterMark>();
        var targets = new List<MeterMark>();
        var slots = MeterMarkLayout.Split(values, width, MeterMarkLayout.Close);
        var foot = height >= FootFrom && Math.Round(slots[0].Length) >= FamilyShape.Icon ? height - Foot : height;
        for (var i = 0; i < slots.Count; i++)
        {
            var (from, to) = (Math.Round(slots[i].From), Math.Round(slots[i].From + slots[i].Length));
            if (to - from < 1)
            {
                continue;
            }

            var slot = (From: from, Length: to - from);
            var (role, colour, strength) = Shade(apps, i, lit);
            marks.Add(new MeterFill(new(slot.From, 0, slot.Length, foot), role, strength, MeterMarkLayout.Thick) { Colour = colour });
            if (i < apps.Count)
            {
                Under(marks, apps[i], slot, height, foot);
                targets.Add(new MeterTarget(new(slot.From, 0, slot.Length, height), apps[i].Key, apps[i].Tip));
            }
        }

        return [.. marks, .. targets];
    }

    /// <summary>[S-22665] The system widgets' gauge band split by app.</summary>
    public IReadOnlyList<MeterMark> Gauge(double width, double height, Func<string, double> lit)
    {
        ArgumentNullException.ThrowIfNull(lit);
        if (width < FamilySpace.S4 || height < FamilySpace.S4)
        {
            return Split(width, height, lit);
        }

        var (apps, values) = Parts();
        var arch = MeterLayout.Band(new(0, 0, width, height));
        var length = Math.Max(1, MeterArches.Length(arch));
        var slots = MeterMarkLayout.Split(values, length, MeterMarkLayout.Close);
        var marks = new List<MeterMark>();
        var targets = new List<MeterMark>();
        for (var i = 0; i < slots.Count; i++)
        {
            var (role, colour, strength) = Shade(apps, i, lit);
            var last = i == slots.Count - 1;
            var band = new MeterBand(arch, i == 0 ? 0 : slots[i].From / length, last ? 1 : (slots[i].From + slots[i].Length) / length, role, strength) { Colour = colour };
            marks.Add(band);
            if (i < apps.Count)
            {
                targets.Add(new MeterTarget(arch.Box, apps[i].Key, apps[i].Tip) { Along = band with { Role = ColourRole.Clear, Colour = null, Strength = 1 } });
            }
        }

        return [.. marks, .. targets];
    }

    /// <summary>[S-22666] An area an app, as large as its part of the period, over the whole field.</summary>
    public IReadOnlyList<MeterMark> Areas(double width, double height, Func<string, double> lit)
    {
        ArgumentNullException.ThrowIfNull(lit);
        var (apps, values) = Parts();
        var boxes = ScreenTimeAppsAreas.Of(values, width, height, MeterMarkLayout.Close);
        var marks = new List<MeterMark>();
        var targets = new List<MeterMark>();
        for (var i = 0; i < boxes.Count; i++)
        {
            if (boxes[i].Width < 1 || boxes[i].Height < 1)
            {
                continue;
            }

            var (role, colour, strength) = Shade(apps, i, lit);
            marks.Add(new MeterFill(boxes[i], role, strength, MeterMarkLayout.Thick) { Colour = colour });
            if (i < apps.Count)
            {
                targets.Add(new MeterTarget(boxes[i], apps[i].Key, apps[i].Tip));
            }
        }

        return [.. marks, .. targets];
    }
}

/// <summary>[S-22666] A box split into areas as large as their values, each as near a square as its row lets it. Pure.</summary>
public static class ScreenTimeAppsAreas
{
    /// <param name="values">The largest first, the last perhaps larger again (what is left).</param>
    /// <param name="gap">Between two areas.</param>
    public static IReadOnlyList<GraphBox> Of(IReadOnlyList<double> values, double width, double height, double gap)
    {
        ArgumentNullException.ThrowIfNull(values);
        var boxes = new List<GraphBox>();
        var sum = Math.Max(1e-9, values.Sum());

        // The gaps belong to the areas until they are cut off at their far sides, so the last ones end at the field's edges.
        var (x, y, w, h) = (0.0, 0.0, width + gap, height + gap);
        var scale = w * h / sum;
        for (var i = 0; i < values.Count;)
        {
            var side = Math.Min(w, h);
            var count = 1;
            while (i + count < values.Count && Worst(values, i, count + 1, side, scale) <= Worst(values, i, count, side, scale))
            {
                count++;
            }

            var area = values.Skip(i).Take(count).Sum() * scale;
            var deep = i + count == values.Count ? Math.Max(w, h) : area / side;
            var at = 0.0;
            for (var k = i; k < i + count; k++)
            {
                var part = side * values[k] * scale / area;
                boxes.Add(w >= h ? Cut(x, y + at, deep, part, gap) : Cut(x + at, y, part, deep, gap));
                at += part;
            }

            (x, y, w, h) = w >= h ? (x + deep, y, w - deep, h) : (x, y + deep, w, h - deep);
            i += count;
        }

        return boxes;
    }

    /// <summary>On whole DIPs, the gap taken off; without a side where nothing is left.</summary>
    private static GraphBox Cut(double x, double y, double width, double height, double gap)
    {
        var (left, top) = (Math.Round(x), Math.Round(y));
        return new(left, top, Math.Max(0, Math.Round(x + width) - left - gap), Math.Max(0, Math.Round(y + height) - top - gap));
    }

    /// <summary>The longest a side is against the other among <paramref name="count"/> areas laid along <paramref name="side"/>.</summary>
    private static double Worst(IReadOnlyList<double> values, int from, int count, double side, double scale)
    {
        var area = values.Skip(from).Take(count).Sum() * scale;
        var deep = area / side;
        return values.Skip(from).Take(count).Max(v =>
        {
            var part = v * scale / Math.Max(1e-9, deep);
            return Math.Max(part / Math.Max(1e-9, deep), deep / Math.Max(1e-9, part));
        });
    }
}
