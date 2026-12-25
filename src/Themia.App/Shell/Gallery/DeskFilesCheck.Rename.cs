#if DEBUG
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Services.Files;
using Themia.Core.Files;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Windows.System;

namespace Themia.App.Shell.Gallery;

/// <summary>[S-23200] The rename: every way in, every way out, and what the icon keeps ([S-5543], [S-23201]..[S-23206]).</summary>
internal static partial class DeskFilesCheck
{
    private static async Task RenamesAsync(Desk desk)
    {
        var report = desk.Report;
        var last = desk.Surfaces.Count - 1;

        // F2, a name, Enter, on each display that shows the view: there and back, and Ctrl+Z.
        for (var on = 0; on <= last; on++)
        {
            await RenamedAsync(desk, "Folder A", "Folder Alpha", on, box: null, $"F2, a name, Enter on display {on + 1}").ConfigureAwait(true);
            await Desk.PressAsync(VirtualKey.Z, ctrl: true).ConfigureAwait(true);
            await desk.UntilAsync(() => Directory.Exists(desk.Key("Folder A")) && desk.WidgetOf("Folder A") is not null).ConfigureAwait(true);
            report.Expect(Directory.Exists(desk.Key("Folder A")) && desk.WidgetOf("Folder A") is not null, "Ctrl+Z right after gives the old name back");
        }

        // What the box holds and selects.
        if (await OpenAsync(desk, "Notes.txt", 0, "F2 on a file").ConfigureAwait(true) is { } first)
        {
            report.Expect(first.Text.StartsWith("Notes", StringComparison.Ordinal) && first.SelectedText == "Notes", $"the box holds \"{first.Text}\" with \"{first.SelectedText}\" selected");

            // [S-804] The keys are the box's while it is open: nothing is deleted, moved or selected behind it.
            var selected = desk.Selected();
            await Desk.PressAsync(VirtualKey.Delete).ConfigureAwait(true);
            await Desk.PressAsync(VirtualKey.Down).ConfigureAwait(true);
            await Desk.PressAsync(VirtualKey.A, ctrl: true).ConfigureAwait(true);
            await Desk.TurnsAsync().ConfigureAwait(true);
            report.Expect(File.Exists(desk.Key("Notes.txt")) && desk.Selected() == selected && desk.Boxes().Count == 1, $"Delete, Down and Ctrl+A in the box are the box's (selected: {desk.Selected()}, text \"{first.Text}\")");

            // A file that comes meanwhile leaves the box and what was typed.
            first.Text = "Typed meanwhile";
            await File.WriteAllTextAsync(desk.Key("Comes.txt"), "x").ConfigureAwait(true);
            await desk.UntilAsync(() => desk.WidgetOf("Comes.txt") is not null).ConfigureAwait(true);
            await Desk.TurnsAsync().ConfigureAwait(true);
            report.Expect(desk.Boxes() is [var still] && still.Box.Text == "Typed meanwhile", "a file that arrives meanwhile leaves the box open with what was typed");

            // [S-5543] Escape gives the name up.
            await Desk.PressAsync(VirtualKey.Escape).ConfigureAwait(true);
            await Desk.TurnsAsync().ConfigureAwait(true);
            report.Expect(desk.Boxes().Count == 0 && File.Exists(desk.Key("Notes.txt")) && desk.Host.IsSelected(desk.Key("Notes.txt")), "Escape closes the box, the name as it was, the icon still selected");
        }

        // The keyboard stays the desktop's after a rename: F2 again, no click between.
        await Desk.PressAsync(VirtualKey.F2).ConfigureAwait(true);
        await desk.BoxAsync("F2 again right after Escape").ConfigureAwait(true);
        await Desk.PressAsync(VirtualKey.Escape).ConfigureAwait(true);

        await LeavesAsync(desk).ConfigureAwait(true);
        await NamesAsync(desk).ConfigureAwait(true);
        await WaysInAsync(desk, last).ConfigureAwait(true);
    }

    /// <summary>[S-23202] The box left by a press elsewhere: the name typed is taken, one Windows refuses is given up.</summary>
    private static async Task LeavesAsync(Desk desk)
    {
        var report = desk.Report;
        if (await OpenAsync(desk, "Folder B", 0, "F2 before a click on empty desktop").ConfigureAwait(true) is { } empty)
        {
            empty.Text = "Folder Beta";
            desk.ClickEmpty();
            await desk.UntilAsync(() => desk.WidgetOf("Folder Beta") is not null).ConfigureAwait(true);
            await Desk.TurnsAsync().ConfigureAwait(true);
            report.Expect(Directory.Exists(desk.Key("Folder Beta")) && desk.Boxes().Count == 0 && desk.Selected().Length == 0, $"a click on empty desktop takes the name, nothing selected after ([{desk.Selected()}])");
        }

        if (await OpenAsync(desk, "Folder Beta", 0, "F2 before a click on another icon").ConfigureAwait(true) is { } other)
        {
            other.Text = "Folder B";
            desk.Click("README");
            await desk.UntilAsync(() => desk.WidgetOf("Folder B") is not null).ConfigureAwait(true);
            await Desk.TurnsAsync().ConfigureAwait(true);
            report.Expect(Directory.Exists(desk.Key("Folder B")) && desk.Selected() == "README", $"a click on another icon takes the name, that icon selected ([{desk.Selected()}])");
        }

        if (desk.Surfaces.Count > 1 && await OpenAsync(desk, "Folder B", 0, "F2 before a click on the other display").ConfigureAwait(true) is { } across)
        {
            across.Text = "Folder Beta";
            desk.Click("README", on: 1);
            await desk.UntilAsync(() => desk.WidgetOf("Folder Beta") is not null).ConfigureAwait(true);
            report.Expect(Directory.Exists(desk.Key("Folder Beta")), "a click on the other display takes the name");
            await RenamedAsync(desk, "Folder Beta", "Folder B", 1, box: null, "and back, on that display").ConfigureAwait(true);
        }

        if (await OpenAsync(desk, "Folder B", 0, "F2 before a refused name").ConfigureAwait(true) is { } refused)
        {
            foreach (var (text, what) in new[] { ("Folder A", "a name taken"), ("a?b", "a character Windows refuses"), ("CON", "a reserved name"), ("  ", "an empty name") })
            {
                refused.Text = text;
                await Desk.PressAsync(VirtualKey.Enter).ConfigureAwait(true);
                await Desk.TurnsAsync().ConfigureAwait(true);
                var ok = desk.Boxes() is [var box] && ReferenceEquals(box.Box, refused) && refused.FocusState != Microsoft.UI.Xaml.FocusState.Unfocused
                    && ToolTipService.GetToolTip(refused) is ToolTip { Content: string { Length: > 0 } };
                report.Expect(ok && Directory.Exists(desk.Key("Folder B")), $"Enter on {what}: the box stays with the caret and says \"{(ToolTipService.GetToolTip(refused) as ToolTip)?.Content}\"");
            }

            refused.Text = "Folder A";
            desk.ClickEmpty();
            await Desk.TurnsAsync().ConfigureAwait(true);
            report.Expect(desk.Boxes().Count == 0 && Directory.Exists(desk.Key("Folder B")) && desk.WidgetOf("Folder B") is not null, "a click elsewhere on a name taken: the box closes, the folder keeps its name");
        }

        // Edit mode begun meanwhile: no box is left behind.
        if (await OpenAsync(desk, "Folder B", 0, "F2 before edit mode").ConfigureAwait(true) is not null)
        {
            desk.Host.SetEditMode(true);
            await Desk.TurnsAsync().ConfigureAwait(true);
            report.Expect(desk.Boxes().Count == 0 && desk.Host.RenamingWidget is null, "edit mode begun with the box open closes it");
            desk.Host.SetEditMode(false);
            await Desk.TurnsAsync().ConfigureAwait(true);
        }
    }

    /// <summary>[S-5543] [S-23205] The names themselves, and what else can be renamed.</summary>
    private static async Task NamesAsync(Desk desk)
    {
        foreach (var (from, to, what) in new[]
        {
            ("Folder.with.dots", "v1.2.3 final", "a folder with dots"),
            ("v1.2.3 final", "V1.2.3 Final", "a change of case alone"),
            ("V1.2.3 Final", "Müller, 日本語 – Приве́т 🗂", "letters beyond Latin and an emoji"),
            ("Müller, 日本語 – Приве́т 🗂", new string('n', 120), "a long name"),
            (new string('n', 120), "Folder.with.dots", "back"),
            ("README", "README too", "a file with no extension"),
            ("archive.tar.gz", "backup.tar.gz", "a file with two dots"),
        })
        {
            await RenamedAsync(desk, from, to, 0, box: null, what).ConfigureAwait(true);
        }

        // [S-23205] Case alone is one step of the undo log too.
        await RenamedAsync(desk, "README too", "ReadMe Too", 0, box: null, "a file's case alone").ConfigureAwait(true);
        await Desk.PressAsync(VirtualKey.Z, ctrl: true).ConfigureAwait(true);
        await desk.UntilAsync(() => Exact(desk, "README too")).ConfigureAwait(true);
        desk.Report.Expect(Exact(desk, "README too"), "Ctrl+Z after a change of case alone");

        // A link shows no extension and keeps it.
        if (await OpenAsync(desk, "Site.url", 0, "F2 on a link").ConfigureAwait(true) is { } link)
        {
            var held = link.Text;
            link.Text = "Example";
            await Desk.PressAsync(VirtualKey.Enter).ConfigureAwait(true);
            await desk.UntilAsync(() => desk.WidgetOf("Example.url") is not null).ConfigureAwait(true);
            desk.Report.Expect(held == "Site" && File.Exists(desk.Key("Example.url")), $"a link's box holds \"{held}\", its extension kept");
        }

        // In a fence: it stays that fence's.
        await RenamedAsync(desk, "Zebra", "Zebra crossing", 0, box: null, "a folder in a fence").ConfigureAwait(true);
        desk.Report.Expect(desk.Held() is ["Zebra crossing"], $"and the fence still holds it ([{string.Join(", ", desk.Held())}])");

        // [S-5584] An own icon: its label.
        desk.ClickCard(desk.Surfaces[0].CardFor(desk.Own)!);
        await Desk.PressAsync(VirtualKey.F2).ConfigureAwait(true);
        if (await desk.BoxAsync("F2 on an own icon").ConfigureAwait(true) is { } own)
        {
            own.Text = "My site";
            await Desk.PressAsync(VirtualKey.Enter).ConfigureAwait(true);
            var config = (IDesktopItemConfig)desk.View.Widgets.First(w => w.Id == desk.Own).Config;
            desk.Report.Expect(config.OwnName == "My site" && desk.Boxes().Count == 0, "an own icon takes its label");
            await Desk.PressAsync(VirtualKey.Z, ctrl: true).ConfigureAwait(true);
            config = (IDesktopItemConfig)desk.View.Widgets.First(w => w.Id == desk.Own).Config;
            desk.Report.Expect(config.OwnName != "My site", $"Ctrl+Z gives its own back ({config.OwnName})");
        }
    }

    /// <summary>[S-5552] [S-23204] [S-23206] The other ways in: the menu, New folder, a second click, Tab.</summary>
    private static async Task WaysInAsync(Desk desk, int last)
    {
        var report = desk.Report;
        for (var on = 0; on <= last; on++)
        {
            // The menu's Rename: the box has the caret once the menu is gone.
            desk.Click("Folder A", on);
            await Desk.TurnsAsync().ConfigureAwait(true);
            desk.Context("Folder A", on);
            if (report.Expect(await desk.ChooseAsync(on, Str.Common_Rename.Text()).ConfigureAwait(true), $"the icon's menu on display {on + 1} has Rename"))
            {
                var box = await desk.BoxAsync("the menu's Rename", on).ConfigureAwait(true);
                await RenamedAsync(desk, "Folder A", "Folder A from the menu", on, box, "a name from the menu's box").ConfigureAwait(true);
                await RenamedAsync(desk, "Folder A from the menu", "Folder A", on, box: null, "and back").ConfigureAwait(true);
            }

            // Ctrl+Shift+N: the folder's box open, then named; its undo takes the name, then the folder.
            desk.ClickEmpty(on);
            await Desk.TurnsAsync().ConfigureAwait(true);
            var before = Directory.GetDirectories(desk.Folder);
            await Desk.PressAsync(VirtualKey.N, ctrl: true, shift: true).ConfigureAwait(true);
            if (await desk.BoxAsync($"Ctrl+Shift+N on display {on + 1}", on).ConfigureAwait(true) is { } made)
            {
                var name = Path.GetFileName(Directory.GetDirectories(desk.Folder).Except(before).Single());
                await RenamedAsync(desk, name, $"Made {on + 1}", on, made, "the new folder's name").ConfigureAwait(true);
            }

            // The background menu's New › Folder.
            before = Directory.GetDirectories(desk.Folder);
            desk.Background(on);
            if (report.Expect(await desk.ChooseAsync(on, Str.WidgetsB_Folder_New.Text(), Str.CtxMenu_Folder.Text()).ConfigureAwait(true), $"the desktop's menu on display {on + 1} has New › Folder")
                && await desk.BoxAsync("New › Folder", on).ConfigureAwait(true) is { } fresh)
            {
                var name = Path.GetFileName(Directory.GetDirectories(desk.Folder).Except(before).Single());
                await RenamedAsync(desk, name, $"Menu made {on + 1}", on, fresh, "New › Folder's name").ConfigureAwait(true);
            }
        }

        // [S-23204] A second click on the one selected is told from the first and from a click with Ctrl.
        desk.ClickEmpty();
        var card = desk.Card("Folder A");
        var clicks = (First: desk.ClickCard(card), Second: desk.ClickCard(card), Ctrl: desk.ClickCard(card, ctrl: true));
        report.Expect(clicks is { First: false, Second: true, Ctrl: false }, $"the second click on the one selected icon is the rename's ({clicks})");

        // [S-23206] Tab: this name taken, the next icon's box open; Shift+Tab back.
        if (await OpenAsync(desk, "Folder A", last, "F2 before Tab").ConfigureAwait(true) is { } tab)
        {
            tab.Text = "Folder Aa";
            await Desk.PressAsync(VirtualKey.Tab).ConfigureAwait(true);
            var next = await desk.BoxAsync("Tab: the next icon's box", last).ConfigureAwait(true);
            await desk.UntilAsync(() => desk.WidgetOf("Folder Aa") is not null).ConfigureAwait(true);
            await Desk.TurnsAsync().ConfigureAwait(true);
            report.Expect(Directory.Exists(desk.Key("Folder Aa")) && next is not null && next.Text != "Folder Aa" && desk.Boxes().Count == 1, $"Tab took the name and is on \"{next?.Text}\", its box still open after the read");
            await Desk.PressAsync(VirtualKey.Tab, shift: true).ConfigureAwait(true);
            var back = await desk.BoxAsync("Shift+Tab: the one before", last).ConfigureAwait(true);
            report.Expect(back?.Text == "Folder Aa", $"Shift+Tab is back on \"{back?.Text}\" (order: {string.Join(", ", desk.Free().OrderBy(n => desk.RectOf(n, last)!.Value.Y).ThenBy(n => desk.RectOf(n, last)!.Value.X))})");
            await Desk.PressAsync(VirtualKey.Escape).ConfigureAwait(true);
        }
    }

    /// <summary>A click and F2 on <paramref name="name"/>; its box, or null (said).</summary>
    private static async Task<TextBox?> OpenAsync(Desk desk, string name, int on, string step)
    {
        desk.Click(name, on);
        await Desk.TurnsAsync().ConfigureAwait(true);
        await Desk.PressAsync(VirtualKey.F2).ConfigureAwait(true);
        return await desk.BoxAsync(step, on).ConfigureAwait(true);
    }

    /// <summary><paramref name="from"/> renamed to <paramref name="to"/> with Enter (F2 first when no <paramref name="box"/> is open): the file, the icon's widget, place and selection.</summary>
    private static async Task RenamedAsync(Desk desk, string from, string to, int on, TextBox? box, string step)
    {
        var id = desk.WidgetOf(from)?.Id;
        var at = desk.RectOf(from, on);
        if ((box ?? await OpenAsync(desk, from, on, $"F2 ({step})").ConfigureAwait(true)) is not { } open)
        {
            return;
        }

        open.Text = to;
        await Desk.PressAsync(VirtualKey.Enter).ConfigureAwait(true);
        await desk.UntilAsync(() => Exact(desk, to) && desk.WidgetOf(to) is not null && desk.Host.IsSelected(desk.Key(to))).ConfigureAwait(true);
        await Desk.TurnsAsync().ConfigureAwait(true);
        var widget = desk.WidgetOf(to);
        var shown = HostDesktopItems.Instance.Find(desk.Key(to))?.Name;
        desk.Report.Expect(
            Exact(desk, to) && widget is not null && widget.Id == id && desk.RectOf(to, on) == at && desk.Selected() == to && desk.Boxes().Count == 0 && shown == to,
            $"{step}: renamed (on disk {Exact(desk, to)}, its icon {(widget?.Id == id ? "the same" : "another")}, {(desk.RectOf(to, on) == at ? "in place" : "moved")}, shown as \"{Short(shown)}\", selected [{Short(desk.Selected())}])");
    }

    private static string? Short(string? text) => text is { Length: > 40 } ? text[..40] + "…" : text;

    /// <summary>Whether the folder holds <paramref name="name"/> in exactly this case.</summary>
    private static bool Exact(Desk desk, string name) => Directory.EnumerateFileSystemEntries(desk.Folder).Any(p => string.Equals(Path.GetFileName(p), name, StringComparison.Ordinal));
}
#endif
