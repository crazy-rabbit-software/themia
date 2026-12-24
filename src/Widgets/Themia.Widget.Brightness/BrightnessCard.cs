using Themia.App.Services.Brightness;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.Brightness;

/// <summary>[S-21011] A screen on the card: its device, its own name ("Built-in", "Monitor") and its level.</summary>
public sealed record ShownScreen(string Device, string Name, string Short, int Level);

/// <summary>[S-21012] What goes with a screen's light: the battery while the PC runs on it, night light while it is on; null: no row.</summary>
/// <param name="Battery">Its charge and the time it lasts, as far as Windows says them.</param>
/// <param name="Night">Night light's reading.</param>
/// <param name="Now">The time it is: "since 07:30" is said only within the day it was.</param>
public sealed record BrightnessFacts(BatteryPower? Battery = null, ToggleReading? Night = null, DateTimeOffset Now = default);

/// <summary>[S-21010] What a brightness card shows, whatever its size.</summary>
/// <param name="Pending">The screens have not been looked at yet.</param>
/// <param name="Screens">The screens it can dim, its own first.</param>
/// <param name="OnlyOwn">Whether it dims only the screen it is on: then it has one slider and says no other screen.</param>
public sealed record ShownBrightness(bool Pending, IReadOnlyList<ShownScreen> Screens, bool OnlyOwn, BrightnessFacts Facts);

/// <summary>
/// [S-21010] The brightness card's arrangement: the level's card (<see cref="LevelCard"/>), then a line for every other screen, then the
/// battery and night light. Pure.
/// </summary>
public static class BrightnessCard
{
    /// <summary>The names of its rows of facts: under the first screen, and in the right half.</summary>
    public const int Under = 0, Beside = 1;

    /// <summary>The screens a card dims, its own (or the first) first, with their names in Windows' order.</summary>
    public static IReadOnlyList<ShownScreen> Screens(IReadOnlyList<BrightnessDisplay> displays, string? own, BrightnessScreens screens, Func<BrightnessDisplay, int> level)
    {
        ArgumentNullException.ThrowIfNull(level);
        if (BrightnessRules.Shown(displays, own, screens) is not { } first)
        {
            return [];
        }

        var monitors = 0;
        (string Name, string Short) Named(BrightnessDisplay display)
        {
            if (display.Path == BrightnessPath.BuiltIn)
            {
                return (BrightnessStr.Brightness_BuiltIn.Text(), BrightnessStr.Brightness_BuiltInShort.Text());
            }

            monitors++;
            return (monitors == 1 ? BrightnessStr.Brightness_Monitor.Text() : BrightnessStr.Brightness_MonitorNumber.Format(("number", monitors)), LocaleFormat.Integer(monitors));
        }

        List<ShownScreen> named = [.. displays.Select(d => (d.Device, Named: Named(d), Level: level(d))).Select(d => new ShownScreen(d.Device, d.Named.Name, d.Named.Short, d.Level))];
        return screens == BrightnessScreens.ThisDisplay
            ? [.. named.Where(s => s.Device == first.Device)]
            : [.. named.Where(s => s.Device == first.Device), .. named.Where(s => s.Device != first.Device)];
    }

    /// <summary>[S-21012] Whether a card of this size has room for a row of facts with <paramref name="screens"/> on it: what it reads them for.</summary>
    public static bool HasRows(double width, double height, int screens)
    {
        var form = LevelCard.Shape(width, height);
        if (screens == 0 || !LevelCard.HoldsRows(form, width))
        {
            return false;
        }

        if (form == CardForm.Halves)
        {
            return screens == 1 || FactRows.Count(1, height - CardForms.Head - LevelCard.Foot) > 0;
        }

        var block = form == CardForm.Block;
        var (lines, end) = Lines(block, height, screens - 1);
        return lines == screens - 1 && FactRows.Count(1, height - end - LevelCard.Foot) > 0;
    }

    /// <summary>[S-4445] What the card says where no screen can be dimmed (null: one can, or they have not been looked at): the message base's, its reason a ladder of wordings.</summary>
    public static ItemListState? State(ShownBrightness shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        return shown.Pending || shown.Screens.Count > 0 ? null
            : new ItemListState(StatusKind.Empty, (shown.OnlyOwn ? BrightnessStr.Panels_Brightness_OwnNone : BrightnessStr.Panels_Brightness_None).Text())
            {
                Shorter = [BrightnessStr.Brightness_NoScreenToDim.Text(), BrightnessStr.Brightness_NoScreen.Text()],
            };
    }

    /// <summary>The card of the screens there are, or of ones not looked at yet.</summary>
    public static LevelPlan Of(double width, double height, TextWidth wide, bool bare, ShownBrightness shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        var said = Said(shown.Screens.FirstOrDefault(), BrightnessStr.Panels_Brightness_Label.Text(), BrightnessStr.Brightness_Screen.Text(), shown);
        var form = LevelCard.Form(width, height, said, wide, bare);
        if (form == CardForm.Halves)
        {
            return Wide(width, height, wide, bare, shown, said);
        }

        if (shown.Pending || form is CardForm.Strip or CardForm.Line or CardForm.Stack)
        {
            return new LevelPlan([LevelCard.First(form, width, height, said, wide, bare)], [], []);
        }

        var others = shown.Screens.Skip(1).ToList();

        var block = form == CardForm.Block;
        var (lines, end) = Lines(block, height, others.Count);
        var levels = new List<LevelPart> { LevelCard.First(form, width, height, At(said, shown.Screens, lines), wide, bare) };
        for (var i = 0; i < lines; i++)
        {
            levels.Add(LevelCard.Line(0, Start(block) + (i * CardForms.Head), width, Said(others[i], others[i].Name, others[i].Short, shown), wide, bare));
        }

        var facts = Facts(shown.Facts, width).ToList();
        var count = lines == others.Count && LevelCard.HoldsRows(form, width) ? FactRows.Count(facts.Count, height - end - LevelCard.Foot) : 0;
        return new LevelPlan(levels, [], [.. Rows(Under, 0, end, width, facts, count, wide, bare)]);
    }

    /// <summary>[S-21011] Two halves: the first screen left, the others right, a fact under each. The right one is empty with one screen and no fact: a slider never moves because the PC is unplugged.</summary>
    private static LevelPlan Wide(double width, double height, TextWidth wide, bool bare, ShownBrightness shown, LevelSaid said)
    {
        var (left, right) = CardForms.Halves(width, height, bare);
        var top = LevelCard.Top(height);
        if (shown.Pending)
        {
            return new LevelPlan([LevelCard.Line(0, top, left.Width, said, wide, bare)], [], []);
        }

        var others = shown.Screens.Skip(1).ToList();
        var facts = Facts(shown.Facts, right.Width).ToList();

        // One at least: a card a little lower than a line has it as the first screen's.
        var lines = Math.Min(others.Count, Math.Max(1, (int)Math.Floor(height / CardForms.Head)));
        var first = LevelCard.Line(0, top, left.Width, At(said, shown.Screens, lines), wide, bare);
        if (others.Count == 0)
        {
            var from = CardForms.HalfTop + top;
            var stand = FactRows.Count(facts.Count, height - from);
            return new LevelPlan([first], [], [.. Rows(Beside, right.X, from, right.Width, facts, stand, wide, bare)]);
        }

        var levels = new List<LevelPart> { first };
        levels.AddRange(others.Take(lines).Select((s, i) => LevelCard.Line(right.X, top + (i * CardForms.Head), right.Width, Said(s, s.Name, s.Short, shown), wide, bare)));
        var rows = new List<LevelRows>();
        if (facts.Count > 0 && FactRows.Count(1, height - CardForms.Head - LevelCard.Foot) > 0)
        {
            rows.AddRange(Rows(Under, 0, CardForms.Head, left.Width, facts, 1, wide, bare));
        }

        var foot = others.Count * CardForms.Head;
        if (facts.Count > 1 && FactRows.Count(1, height - foot - LevelCard.Foot) > 0)
        {
            rows.AddRange(Rows(Beside, right.X, foot, right.Width, facts.Skip(1), 1, wide, bare));
        }

        return new LevelPlan(levels, [], rows);
    }

    private static double Start(bool block) => block ? LevelCard.BlockNext : CardForms.Head;

    /// <summary>How many of the <paramref name="others"/> stand on a line of their own under the first, and where the part under them starts.</summary>
    private static (int Lines, double End) Lines(bool block, double height, int others)
    {
        var lines = Math.Clamp((int)Math.Floor((height - Start(block) + (block ? CardForms.Of(8) : 0)) / CardForms.Head), 0, others);
        return (lines, lines > 0 ? Start(block) + (lines * CardForms.Head) : block ? LevelCard.BlockFoot : CardForms.Head);
    }

    private static LevelSaid Said(ShownScreen? screen, string name, string brief, ShownBrightness shown)
    {
        var state = shown.Pending ? LevelState.Pending : LevelState.Set;
        var level = Math.Clamp(screen?.Level ?? 0, 0, 100);
        return new LevelSaid(name, brief, state, level, Percent(level), Percent(100));
    }

    /// <summary>The first screen's level with its context; whether that stands is measured with the other level at its widest.</summary>
    private static LevelSaid At(LevelSaid said, IReadOnlyList<ShownScreen> screens, int lines)
        => said with { Context = Context(screens, lines), ContextWidest = screens.Count == 2 && lines == 0 ? OtherLevel(screens[1].Name, 100) : string.Empty };

    private static string OtherLevel(string screen, double level) => BrightnessStr.Brightness_OtherLevel.Format(("screen", screen), ("level", Percent(level)));

    private static string Percent(double level) => Formatting.Percent(level / 100);

    /// <summary>
    /// [S-21011] The words after the name: which screen this slider is where each has its own; else what the others with no line (all but
    /// <paramref name="lines"/>) stand at: the other one's level, how many there are where all are alike, or how many others.
    /// </summary>
    private static string Context(IReadOnlyList<ShownScreen> screens, int lines)
    {
        if (screens.Count < 2)
        {
            return string.Empty;
        }

        if (lines == screens.Count - 1)
        {
            return screens[0].Name;
        }

        if (screens.All(s => s.Level == screens[0].Level))
        {
            return BrightnessStr.Brightness_Screens.Plural(screens.Count);
        }

        return screens.Count > 2 ? BrightnessStr.Brightness_Others.Plural(screens.Count - 1 - lines)
            : OtherLevel(screens[1].Name, screens[1].Level);
    }

    /// <summary>
    /// [S-21012] The rows <paramref name="facts"/> take <paramref name="places"/> for, the first of them first, that stand whole: one whose shortest
    /// wording does not fit beside its name goes. The places are counted before, so no row moves into the place of one that a wider card shows.
    /// </summary>
    private static IEnumerable<LevelRows> Rows(int key, double x, double y, double width, IEnumerable<FactRow> facts, int places, TextWidth wide, bool bare)
    {
        var room = width - (2 * CardForms.Side(bare)) - FamilySpace.ColumnGap;
        FactRow[] whole = [.. facts.Take(places).Where(r => r.Names.Min(n => wide(n, FamilyType.Body)) + r.Values.Min(v => wide(v.Text, FamilyType.Body)) <= room)];
        if (whole.Length > 0)
        {
            yield return new LevelRows(key, new GraphBox(x, y, width, whole.Length * CardForms.Row), whole);
        }
    }

    /// <summary>
    /// [S-21012] The battery in words, the longest first: its charge with the time it lasts, so a narrower card drops the time and never says another
    /// thing under the same name. One of the two alone where Windows has no other.
    /// </summary>
    private static FactValue[] Battery(string charge, string left)
    {
        if (left.Length == 0)
        {
            return [FactValue.Figure(charge)];
        }

        var lasts = BrightnessStr.Brightness_BatteryLeft.Format(("time", left));
        if (charge.Length == 0)
        {
            return [FactValue.Of(lasts, left), FactValue.Plain(left)];
        }

        var figure = FactValue.Figure(charge);
        return [FactValue.Of($"{charge} · {lasts}", figure.Pieces[0].Text, left), FactValue.Of($"{charge} · {left}", figure.Pieces[0].Text, left), figure];
    }

    /// <summary>[S-21012] The rows: the battery while the PC runs on it, night light and since when while it is on.</summary>
    private static IEnumerable<FactRow> Facts(BrightnessFacts facts, double width)
    {
        if (facts.Battery is { HasBattery: true, OnMains: false } power)
        {
            var (charge, left) = (power.Percent is { } percent ? Percent(percent) : string.Empty, power.Remaining is { } time ? Formatting.Duration(time) : string.Empty);
            if (charge.Length + left.Length > 0)
            {
                yield return new FactRow(BrightnessStr.Brightness_Battery.Text(), Battery(charge, left));
            }
        }

        if (facts.Night is { On: true, Block: ToggleBlock.None } night)
        {
            var warm = FactValue.Plain(BrightnessStr.Brightness_Warm.Text());
            FactValue[] says = night.Detail?.Since is { } since && facts.Now - since is { TotalHours: >= 0 and < 24 } && width >= CardForms.Of(260)
                ? [FactValue.Plain(BrightnessStr.Brightness_WarmSince.Format(("time", LocaleFormat.Time(Strings.Current, since.LocalDateTime)))), warm]
                : [warm];
            yield return new FactRow(QuickToggleRules.Name(Strings.Current, QuickToggle.NightLight), says) { Shorter = [BrightnessStr.Brightness_Night.Text()] };
        }
    }
}
