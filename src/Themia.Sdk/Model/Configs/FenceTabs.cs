namespace Themia.Core.Model;

/// <summary>[S-25050] The tabs of a fence's frame, as its config keeps them: the shown one is the widget's, the others are carried by it.</summary>
public static class FenceTabs
{
    /// <summary>The tabs of the frame <paramref name="shown"/> is the shown tab of, in their order; itself alone for a fence without tabs.</summary>
    public static IReadOnlyList<IHoldsDesktopItems> Of(IHoldsDesktopItems shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        if (shown.Tabs.Count == 0)
        {
            return [shown];
        }

        var all = shown.Tabs.ToList();
        all.Insert(Math.Clamp(shown.TabAt, 0, all.Count), shown);
        return all;
    }

    /// <summary>What a tab is asked by whichever one is shown: the frame's widget and the tab's own id.</summary>
    public static string Key(string widgetId, string? tabId) => $"{widgetId}{Mark}{tabId}";

    /// <summary>The widget <paramref name="id"/> is asked of: a tab's its frame's, a widget's itself.</summary>
    public static string WidgetOf(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        var at = id.IndexOf(Mark, StringComparison.Ordinal);
        return at < 0 ? id : id[..at];
    }

    private const char Mark = '~';
}
