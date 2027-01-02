#if DEBUG
using Themia.App.Services;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Shell;
using Themia.Core.Widgets;

namespace Themia.App.Shell.Gallery;

/// <summary>One change a widget's page offers: the setting, what it is changed to, and the change made on a widget.</summary>
internal sealed record SettingsTry(string Setting, string To, Action<WidgetInstance> Do)
{
    /// <summary>What names it among the page's others.</summary>
    public string Id => $"{Setting} -> {To}";

    /// <summary>The setting it is of: one of an ordered list's items (a quote, a phase) stands for all of them.</summary>
    public string Of => SettingsTries.Item.Replace(Setting, "each");
}

/// <summary>
/// [S-24285] Every change a widget's page offers in the state it is in, read from the page's own lines: its module's
/// (<see cref="ModuleHost.MenuLines"/>) and the ones every widget has (<see cref="SelectionPage.LayoutLines"/>, <see cref="SelectionPage.AppearanceLines"/>).
/// A greyed line is no offer. Commands, links and lookups over the network change nothing here and are left out.
/// </summary>
internal static partial class SettingsTries
{
    /// <summary>An ordered list's item in a setting's path.</summary>
    [System.Text.RegularExpressions.GeneratedRegex("«.*?»")]
    internal static partial System.Text.RegularExpressions.Regex Item { get; }

    /// <summary>A long list (time zones, languages) is tried at this many of its values, spread over it.</summary>
    private const int MostValues = 14;

    public static List<SettingsTry> Of(WidgetInstance model, FillChoice appWide, string picture)
    {
        // None there: the card holds that value already (one of its view's states sets it).
        List<SettingsTry> tries = [.. Lines(model).Select(Try)];
        tries.AddRange(Look(model, appWide, picture));
        return [.. tries.DistinctBy(t => t.Id)];
    }

    /// <summary>
    /// [S-25137] The changes of what the module has on the Layout tab, each made on a model it is handed: how the widget is drawn. What it shows
    /// (a place, a device) is not among them, as another one may have nothing to draw on the sample machine.
    /// </summary>
    public static IEnumerable<SettingsTry> Layout(WidgetInstance model) => Lines(model, layoutAlone: true).Select(Try);

    private static SettingsTry Try((string Path, string To, Action Do) line)
        => new(line.Path, line.To, m => Lines(m).FirstOrDefault(o => o.Path == line.Path && o.To == line.To).Do?.Invoke());

    // ---- the module's lines ----------------------------------------------------------------------------------

    private static List<(string Path, string To, Action Do)> Lines(WidgetInstance model, bool layoutAlone = false)
    {
        var found = new List<(string, string, Action)>();
        if (ModuleHost.MenuLines(model.Kind, model.Config, () => { }) is { } menu)
        {
            if (!layoutAlone)
            {
                Walk(menu.Lines, string.Empty, found);
            }

            Walk(menu.StyleLines, string.Empty, found);
        }

        return found;
    }

    internal static void Walk(IEnumerable<SettingsLine> lines, string at, List<(string Path, string To, Action Do)> found)
    {
        foreach (var line in lines.Where(l => !l.Disabled))
        {
            var path = at.Length == 0 ? line.Key : $"{at} › {line.Key}";
            void Add(string to, Action act) => found.Add((path, to, act));
            switch (line)
            {
                case SettingsToggle toggle:
                    Add(toggle.On ? "off" : "on", () => toggle.Set(!toggle.On));
                    break;
                case SettingsChoice choice:
                    foreach (var option in Spread(choice.Options.Where(o => !o.Holds && !o.Disabled)))
                    {
                        Add(option.Text, option.Pick);
                    }

                    break;
                case SettingsRadio radio when !radio.Holds:
                    found.Add((at, radio.Text, radio.Pick));
                    break;
                case SettingsSteps steps:
                    foreach (var stop in Spread(steps.Stops.Where((_, i) => i != steps.At)))
                    {
                        Add(stop.Text, stop.Pick);
                    }

                    break;
                case SettingsSlider slider:
                    foreach (var value in new[] { slider.Min, slider.Max }.Where(v => Math.Abs(v - slider.Value) > 1e-9))
                    {
                        Add(slider.Format(value), () => slider.Set(value));
                    }

                    break;
                case SettingsDuration duration:
                    foreach (var value in new[] { duration.Min, duration.Max }.Where(v => v != duration.Value))
                    {
                        Add(DurationEntry.Format(value, duration.Unit), () => duration.Set(value));
                    }

                    break;
                case SettingsMoment moment:
                    var day = moment.Date?.AddDays(3) ?? (moment.Parts == MomentParts.Time ? null : new DateOnly(2031, 5, 17));
                    var time = moment.Parts == MomentParts.Date ? (TimeOnly?)null : moment.Time?.AddHours(moment.Time.Value.Hour < 12 ? 2 : -2) ?? new TimeOnly(9, 0);
                    Add("another moment", () => moment.Set(day, time));
                    break;
                case SettingsColour colour:
                    Add("#C42B1C", () => colour.Set("#C42B1C"));
                    break;
                case SettingsFill fill:
                    Add("#C42B1C", () => fill.Set(FillChoice.Of("#C42B1C", 1)));
                    break;
                case SettingsIcon icon:
                    Add("a bell", () => icon.Set(Glyphs.Bell));
                    break;
                case SettingsFont font:
                    Add("Georgia", () => font.Set("Georgia"));
                    break;
                case SettingsAsk ask when Accepted(ask.Refuse, ask.Initial) is { } text:
                    Add($"\"{text}\"", () => ask.Done(text));
                    if (ask.AllowEmpty && ask.Initial.Length > 0)
                    {
                        Add("nothing", () => ask.Done(string.Empty));
                    }

                    break;
                case SettingsPrompt prompt when Accepted(prompt.Ask.Refuse, prompt.Ask.Initial) is { } text:
                    Add($"\"{text}\"", () => prompt.Ask.Done(text));
                    break;
                case SettingsTicks ticks:
                    foreach (var tick in Spread(ticks.Lines.Where(t => !t.Disabled)))
                    {
                        found.Add(($"{path} › {tick.Key}", tick.On ? "off" : "on", () => tick.Set(!tick.On)));
                    }

                    break;
                case SettingsSubmenu submenu:
                    Walk(submenu.Lines, submenu.Order is null ? path : $"{(at.Length == 0 ? at : $"{at} › ")}«{line.Key}»", found);
                    break;
            }
        }
    }

    /// <summary>A text the box takes and does not hold: another word, an address, a number.</summary>
    private static string? Accepted(Func<string, string?> refuse, string? held)
        => new[] { "Quince", "https://example.com/quince", "example.com", "42", "C:\\Users\\Public", "MSFT" }.FirstOrDefault(t => t != held && refuse(t) is null);

    private static IEnumerable<T> Spread<T>(IEnumerable<T> values)
    {
        var all = values.ToList();
        return all.Count <= MostValues ? all : Enumerable.Range(0, MostValues).Select(i => all[i * (all.Count - 1) / (MostValues - 1)]);
    }

    // ---- the lines every widget has --------------------------------------------------------------------------

    /// <summary>What the change of what a widget stands on is called.</summary>
    internal const string Background = "Background";

    /// <summary>The Appearance tab's changes, [S-25135] what the widget stands on among them, and its alignment.</summary>
    public static IEnumerable<SettingsTry> Look(WidgetInstance model, FillChoice appWide, string picture)
    {
        var state = new AppState();
        state.Design.Background = appWide.Clone();
        var view = ViewState.Create("check");
        var placed = model.Clone();
        ScratchViews.Place(view, placed);
        state.Views.Add(view);
        var selection = new WidgetSelection();
        selection.Set(view.Id, placed.Id);
        var offer = QuickSet.For(state, selection, view.Id);
        if (!offer.Shows)
        {
            yield break;
        }

        foreach (var line in SelectionPage.LayoutLines(offer, styleLines: false))
        {
            switch (line)
            {
                case LayoutLine.Align:
                    foreach (var align in Enum.GetValues<ContentAlign>().Where(a => a != offer.Align))
                    {
                        yield return new("Alignment", align.ToString(), m => m.Align = align);
                    }

                    break;
            }
        }

        foreach (var (slot, _) in offer.Colours.Where(c => !ColoursCheck.Unseen.ContainsKey((model.Kind.Value, c.Slot.Role))))
        {
            // [S-24919] A colour no theme has. Left out: one no preview state shows, named with why in the colours check.
            yield return new($"Colours: {slot.Label.Text()}", "#B5179E", m => m.Colours = m.Colours.With(slot.Role, ColourPair.Of("#B5179E")));
        }

        foreach (var line in SelectionPage.AppearanceLines(offer))
        {
            switch (line)
            {
                case AppearanceLine.Ground:
                    var ground = offer.Ground == WidgetGround.Transparent ? WidgetGround.Card : WidgetGround.Transparent;
                    yield return new(Background, ground.ToString(), m => m.Background = WidgetGrounds.On(ground, appWide, m.Background));
                    break;
                case AppearanceLine.Background:
                    yield return new("Background colour", "#C42B1C", m => m.Background = offer.Ground == WidgetGround.Card
                        ? FillChoice.Of("#C42B1C", 1) : WidgetGrounds.On(WidgetGround.Transparent, appWide, FillChoice.Of("#C42B1C", 1)));
                    break;
                case AppearanceLine.Items:
                    yield return new("Item background", "#C42B1C", m => m.ItemBackground = FillChoice.Of("#C42B1C", 1));
                    yield return new("Item background", "Transparent", m => m.ItemBackground = FillChoice.Transparent());
                    break;
                case AppearanceLine.ItemText:
                    yield return new("Item text", "#C42B1C", m => m.ItemTextColours = ColourPair.Of("#C42B1C"));
                    break;
                case AppearanceLine.IconTint:
                    yield return new("Icon tint", "#C42B1C", m => m.IconTint = FillChoice.Of("#C42B1C", 1));
                    break;
                case AppearanceLine.TitleFont:
                    yield return new("Title font", "Georgia", m => m.TitleFont = "Georgia");
                    break;
                case AppearanceLine.TitleColour:
                    yield return new("Title colour", "#B5179E", m => m.TitleColours = ColourPair.Of("#B5179E"));
                    break;
                case AppearanceLine.TitleButtons:
                    yield return new("Show buttons on hover", "on", m => m.TitleButtonsOnHover = true);
                    break;
                case AppearanceLine.Fade:
                    yield return new("Fade when not used", "never", m => m.NeverFades = true);
                    break;
                case AppearanceLine.Image:
                    yield return new("Background image", "a picture", m => m.BackgroundImage = picture);
                    break;
                case AppearanceLine.ImageOpacity:
                    yield return new("Image opacity", "30%", m => m.BackgroundImageOpacity = 0.3);
                    break;
                case AppearanceLine.Scale:
                    yield return new("Scale", "150%", m => m.Scale = 1.5);
                    yield return new("Scale", "75%", m => m.Scale = 0.75);
                    break;
            }
        }
    }
}
#endif
