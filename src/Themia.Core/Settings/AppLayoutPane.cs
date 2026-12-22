using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.Core.Settings;

/// <summary>What a pane's lines do in the app-layout editor ([S-1413]): the editor's window writes and asks, the lines only say when.</summary>
/// <param name="Choose">Another kind of thing chosen to open: what the pane opened is cleared.</param>
/// <param name="Assign">What the pane opens now; null for nothing.</param>
/// <param name="Apps">The Start menu's apps, once they are read.</param>
/// <param name="Browse">Windows' picker over folders (true) or files, handed what to do with what is picked.</param>
public sealed record AppLayoutPaneEdits(
    Action<LayoutSource> Choose,
    Action<LayoutAssignment?> Assign,
    Func<CancellationToken, Task<IReadOnlyList<InstalledApp>>> Apps,
    Action<bool, Action<string>> Browse);

/// <summary>
/// [S-1413] [S-20485] What one pane of an app layout opens, as settings lines: the editor draws the chosen pane's with the
/// components every settings page has. Pure.
/// </summary>
public static class AppLayoutPane
{
    /// <summary>[S-20486] The pane whose lines the editor shows: the one chosen while the layout still has it, else the first.</summary>
    public static LayoutNode Chosen(LayoutNode layout, string? id)
    {
        var panes = LayoutTree.Panes(layout);
        return panes.FirstOrDefault(p => p.Id == id) ?? (panes.Count > 0 ? panes[0] : layout);
    }

    /// <summary>What a pane is called: what it opens, or that something is to be chosen.</summary>
    public static string Title(LayoutNode pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        return pane.Assignment is { } assignment ? Label(assignment) : Str.WidgetsC_Shortcuts_LayoutEditor_EmptyPane.Text();
    }

    /// <summary>What a pane's app is called: its name, else the target's own.</summary>
    public static string Label(LayoutAssignment assignment)
    {
        ArgumentNullException.ThrowIfNull(assignment);
        return assignment.Label.Length > 0 ? assignment.Label : LaunchTargets.DisplayName(null, assignment.Target);
    }

    /// <summary>The words of a kind of thing a pane opens.</summary>
    public static string KindText(LayoutSource source) => source switch
    {
        LayoutSource.Url => Str.WidgetsC_Shortcuts_Kind_Web.Text(),
        LayoutSource.File => Str.Shortcut_ChipFile.Text(),
        LayoutSource.Folder => Str.Shortcut_KindFolder.Text(),
        _ => Str.Shortcut_KindApp.Text(),
    };

    /// <summary>The glyph of a kind of thing a pane opens.</summary>
    public static string KindGlyph(LayoutSource source) => source switch
    {
        LayoutSource.Url => Glyphs.Globe,
        LayoutSource.File => Glyphs.File,
        LayoutSource.Folder => Glyphs.Folder,
        _ => Glyphs.Apps,
    };

    /// <summary>The key of the line that says what kind of thing <paramref name="pane"/> opens.</summary>
    public static string KindKey(LayoutNode pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        return $"pane/{pane.Id}/kind";
    }

    /// <summary>
    /// [S-20485] The lines of <paramref name="pane"/> while it opens a <paramref name="source"/>: the kind of thing; the thing
    /// itself (an app found by its name, an address typed, a path typed or browsed for); while it opens something, whether an
    /// app's or a file's open window is moved, and Clear. They are keyed by the pane and the kind, so a text typed for one pane
    /// is never another's.
    /// </summary>
    public static IReadOnlyList<SettingsLine> Lines(LayoutNode pane, LayoutSource source, AppLayoutPaneEdits edits)
    {
        ArgumentNullException.ThrowIfNull(pane);
        ArgumentNullException.ThrowIfNull(edits);

        var assignment = pane.Assignment;
        var key = $"pane/{pane.Id}";
        var kinds = new[] { LayoutSource.App, LayoutSource.Url, LayoutSource.File, LayoutSource.Folder }.Select(kind =>
            new SettingsRadio($"{key}/kind/{kind}", KindText(kind), kind == source, () =>
            {
                if (kind != source)
                {
                    edits.Choose(kind);
                }
            }) { Glyph = KindGlyph(kind) });

        var lines = new List<SettingsLine>
        {
            new SettingsChoice(KindKey(pane), Str.WidgetsC_Shortcuts_LayoutEditor_Opens.Text(), Glyphs.Open, [.. kinds]),
            source == LayoutSource.App ? App(key + "/app", assignment, edits) : Target($"{key}/{source}", source, assignment, edits),
        };

        if (assignment is null)
        {
            return lines;
        }

        if (source is LayoutSource.App or LayoutSource.File)
        {
            lines.Add(new SettingsToggle(key + "/reuse", Str.WidgetsC_Shortcuts_LayoutEditor_Reuse.Text(), Glyphs.BackToWindow, assignment.ReuseIfRunning, on =>
            {
                var next = assignment.Clone();
                next.ReuseIfRunning = on;
                edits.Assign(next);
            }));
        }

        lines.Add(new SettingsCommand(key + "/clear", Str.Common_Clear.Text(), Glyphs.Clear, () => edits.Assign(null)));
        return lines;
    }

    /// <summary>[S-20485] The app: found by its name among the Start menu's.</summary>
    private static SettingsSearch App(string key, LayoutAssignment? assignment, AppLayoutPaneEdits edits)
    {
        async Task<SettingsSearchAnswer> Find(string typed, CancellationToken cancel)
        {
            var wanted = typed.Trim();
            var apps = await edits.Apps(cancel).ConfigureAwait(true);
            return new SettingsSearchAnswer([.. apps
                .Where(app => wanted.Length == 0 || app.Name.Contains(wanted, StringComparison.OrdinalIgnoreCase))
                .Select(app => new SettingsRadio(app.Target, app.Name, assignment is not null && LaunchTargets.SameTarget(app.Target, assignment.Target), () => edits.Assign(new LayoutAssignment
                {
                    Source = LayoutSource.App,
                    Target = app.Target,
                    Label = app.Name,
                    ReuseIfRunning = assignment?.ReuseIfRunning ?? true,
                })))]);
        }

        return new SettingsSearch(key, KindText(LayoutSource.App), KindGlyph(LayoutSource.App), Str.LayoutEditor_SearchApps.Text(), Find, [])
        {
            Value = assignment is null ? null : Label(assignment),
        };
    }

    /// <summary>[S-20485] A web address, a file or a folder: typed or, on this PC, browsed for; an emptied box clears the pane.</summary>
    private static SettingsAsk Target(string key, LayoutSource source, LayoutAssignment? assignment, AppLayoutPaneEdits edits)
        => new(
            key,
            KindText(source),
            KindGlyph(source),
            source switch
            {
                LayoutSource.Url => "https://",
                LayoutSource.Folder => Str.WidgetsC_Shortcuts_LayoutEditor_FolderPlaceholder.Text(),
                _ => Str.WidgetsC_Shortcuts_LayoutEditor_FilePlaceholder.Text(),
            },
            assignment?.Target ?? string.Empty,
            typed => Refusal(source, typed),
            typed => edits.Assign(typed.Trim().Length == 0 ? null : new LayoutAssignment
            {
                Source = source,
                Target = LaunchTargets.Classify(typed).Value,
                ReuseIfRunning = assignment?.ReuseIfRunning ?? true,
            }))
        {
            AllowEmpty = true,
            Browse = source == LayoutSource.Url ? null : chosen => edits.Browse(source == LayoutSource.Folder, chosen),
        };

    /// <summary>[S-20487] Why <paramref name="typed"/> cannot be what a pane opens as a <paramref name="source"/>; null when it can (nothing typed clears it).</summary>
    public static string? Refusal(LayoutSource source, string typed)
    {
        if (string.IsNullOrWhiteSpace(typed))
        {
            return null;
        }

        var target = LaunchTargets.Classify(typed);
        var web = source == LayoutSource.Url;
        return !target.IsValid ? LaunchTargets.RefusalMessage(target.Refusal)
            : target.Kind == (web ? LaunchKind.Web : LaunchKind.LocalPath) ? null
            : web ? Str.WidgetsC_Shortcuts_LayoutEditor_NeedWeb.Text()
            : Str.WidgetsC_Shortcuts_LayoutEditor_NeedPath.Text();
    }
}
