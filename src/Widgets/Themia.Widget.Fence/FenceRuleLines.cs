using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Widget.Fence;

/// <summary>
/// [S-25000]..[S-25008] What a fence's page says of its rules beyond the ticks of its file types: the further rules, each in its own card, and how they
/// count together; how many icons match now; the sort of what is there already; and which fence comes first.
/// </summary>
internal static class FenceRuleLines
{
    private const long Kilobyte = 1024;
    private const long Megabyte = 1024 * Kilobyte;
    private const long Gigabyte = 1024 * Megabyte;

    /// <summary>The sizes offered; one written into the file by hand stands beside them.</summary>
    private static readonly long[] Sizes =
        [10 * Kilobyte, 100 * Kilobyte, Megabyte, 5 * Megabyte, 10 * Megabyte, 50 * Megabyte, 100 * Megabyte, 500 * Megabyte, Gigabyte, 5 * Gigabyte];

    /// <summary>The lines after the file types' page, each only where it has something to say. None for a search: it looks on the drive, not on the desktop.</summary>
    public static void Add(WidgetMenuLines menu, FenceConfig fence)
    {
        if (fence.Source == FenceSource.Search)
        {
            return;
        }

        var rules = fence.Rules;
        if (!rules.Everything)
        {
            menu.Lines.Add(More(menu, fence));
        }

        if (menu.FenceSorting is not { } desktop || !rules.Any)
        {
            return;
        }

        var count = desktop.Count(fence);
        menu.Lines.Add(new SettingsReading("matching", FenceStr.Fence_Matching.Text(), Glyphs.Count, LocaleFormat.Number(count.Matching, 0)));
        if (fence.Source == FenceSource.Held)
        {
            menu.Lines.Add(new SettingsCommand("sortNow", $"{FenceStr.Fence_SortNow.Text()} ({LocaleFormat.Number(count.Loose, 0)})", Glyphs.Sort, () => desktop.SortNow(fence))
            {
                Disabled = count.Loose == 0,
            });
        }

        // [S-25007] The counts follow the desktop while the page is open.
        MenuFollow.Follow(menu, desktop.Watch, [count], () => [desktop.Count(fence)]);

        if (desktop.Order(fence) is { Count: > 1 } order)
        {
            menu.Lines.Add(WidgetMenuLines.Submenu(Glyphs.Layers, FenceStr.Fence_Order.Text(),
            [
                WidgetMenuLines.Note(FenceStr.Fence_Order_Note.Text()),
                .. order.Select((one, i) => new SettingsItem($"fence{i}", one.Title, null, [])
                {
                    Caption = FenceFilter.Brief(one.Rules),
                    Order = new SettingsOrder(i, order.Count, (from, to) => desktop.Reorder(fence, from, to)),
                }),
            ], order[0].Title) with { Key = "fenceOrder" });
        }
    }

    /// <summary>[S-25000] The further rules: a card each, named by what it says, and the kinds to add under them.</summary>
    private static SettingsLine More(WidgetMenuLines menu, FenceConfig fence)
    {
        var rules = fence.Rules;
        var list = menu.List(Glyphs.Mixer, FenceStr.Fence_More.Text(), rules.More, new MenuList<FenceRule>(rule => FenceFilter.Say(rule) ?? KindName(rule.Kind) + "\u2026", FenceStr.Fence_More_Empty.Text())
        {
            Extra = rule => Lines(menu, fence, rule),
            AddLines = [.. Enum.GetValues<FenceRuleKind>().Select(kind => menu.Command(Glyphs.Add, KindName(kind), () => rules.More.Add(FenceRules.New(kind))))],
            Max = FenceRules.MaxMore,
            ByPlace = true,
            Reorder = false,
        });

        // [S-25004] Asked where there is more than one to count together.
        if (list is not SettingsSubmenu card)
        {
            return list;
        }

        var many = FenceRules.Count(rules) > 1;
        return card with
        {
            Key = "moreRules",
            Value = rules.More.Count > 0 ? LocaleFormat.Number(rules.More.Count, 0) : null,
            Lines = !many ? card.Lines :
            [
                menu.Choice(null, FenceStr.Fence_Combine.Text(),
                    [(FenceCombine.Any, FenceStr.Fence_Combine_Any.Text()), (FenceCombine.All, FenceStr.Fence_Combine_All.Text())],
                    rules.Combine, how => rules.Combine = how),
                .. card.Lines,
            ],
        };
    }

    /// <summary>One rule's own lines: how it compares, with what, and whether it is turned round.</summary>
    private static IReadOnlyList<SettingsLine> Lines(WidgetMenuLines menu, FenceConfig fence, FenceRule rule)
    {
        // "Does not contain" is a comparison of its own to the user: that is how one thinks of it.
        List<((FenceRuleTest Test, bool Not) Value, string Text)> tests = [];
        foreach (var test in FenceRules.TestsOf(rule.Kind))
        {
            tests.Add(((test, test != FenceRuleTest.Contains && rule.Not), TestName(test)));
            if (test == FenceRuleTest.Contains)
            {
                tests.Add(((test, true), FenceStr.Fence_Test_NotContains.Text()));
            }
        }

        var lines = new List<SettingsLine>
        {
            menu.Choice(null, FenceStr.Fence_Rule_Condition.Text(), tests, (rule.Test, rule.Not), picked =>
            {
                rule.Not = picked.Not && (picked.Test == FenceRuleTest.Contains || rule.Test != FenceRuleTest.Contains);
                rule.Test = picked.Test;
            }),
        };

        switch (rule.Kind)
        {
            case FenceRuleKind.Name or FenceRuleKind.Target:
                lines.Add(menu.Text(null, KindName(rule.Kind), rule.Text, typed => rule.Text = FenceRules.CleanText(typed),
                    rule.Kind == FenceRuleKind.Name ? FenceStr.Fence_Rules_NameHint.Text() : "steam://"));
                break;
            case FenceRuleKind.Size:
                lines.Add(menu.Steps(null, KindName(rule.Kind), [.. Sizes.Append(rule.Amount).Distinct().Order().Select(size => (size, Formatting.Bytes(size)))],
                    rule.Amount, size => rule.Amount = size));
                break;
            default:
                lines.Add(menu.Number(null, KindName(rule.Kind), (int)rule.Amount, 1, FenceRules.MaxDays, 1, KitMenuLines.Days, days => rule.Amount = days));

                // [S-25003] A fence for new items looks at a file once, as it arrives.
                if (fence.Source == FenceSource.Desktop)
                {
                    lines.Add(WidgetMenuLines.Note(FenceStr.Fence_Rule_DayNote.Text()));
                }

                break;
        }

        if (rule.Test != FenceRuleTest.Contains)
        {
            lines.Add(menu.Toggle(null, FenceStr.Fence_Rule_Reverse.Text(), rule.Not, on => rule.Not = on));
        }

        return lines;
    }

    /// <summary>What a rule of <paramref name="kind"/> looks at, in the words the desktop's Sort by has for it.</summary>
    internal static string KindName(FenceRuleKind kind) => kind switch
    {
        FenceRuleKind.Name => Str.Desktop_Menu_Sort_Name.Text(),
        FenceRuleKind.Target => FenceStr.Fence_Rule_Target.Text(),
        FenceRuleKind.Size => Str.Desktop_Menu_Sort_Size.Text(),
        FenceRuleKind.Created => FenceStr.Fence_Rule_Created.Text(),
        _ => Str.Desktop_Menu_Sort_Date.Text(),
    };

    internal static string TestName(FenceRuleTest test) => (test switch
    {
        FenceRuleTest.Contains => FenceStr.Fence_Test_Contains,
        FenceRuleTest.StartsWith => FenceStr.Fence_Test_StartsWith,
        FenceRuleTest.EndsWith => FenceStr.Fence_Test_EndsWith,
        FenceRuleTest.Exactly => FenceStr.Fence_Test_Exactly,
        FenceRuleTest.Larger => FenceStr.Fence_Test_Larger,
        FenceRuleTest.Smaller => FenceStr.Fence_Test_Smaller,
        FenceRuleTest.Newer => FenceStr.Fence_Test_Newer,
        _ => FenceStr.Fence_Test_Older,
    }).Text();
}
