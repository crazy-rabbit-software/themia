using System.Reflection;
using Themia.Core.Model;
using Themia.Core.Settings;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-2351] No page of its own for one input, anywhere in the settings (owner, 2026-11-20: "this type of settings
/// component should not exist anywhere in themia settings. implement and replace everywhere."): a line of text is typed in
/// its box in its row or asked in place in its card, a question is asked in place in the card of what asks it, and a page
/// of its own is only ever many lines.
/// </summary>
public sealed partial class SettingsMenuTests
{
    /// <summary>Every line of <paramref name="lines"/> at any depth: a card's lines, a choice's options.</summary>
    private static IEnumerable<SettingsLine> EveryLine(IEnumerable<SettingsLine> lines)
        => lines.SelectMany(line => line switch
        {
            SettingsSubmenu submenu => [line, .. EveryLine(submenu.Lines)],
            SettingsChoice choice => [line, .. EveryLine(choice.Options)],
            _ => (IEnumerable<SettingsLine>)[line],
        });

    /// <summary>A line that takes one value or answers one question: what a page of its own must never be opened for.</summary>
    private static bool OneInput(SettingsLine line) => line is SettingsAsk or SettingsField or SettingsCommand { Confirm: not null };

    /// <summary>Every page of the edit bar over a world with views and accounts.</summary>
    private static IEnumerable<SettingsPage> EveryPage()
    {
        var world = new World();
        var (accounts, _) = WithAccounts(Microsoft, MailServer);
        return
        [
            SettingsPages.General(world.Settings), SettingsPages.Accounts(accounts), SettingsPages.Display(world.Display),
            SettingsPages.Views(world.Views), SettingsPages.Appearance(world.Settings),
        ];
    }

    [Fact]
    public void S2351_no_line_of_any_page_opens_a_page_of_its_own_for_one_input()
    {
        var lines = EveryPage().SelectMany(p => EveryLine(p.Sections.SelectMany(s => s.Lines))).ToList();
        foreach (var line in lines)
        {
            switch (line)
            {
                // A line of text is typed in its box in its own row.
                case SettingsAsk or SettingsField:
                    Assert.Equal(SettingsRowKind.Text, SettingsRows.KindOf(line));
                    break;

                // [S-3727] A command asked first is a button as any other: Windows' dialog asks.
                case SettingsCommand { Confirm: not null }:
                    Assert.Equal(SettingsRowKind.Action, SettingsRows.KindOf(line));
                    break;

                // A page of its own holds many lines, never one input alone.
                case SettingsSubmenu submenu when SettingsRows.KindOf(submenu) == SettingsRowKind.SubPage:
                    var rows = submenu.Lines.Where(l => l is not (SettingsNote or SettingsSeparator or SettingsHeading or SettingsReading)).ToList();
                    Assert.False(rows is [var only] && OneInput(only), $"'{submenu.Key}' is a page of its own for one input");
                    break;
            }

            // A tool that asks first does nothing else of its own.
            foreach (var tool in (line as SettingsSubmenu)?.Tools ?? [])
            {
                Assert.False(tool.Confirm is not null && tool.Run is not null, $"'{tool.Key}' both asks and runs");
            }
        }

        // The walk saw the asking tools.
        Assert.Contains(lines, l => l is SettingsSubmenu { Tools: var tools } && tools.Any(t => t.Confirm is not null));
    }

    [Fact]
    public void S3727_a_views_delete_asks_first_and_does_nothing_unasked()
    {
        var world = new World();
        var view = SettingsPages.Views(world.Views).Sections.SelectMany(s => s.Lines).OfType<SettingsSubmenu>().First(s => s.Card);
        var delete = Assert.Single(view.Tools, t => t.Shortcut == SettingsToolKey.Delete);
        Assert.NotNull(delete.Confirm);
        Assert.Null(delete.Run);

        // Its name is typed in its box in its own row, never on a page of its own.
        Assert.Contains(view.Lines, l => l is SettingsAsk && SettingsRows.KindOf(l) == SettingsRowKind.Text);
    }
}
