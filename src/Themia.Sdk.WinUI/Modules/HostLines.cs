using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Sync;
using Themia.Sdk.WinUI.Items;

namespace Themia.Sdk.WinUI;

/// <summary>
/// The lines of a widget's page no module writes: they follow from what its config is and its descriptor says, the same on every
/// such kind, after the module's own.
/// </summary>
public static class HostLines
{
    /// <summary>[S-23400] What the key of every source's line starts with.</summary>
    public const string SourceKey = "source/";

    /// <summary>
    /// [S-23400] A source's links, each a line of its own ([S-2318]: an action with nothing else to say is its button alone, no card): the
    /// service by its name, then the licence where its terms ask for one. Its tooltip is the address it opens.
    /// </summary>
    private static IEnumerable<SettingsLine> Links(DataSource source)
    {
        yield return Link(SourceKey + source.Name, Str.Online_Source.Format(("name", source.Name)), source.Site);
        if (source.Licence is { } licence)
        {
            yield return Link(SourceKey + source.Name + "/licence", licence.Name, licence.Text);
        }
    }

    private static SettingsCommand Link(string key, string text, Uri page)
        => new(key, text, Glyphs.Link, () => _ = SettingsHost.Launcher.Open(page.AbsoluteUri)) { Value = page.Host };

    /// <summary>Add what <paramref name="config"/> calls for to the lines its module built.</summary>
    public static void Add(WidgetMenuLines menu, WidgetDescriptor widget, WidgetConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(widget);

        // [S-20293] The head base's lines, on every kind that has a head.
        if (config is IHeaded headed)
        {
            ListLayoutLines.Head(menu, headed);
        }

        // [S-20660] Refresh, on every kind whose data has a shared cadence.
        if (config is IInterests { Cadence: { } use })
        {
            RefreshLine.AddTo(menu.Lines, RefreshLine.Of(use, UpdateCadence.Current, minutes => SettingsHost.SetRefresh(use.Row, minutes)));
        }

        // [S-23400] At the very bottom, whose data it shows.
        if (widget.Sources(config) is { Count: > 0 } sources)
        {
            menu.Lines.Add(SettingsLine.Separator);
            menu.Lines.AddRange(sources.SelectMany(Links));
        }
    }
}
