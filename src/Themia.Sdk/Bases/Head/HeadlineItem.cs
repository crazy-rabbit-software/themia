using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases.Head;

/// <summary>
/// [S-20793] The headline of a list as one item: what a card shows that holds not one item of it. The same overview the rolled-up
/// title bar has ([S-20166]), so no kind states two; it draws in the thin row's forms ([S-20604]).
/// </summary>
public static class HeadlineItem
{
    private const string Id = "headline";

    /// <summary>The kind's <paramref name="title"/> led by its <paramref name="glyph"/>, its <paramref name="number"/> the value ("--" until known), <paramref name="words"/> the tip.</summary>
    public static Item Of(string title, string? glyph, int? number, Func<int, string>? words)
        => new(
            Id,
            title,
            glyph is { Length: > 0 } ? new ItemLead(glyph) : null,
            string.Empty,
            ItemEnd.Reading(number is { } known ? LocaleFormat.Integer(known) : "--", string.Empty))
        {
            Tooltip = number is > 0 and var count && words is not null ? words(count) : title,
        };

    /// <summary>The list's own first item as the headline: its lead, its name and its reading, nothing to press and no second line.</summary>
    public static Item Of(Item first)
    {
        ArgumentNullException.ThrowIfNull(first);
        return new Item(Id, first.Title, first.Lead, string.Empty, first.End is { Kind: not ItemEndKind.Action } end ? end : null, Tooltip: first.Tooltip);
    }

    /// <summary>One thing instead of a number: its <paramref name="name"/>, its lead and what it is at (a time, a temperature).</summary>
    public static Item Of(string name, ItemLead lead, ItemEnd? end, string subtitle = "")
        => new(Id, name, lead, subtitle, end) { Tooltip = subtitle.Length > 0 ? $"{name}\n{subtitle}" : name };
}
