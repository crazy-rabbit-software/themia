#if DEBUG
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Runtime.InteropServices.WindowsRuntime;
using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-24250] Debug only: <c>--check deselect &lt;out.txt&gt; [--kinds a,b]</c>. Every kind that takes the keys, on its sample on a real host and
/// surface off-screen: a press gives it the session, a key selects or marks an item (its picture is another one), then the user goes: a press on
/// empty desktop, on another widget, in another app. After each Escape has nothing left to clear: the card is drawn the same. A right-click in it and the loss of
/// the keyboard to a window of Themia's own keep it. A kind the keys change nothing in has no selection, and is said.
/// </summary>
internal static class DeselectCheck
{
    private const int Batch = 8;

    /// <summary>How often a way out is looked at before what it leaves counts.</summary>
    private const int Looks = 5;

    /// <summary>Kinds whose items are certain to be marked by a key: one of them unmarked is a check that saw nothing.</summary>
    private static readonly string[] Selects = ["calendarAgenda", "clipboard", "contacts", "fileQuery", "folder", "habitTracker", "notifications", "recentFiles", "tasks"];

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "deselect",
        "<out.txt> [--kinds a,b]",
        """
        what is selected in a widget goes with a press on empty desktop, on another widget or in another app, and stays with a
        right-click in it and a window of Themia's own: every kind that takes the keys, on a real host and surface off-screen,
        its picture compared; PASS or FAIL [S-24250] [S-24251]
        """,
        run => RunAsync(
            new CheckReport("deselect-check", run.PathArg(0)),
            run.Option("--kinds")?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet(StringComparer.Ordinal)));

    private static async Task<int> RunAsync(CheckReport report, HashSet<string>? only)
    {
        try
        {
            var kinds = ModuleCatalog.Widgets.Where(d => only is null || only.Contains(d.Id.Value)).OrderBy(d => d.Id.Value, StringComparer.Ordinal).ToList();
            var none = new List<string>();
            var selecting = 0;
            for (var start = 0; start < kinds.Count; start += Batch)
            {
                using var desk = await FirstDragCheck.Desk.StartAsync(kinds.Skip(start).Take(Batch).ToList()).ConfigureAwait(true);
                desk.Host.DeafForCheck = true;
                foreach (var (kind, card) in desk.Cards)
                {
                    // A desktop icon is in the desktop's own selection, which another app leaves as Windows does ([S-6626]); a single
                    // reading has no item to select, and changes while it is looked at.
                    if (card.View is not IWidgetKeys { WantsKeys: true } or IDesktopIconView or MetricView)
                    {
                        continue;
                    }

                    if (await JudgeAsync(report, desk, kind.Id.Value, card).ConfigureAwait(true))
                    {
                        selecting++;
                    }
                    else
                    {
                        none.Add(kind.Id.Value);
                    }
                }
            }

            foreach (var kind in none.Intersect(Selects))
            {
                report.Expect(false, $"{kind}: its keys marked nothing");
            }

            report.Say($"{selecting} kinds select; the keys mark nothing in {none.Count}: {string.Join(", ", none)}");
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    /// <summary>Every way out of <paramref name="card"/>; false when no key marks anything in it.</summary>
    private static async Task<bool> JudgeAsync(CheckReport report, FirstDragCheck.Desk desk, string kind, WidgetCard card)
    {
        var other = desk.Cards.Select(c => c.Card).FirstOrDefault(c => !ReferenceEquals(c, card) && c.View is not IDesktopIconView);
        List<(string Way, bool Ends, Action Go)> ways =
        [
            ("a press on empty desktop", true, () => desk.Host.SessionPress(desk.Surface, null, PressTarget.Background, extending: false)),
            ("a press in another app", true, desk.Host.OutsidePressForCheck),
            ("a right-click on an item of it", false, () => desk.Host.SessionPress(desk.Surface, card, PressTarget.Item, extending: false, left: false)),
            ("a window of Themia's own", false, () => desk.Host.KeyboardLostOn(desk.Surface)),
        ];
        if (other is not null)
        {
            ways.Insert(1, ("a press on another widget", true, () => desk.Host.SessionPress(desk.Surface, other, PressTarget.Item, extending: false)));
        }

        // One that needs setting up shows its sample all the same.
        if (card.ShowsSetup)
        {
            card.RunForPreview(standIn: true);
            if (card.View is IWidgetSample sample)
            {
                await sample.ShowSampleAsync().ConfigureAwait(true);
            }
        }

        foreach (var (way, ends, go) in ways)
        {
            // A reading may change between two looks: what does not hold is looked at again.
            var (marks, holds, left) = (false, false, 0);
            for (var look = 0; look < Looks && !(marks && holds); look++)
            {
                desk.Host.SessionPress(desk.Surface, card, PressTarget.Item, extending: false);
                card.SendKey(WidgetKey.Down);
                card.SendKey(WidgetKey.Down);
                var marked = await LookAsync(card).ConfigureAwait(true);
                go();
                var after = await LookAsync(card).ConfigureAwait(true);
                card.SendKey(WidgetKey.Escape);
                var cleared = await LookAsync(card).ConfigureAwait(true);
                desk.Host.OutsidePressForCheck();
                marks |= Apart(marked, cleared) > 0;
                left = Apart(after, cleared);
                holds = ends ? left == 0 : left > 0;
            }

            if (!marks)
            {
                return false;
            }

            report.Expect(holds, $"{kind}: {way} {(ends ? "ends" : "keeps")} what is selected ({left} pixels Escape still clears)");
        }

        return true;
    }

    /// <summary>The card's pixels, once its fades have run.</summary>
    private static async Task<byte[]> LookAsync(WidgetCard card)
    {
        await Task.Delay(250).ConfigureAwait(true);
        await RenderSettle.IdleAsync().ConfigureAwait(true);
        var bitmap = new RenderTargetBitmap();
        await bitmap.RenderAsync(card);
        return (await bitmap.GetPixelsAsync()).ToArray();
    }

    /// <summary>How many pixels differ to the eye (a reading that moves under the check is some; a mark is more).</summary>
    private static int Apart(byte[] a, byte[] b)
    {
        if (a.Length != b.Length)
        {
            return int.MaxValue;
        }

        var apart = 0;
        for (var at = 0; at < a.Length; at += 4)
        {
            if (Math.Abs(a[at] - b[at]) + Math.Abs(a[at + 1] - b[at + 1]) + Math.Abs(a[at + 2] - b[at + 2]) + Math.Abs(a[at + 3] - b[at + 3]) > 6)
            {
                apart++;
            }
        }

        return apart;
    }
}
#endif
