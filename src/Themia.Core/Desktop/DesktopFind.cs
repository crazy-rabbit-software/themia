using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>[S-24959] An icon as Find icon lists it: its key, its name and the view it is on.</summary>
public sealed record DesktopFound(string Key, string Name, ViewState View, IDesktopItemConfig Config)
{
    /// <summary>[S-25017] The widget it is, for what its fence draws it in.</summary>
    public string WidgetId { get; init; } = string.Empty;
}

/// <summary>[S-24959] Find icon, as pure rules: every icon of every view by its name, and which of them what is typed finds.</summary>
public static class DesktopFind
{
    /// <summary>
    /// Every icon, own ones too, by name. One <paramref name="nameOf"/> has no name for (not listed, a desktop not read yet) is left out.
    /// [S-25082] One in a fence that stands on every view is there once, on the first view of <paramref name="shown"/> that is one, else the first of all.
    /// </summary>
    public static IReadOnlyList<DesktopFound> All(AppState state, Func<IDesktopItemConfig, string?> nameOf, IReadOnlyList<string>? shown = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(nameOf);
        return
        [
            .. state.Views
                .OrderBy(view => shown is null ? -1 : shown.ToList().IndexOf(view.Id) is var at and >= 0 ? at : int.MaxValue)
                .SelectMany(view => view.Widgets.Select(w => w.Config is IDesktopItemConfig config && nameOf(config) is { Length: > 0 } name
                    ? new DesktopFound(DesktopItemKeys.Of(config), name, view, config) { WidgetId = w.Id } : null))
                .OfType<DesktopFound>()
                .DistinctBy(found => found.Key, DesktopItemKeys.Comparer)
                .OrderBy(found => found.Name, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(found => found.Key, StringComparer.OrdinalIgnoreCase),
        ];
    }

    /// <summary>
    /// What the menu shows for <paramref name="query"/>, an answer for each of <paramref name="icons"/> ([S-18804]: every word is in its
    /// name) and a last one for the line that says nothing was found.
    /// </summary>
    public static IReadOnlyList<bool> Kept(IReadOnlyList<DesktopFound> icons, string query)
    {
        ArgumentNullException.ThrowIfNull(icons);
        var kept = icons.Select(icon => Themia.Sdk.Bases.Head.HeadSearch.Matches(query, icon.Name)).ToList();
        kept.Add(!kept.Contains(true));
        return kept;
    }

    /// <summary>Enter: the first icon shown for <paramref name="query"/>, or -1.</summary>
    public static int First(IReadOnlyList<DesktopFound> icons, string query)
        => Kept(icons, query).Take(icons.Count).ToList().IndexOf(true);

    /// <summary>
    /// [S-5542] [S-24959] Letters typed on the desktop that no icon in sight starts with: whether an icon of a view in no
    /// sight (<paramref name="shown"/>: the views the displays show) does, so that Find icon opens with them.
    /// </summary>
    public static bool Elsewhere(IReadOnlyList<DesktopFound> icons, string typed, IReadOnlySet<string> shown)
    {
        ArgumentNullException.ThrowIfNull(icons);
        ArgumentNullException.ThrowIfNull(shown);
        return !string.IsNullOrWhiteSpace(typed) && icons.Any(icon => !shown.Contains(icon.View.Id) && icon.Name.StartsWith(typed, StringComparison.CurrentCultureIgnoreCase));
    }
}
