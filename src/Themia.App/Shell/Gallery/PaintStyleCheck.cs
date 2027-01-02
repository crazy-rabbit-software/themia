#if DEBUG
using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Sdk;
using Themia.Sdk.Kit;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-24998] Debug only: <c>--check paint-style &lt;out.txt&gt;</c>. The format painter on a real host and surface off-screen: a clock's style
/// taken and given to a meter, a fence, a desktop icon and a list by the press a card gets, one undo step each, and every way it ends.
/// A picture of each card before and after beside the report.
/// </summary>
internal static class PaintStyleCheck
{
    private static readonly string[] Kinds = ["clock", "cpu", "fence", "desktopItem", "calendarAgenda"];

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "paint-style",
        "<out.txt>",
        """
        one widget's style copied and given to others with a press each, on a real host and surface off-screen: what they look
        like then, one undo step each, the bar's sign and every way it ends; PASS or FAIL [S-24998]
        """,
        run => RunAsync(new CheckReport("paint-style-check", run.PathArg(0)), Path.GetDirectoryName(run.PathArg(0))!));

    private static async Task<int> RunAsync(CheckReport report, string folder)
    {
        try
        {
            using var desk = await FirstDragCheck.Desk.StartAsync([.. Kinds.Select(k => ModuleCatalog.Of(new WidgetId(k)))]).ConfigureAwait(true);
            var (host, surface) = (desk.Host, desk.Surface);
            host.StartHistoryForCheck();
            host.SetEditMode(true);
            report.Expect(desk.Cards.Count == Kinds.Length, $"{desk.Cards.Count} of {Kinds.Length} cards stand");

            var source = desk.Cards[0].Card;
            host.Select(source.Model.Id);
            host.SetBackground([source.Model.Id], FillChoice.Of("#7A3E9D", 0.9));
            host.SetScale([source.Model.Id], 1.25);

            // Without a style taken nothing is given, and a press is a press.
            surface.EditKeyForCheck(EditKeys.Decide(0x56, shift: true, ctrl: true, alt: false));
            report.Expect(!host.HoldsStyle && !host.Painting && surface.BarStateForCheck is { Painting: false }, "nothing is held before the first copy");

            surface.EditKeyForCheck(EditKeys.Decide(0x43, shift: true, ctrl: true, alt: false));
            var bar = surface.BarStateForCheck;
            report.Expect(host.Painting && bar is { Painting: true, SelectionOpen: false } && bar.Selection == BarSelection.Painting, "Ctrl+Shift+C begins painting, the bar says so and no page is open");

            foreach (var (kind, card) in desk.Cards.Skip(1))
            {
                var name = kind.Id.Value;
                var (shows, rect) = (card.Model.Config, card.Model.Rect);
                await PictureAsync(card, folder, name, "before").ConfigureAwait(true);
                card.PaintPress();
                await PictureAsync(card, folder, name, "after").ConfigureAwait(true);

                report.Expect(card.Model.Background.SameAs(source.Model.Background), $"{name}: it has the card of the clock");
                report.Expect(card.Model.Scale.Equals(WidgetScale.Applies(card.Model.Config) ? 1.25 : 1.0), $"{name}: its scale follows where it has one ({card.Model.Scale})");
                report.Expect(ReferenceEquals(shows, card.Model.Config) && card.Model.Rect == rect, $"{name}: what it shows and its place stay");
                report.Expect(host.Painting && host.Selection.Ids is [var held] && held == source.Model.Id, $"{name}: painting goes on, the selection stays");

                // The same press again changes nothing, so the one undo takes the first back.
                card.PaintPress();
                host.Undo();
                report.Expect(!card.Model.Background.SameAs(source.Model.Background), $"{name}: one undo takes it back");
                host.Redo();
                report.Expect(card.Model.Background.SameAs(source.Model.Background), $"{name}: redo gives it again");
            }

            surface.EditKeyForCheck(EditKeys.Decide(0x1B, shift: false, ctrl: false, alt: false));
            report.Expect(!host.Painting && host.EditMode && !host.Selection.IsEmpty && !surface.BarStateForCheck.Painting, "Esc ends painting alone: edit mode and the selection stay");

            host.CopyStyle();
            surface.PressSelectionEntryForCheck();
            report.Expect(!host.Painting && host.EditMode, "the bar's entry ends it");

            // Held for the keys after painting ended.
            var cpu = desk.Cards[1].Card;
            host.SetBackground([source.Model.Id], new FillChoice());
            host.Select(cpu.Model.Id);
            host.SetBackground([cpu.Model.Id], new FillChoice());
            surface.EditKeyForCheck(EditKeys.Decide(0x56, shift: true, ctrl: true, alt: false));
            report.Expect(!host.Painting && cpu.Model.Background.SameAs(FillChoice.Of("#7A3E9D", 0.9)), "Ctrl+Shift+V gives the style as it was taken to the selection");

            // [S-20293] A title bar's place is the config's, and is taken back with the rest.
            var agenda = desk.Cards[4].Card;
            host.Mutate(_ => ((IHeaded)cpu.Model.Config).Head.Place = HeadPlace.Bottom);
            host.CopyStyle();
            agenda.PaintPress();
            report.Expect(((IHeaded)agenda.Model.Config).Head.Place == HeadPlace.Bottom, "the title bar goes where the meter's stands");
            host.Undo();
            report.Expect(((IHeaded)agenda.Model.Config).Head.Place == HeadPlace.Top, "one undo puts it back");

            host.CopyStyle();
            host.BeginPlacement(new WidgetPick(new WidgetId("clock")));
            report.Expect(!host.Painting, "placing a widget ends it");
            host.CancelPlacement();

            host.Select(cpu.Model.Id);
            host.CopyStyle();
            host.SetEditMode(false);
            report.Expect(!host.Painting, "leaving edit mode ends it");
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    private static async Task PictureAsync(WidgetCard card, string folder, string kind, string when)
    {
        await RenderSettle.IdleAsync().ConfigureAwait(true);
        await RenderPng.SaveAsync(card, Path.Combine(folder, $"paint-{kind}-{when}.png")).ConfigureAwait(true);
    }
}
#endif
