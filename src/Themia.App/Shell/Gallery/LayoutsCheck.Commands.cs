#if DEBUG
using System.Text.Json.Nodes;
using Microsoft.UI.Xaml;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-19623] [S-19611] The layouts check's scenarios of the Views page's commands on a view's saved layouts, through the real
/// host (<see cref="Services.AppHost.DeleteLayout"/>, <see cref="Services.AppHost.RemakeLayout"/>) with a stand-in display
/// showing the layout they change: a delete, its undo and redo, a first edit on the preview it leaves; the refused deletes; a
/// delete of a layout no display shows; a remake and its undo; the refused remakes. Each step is followed by the three
/// assertions and ends in "nothing stored" or "stored exactly this".
/// </summary>
internal static partial class LayoutsCheck
{
    private sealed partial class Run
    {
        /// <summary>The host's "nothing deleted" / "nothing changed" lines of the commands, with their level.</summary>
        private static readonly List<(LogLevel Level, string Message)> Refusals = [];

        private static bool _listening;

        private async Task LayoutCommandsAsync()
        {
            if (!_listening)
            {
                _listening = true;
                Log.AddSink(record =>
                {
                    if (record.Message.Contains("nothing deleted", StringComparison.Ordinal) || record.Message.Contains("nothing changed", StringComparison.Ordinal))
                    {
                        lock (Refusals)
                        {
                            Refusals.Add((record.Level, record.Message));
                        }
                    }
                });
            }

            await DeleteShownAsync().ConfigureAwait(true);
            await DeleteRefusedAsync().ConfigureAwait(true);
            await DeleteUnshownAsync().ConfigureAwait(true);
            await RemakeShownAsync().ConfigureAwait(true);
            await RemakeRefusedAsync().ConfigureAwait(true);
        }

        /// <summary>[S-19611] [S-19603] [S-19604] The layout a display shows deleted: a preview at once; undo, redo, a first edit on it.</summary>
        private async Task DeleteShownAsync()
        {
            Say("Delete on the layout a display shows (the 1920x1080 one at 125 %), its undo and redo, a first edit on the preview");
            var grid = Fhd.Surface.Surface.Grid;
            var saved = LayoutPreviews.Saved(View, grid);
            Expect(saved is not null && ReferenceEquals(Shown(Fhd), saved) && View.Layouts.Count > 1,
                $"the 1920x1080 display shows its saved layout {Grid(grid)}, one of {View.Layouts.Count}");
            if (saved is null)
            {
                return;
            }

            var boxes = Boxes(saved);
            var order = Order(saved);
            var others = PaintedOn(Fhd);
            var before = Snap();
            Expect(LayoutNames.Status(View, grid) is { Preview: false }, "before: the edit bar names the layout itself");

            Host.DeleteLayout(ViewId, grid);
            await ReadyAsync("the layout deleted").ConfigureAwait(true);
            Gone("the delete", before, ViewId, grid);
            var preview = Shown(Fhd);
            var source = LayoutPreviews.Source(View, grid);
            var fit = Fit(source, Fhd);
            Expect(Host.HoldsPreviewForCheck(preview) && preview.Grid == grid && Same(Boxes(preview), Boxes(fit)) && Order(preview).SequenceEqual(Order(fit)),
                $"the display shows a preview from the nearest saved layout {Grid(source.Grid)} at once, its boxes the fit's ({Boxes(preview).Count} widgets)");
            CardsOn(Fhd, "the delete");
            SamePixels(others, "the delete");
            var status = LayoutNames.Status(View, grid);
            Expect(status is { Preview: true } && status.Text.Contains(LayoutNames.Of(source.Grid), StringComparison.Ordinal),
                $"the edit bar says preview: \"{status?.Text}\"");
            Locked("the layout deleted");
            await PicturesAsync("layout-deleted", Fhd).ConfigureAwait(true);
            var deleted = Snap();

            Host.Undo();
            await ReadyAsync("the delete undone").ConfigureAwait(true);
            NothingStored("the delete undone", before);
            var back = Shown(Fhd);
            Expect(!Host.HoldsPreviewForCheck(back) && ReferenceEquals(back, LayoutPreviews.Saved(View, grid)) && Same(Boxes(back), boxes) && Order(back).SequenceEqual(order),
                "its undo brings the layout back, every box and the drawing order, and the display shows it");
            CardsOn(Fhd, "the delete undone");
            Locked("the delete undone");

            Host.Redo();
            await ReadyAsync("the delete redone").ConfigureAwait(true);
            NothingStored("the delete redone (the state as after the delete)", deleted);
            Expect(Host.HoldsPreviewForCheck(Shown(Fhd)) && Same(Boxes(Shown(Fhd)), Boxes(fit)), "redo deletes it again: the preview is back");
            CardsOn(Fhd, "the delete redone");
            Locked("the delete redone");

            // A first edit on the preview saves exactly it with the edit ([S-19604]); its undo takes that away.
            var tasks = Ids["tasks"];
            var expected = Boxes(Shown(Fhd));
            await MoveAsync(Fhd, tasks, 31.6, -22.4, "tasks moved on the preview after the delete").ConfigureAwait(true);
            var made = LayoutPreviews.Saved(View, grid);
            Expect(made is not null && ReferenceEquals(Shown(Fhd), made), "the first edit saved the 1920x1080 layout and the display shows it");
            if (made is not null)
            {
                var now = Boxes(made);
                var moved = expected.Keys.Where(id => id != tasks).Where(id => !now.TryGetValue(id, out var box) || box != expected[id]).ToList();
                Expect(moved.Count == 0 && now.Count == expected.Count && now[tasks] != expected[tasks],
                    $"stored exactly the preview plus the move: tasks {Cells(expected[tasks], grid)} -> {Cells(now[tasks], grid)}" + Details(moved.ConvertAll(Name), "other boxes changed:"));
            }

            StoredExactly("the first edit after the delete", deleted, [(ViewId, grid)], [tasks], added: true);
            Locked("the first edit after the delete");
            Host.Undo();
            await ReadyAsync("the first edit undone").ConfigureAwait(true);
            NothingStored("the first edit undone", deleted);
            Expect(Host.HoldsPreviewForCheck(Shown(Fhd)) && Same(Boxes(Shown(Fhd)), expected), "its undo: the preview again, as it was");
            Locked("the first edit undone");

            Host.Undo();
            await ReadyAsync("the delete undone again").ConfigureAwait(true);
            NothingStored("the delete undone again", before);
            Expect(ReferenceEquals(Shown(Fhd), LayoutPreviews.Saved(View, grid)) && Same(Boxes(Shown(Fhd)), boxes), "the layout back for the scenarios after");
            CardsOn(Fhd, "the delete undone again");
            Locked("the delete undone again");
        }

        /// <summary>[S-19611] Delete refused: a view's only layout, a grid the view has none of. Nothing stored, no error.</summary>
        private async Task DeleteRefusedAsync()
        {
            Say("Delete refused: a view's only layout, a size the view has no layout of");
            Expect(Later.Layouts.Count == 1 && Later.FirstLayout.Bound, $"the later view has one layout ({Later.Layouts.Count}), bound");
            var cases = new (string What, string View, GridSpace Grid)[]
            {
                ("the later view's only layout", LaterId, Later.FirstLayout.Grid),
                ("a size the view has no layout of", ViewId, new GridSpace(77, 41)),
            };

            foreach (var (what, view, grid) in cases)
            {
                var before = Snap();
                var heard = Heard();
                Host.DeleteLayout(view, grid);
                await ReadyAsync(what).ConfigureAwait(true);
                NothingStored($"delete {what}", before);
                Refused($"delete {what}", heard, "nothing deleted");
                Locked($"delete {what} refused");
            }

            // The check has no design at this point: the later view was bound by its first show ([S-19613]).
            Say("  (no design left to refuse: the later view is bound)");
        }

        /// <summary>[S-19611] A layout no display shows deleted: what the displays show unchanged; stored exactly that layout gone.</summary>
        private async Task DeleteUnshownAsync()
        {
            Say("Delete on a layout no display shows");
            var shown = Displays.Select(d => Shown(d).Grid).ToHashSet();
            var layout = View.Layouts.FirstOrDefault(l => l.Bound && !shown.Contains(l.Grid));
            Expect(layout is not null, $"a layout no display shows: {(layout is null ? "none" : Grid(layout.Grid))} of {View.Layouts.Count}");
            if (layout is null)
            {
                return;
            }

            var grid = layout.Grid;
            var pixels = PaintedOn(null);
            var layouts = Displays.ToDictionary(d => d.Name, d => (Shown(d), Boxes(Shown(d))));
            var before = Snap();
            Host.DeleteLayout(ViewId, grid);
            await ReadyAsync("an unshown layout deleted").ConfigureAwait(true);
            Gone("the delete of an unshown layout", before, ViewId, grid);
            var changed = Displays.Where(d => !ReferenceEquals(Shown(d), layouts[d.Name].Item1) || !Same(Boxes(Shown(d)), layouts[d.Name].Item2)).Select(d => d.Name).ToList();
            Expect(changed.Count == 0, "every display shows the layout it showed" + Details(changed, "changed:"));
            SamePixels(pixels, "the delete of an unshown layout");
            Locked("an unshown layout deleted");

            Host.Undo();
            await ReadyAsync("the unshown delete undone").ConfigureAwait(true);
            NothingStored("the delete of an unshown layout undone", before);
            Locked("the delete of an unshown layout undone");
        }

        /// <summary>[S-19611] [S-19603] Remake from: the layout a display shows laid again as the fit from another; its undo.</summary>
        private async Task RemakeShownAsync()
        {
            Say("Remake from on the layout a display shows (the 1920x1080 one, from the 2560x1440 one)");
            var grid = Fhd.Surface.Surface.Grid;
            var from = Wide.Surface.Surface.Grid;
            var target = LayoutPreviews.Saved(View, grid);
            var source = LayoutPreviews.Saved(View, from);
            Expect(target is not null && source is not null && ReferenceEquals(Shown(Fhd), target), $"{Grid(grid)} shown and saved, {Grid(from)} saved");
            if (target is null || source is null)
            {
                return;
            }

            var boxes = Boxes(target);
            var fit = Fit(source, Fhd);
            Expect(!Same(boxes, Boxes(fit)), "the fit differs from the layout as it stands (the remake has something to change)");
            var others = PaintedOn(Fhd);
            var before = Snap();
            Host.RemakeLayout(ViewId, grid, from);
            await ReadyAsync("the layout remade").ConfigureAwait(true);
            StoredExactly("the remake", before, [(ViewId, grid)], [], others: true);
            var now = LayoutPreviews.Saved(View, grid);
            var off = now is null ? ["the layout is gone"] : Boxes(fit).Where(p => now.Find(p.Key)?.Rect != p.Value).Select(p => $"{Name(p.Key)} at {Cells(now.Find(p.Key)?.Rect ?? default, grid)}, the fit's {Cells(p.Value, grid)}").ToList();
            Expect(off.Count == 0 && now!.Widgets.Count == fit.Widgets.Count, $"its boxes are the fit from {Grid(from)} on the display's metrics" + Details(off));
            Expect(now is not null && Order(now).SequenceEqual(Order(source)), "its drawing order is the source's");
            if (now is not null)
            {
                var crossed = NewOverlaps(now, source, $"the layout {Grid(grid)} remade from {Grid(from)}");
                Expect(crossed.Count == 0, "the remake opens no overlap that was not in its source" + Details(crossed));
            }

            Expect(ReferenceEquals(Shown(Fhd), now), "the display shows the remade layout");
            CardsOn(Fhd, "the remake");
            SamePixels(others, "the remake");
            Locked("the layout remade");
            await PicturesAsync("layout-remade", Fhd).ConfigureAwait(true);

            Host.Undo();
            await ReadyAsync("the remake undone").ConfigureAwait(true);
            NothingStored("the remake undone", before);
            Expect(Same(Boxes(Shown(Fhd)), boxes), "its undo brings every box back");
            CardsOn(Fhd, "the remake undone");
            Locked("the remake undone");
        }

        /// <summary>[S-19611] Remake refused: from itself, from a size the view has no layout of. Nothing stored, no error.</summary>
        private async Task RemakeRefusedAsync()
        {
            Say("Remake refused: from itself, from a size the view has no layout of");
            var grid = Fhd.Surface.Surface.Grid;
            foreach (var (what, from) in new[] { ("from itself", grid), ("from a size the view has no layout of", new GridSpace(77, 41)) })
            {
                var before = Snap();
                var heard = Heard();
                Host.RemakeLayout(ViewId, grid, from);
                await ReadyAsync($"remake {what}").ConfigureAwait(true);
                NothingStored($"remake {what}", before);
                Refused($"remake {what}", heard, "nothing changed");
                Locked($"remake {what} refused");
            }
        }

        // ---------------------------------------------------------------------------------------------------------------
        // Helpers of these scenarios
        // ---------------------------------------------------------------------------------------------------------------

        /// <summary>[S-19603] What the fit makes of <paramref name="source"/> on <paramref name="display"/>'s metrics, on a scratch layout.</summary>
        private static Arrangement Fit(Arrangement source, Display display)
        {
            var surface = display.Surface.Surface;
            var scratch = ViewState.Create("layouts-check scratch", surface.Grid).FirstLayout;
            LayoutFit.Derive(source, scratch, surface.Screen, surface.DisplayScale, DesktopCell.Grid(DesktopCell.Current, DesktopCell.CurrentLayout));
            return scratch;
        }

        /// <summary>
        /// Stored exactly <paramref name="view"/>'s layout of <paramref name="grid"/> gone and nothing else: the written state is
        /// the one before with that layout's entry taken out.
        /// </summary>
        private void Gone(string what, Snapshot before, string view, GridSpace grid)
        {
            var expected = JsonNode.Parse(before.State)!;
            var layouts = expected["views"]!.AsArray().FirstOrDefault(v => (string?)v?["id"] == view)?["layouts"]?.AsArray();
            var entry = layouts?.FirstOrDefault(l => (int?)l?["grid"]?["columns"] == grid.Cols && (int?)l?["grid"]?["rows"] == grid.Rows);
            if (entry is not null)
            {
                layouts!.Remove(entry);
            }

            var now = Snap();
            Expect(entry is not null && JsonNode.DeepEquals(expected, JsonNode.Parse(now.State)),
                $"{what}: stored exactly '{Host.State.FindView(view)?.Name}' {Grid(grid)} gone, nothing else changed" + Details(entry is null ? ["it was not written before"] : Diff(before, now)));
        }

        /// <summary>Every visible card's painted box on every display but <paramref name="except"/>, by display and widget.</summary>
        private Dictionary<string, Dictionary<string, DipRect>> PaintedOn(Display? except)
        {
            var all = new Dictionary<string, Dictionary<string, DipRect>>(StringComparer.Ordinal);
            foreach (var display in Displays.Where(d => !ReferenceEquals(d, except)))
            {
                all[display.Name] = Shown(display).Widgets
                    .Select(w => display.Surface.CardFor(w.Id))
                    .Where(c => c is { Visibility: Visibility.Visible })
                    .ToDictionary(c => c!.Model.Id, c => Painted(c!), StringComparer.Ordinal);
            }

            return all;
        }

        /// <summary>The displays of <paramref name="before"/> paint every card where they did, pixel for pixel.</summary>
        private void SamePixels(Dictionary<string, Dictionary<string, DipRect>> before, string what)
        {
            var now = PaintedOn(null);
            var off = new List<string>();
            foreach (var (name, cards) in before)
            {
                var then = now.GetValueOrDefault(name) ?? [];
                off.AddRange(cards.Keys.Union(then.Keys).Where(id => !cards.TryGetValue(id, out var a) || !then.TryGetValue(id, out var b) || a != b)
                    .Select(id => $"{name}: {Name(id)} {(cards.TryGetValue(id, out var a) ? Dips(a) : "none")} -> {(then.TryGetValue(id, out var b) ? Dips(b) : "none")}"));
            }

            Expect(off.Count == 0, $"{what}: the other displays ({string.Join(", ", before.Keys)}) paint what they painted, pixel for pixel" + Details(off));
        }

        /// <summary>Every card on <paramref name="display"/> shows its widget's placement in the layout it shows now: none left on an old one.</summary>
        private void CardsOn(Display display, string what)
        {
            var layout = Shown(display);
            var off = layout.Widgets.Where(w => display.Surface.CardFor(w.Id) is { } card && !ReferenceEquals(card.Model, w)).Select(w => Name(w.Id)).ToList();
            Expect(off.Count == 0, $"{what}: every card on {display.Name} holds its placement in the layout it shows ({layout.Widgets.Count})" + Details(off, "an old placement:"));
        }

        private static int Heard()
        {
            lock (Refusals)
            {
                return Refusals.Count;
            }
        }

        /// <summary>The command said <paramref name="words"/> since <paramref name="heard"/>, and not as an error.</summary>
        private void Refused(string what, int heard, string words)
        {
            List<(LogLevel Level, string Message)> said;
            lock (Refusals)
            {
                said = [.. Refusals.Skip(heard).Where(r => r.Message.Contains(words, StringComparison.Ordinal))];
            }

            Expect(said.Count == 1 && said[0].Level < LogLevel.Error, $"{what}: the log says \"{words}\" ({string.Join("; ", said.Select(s => $"{s.Level}"))}), not an error");
        }
    }
}
#endif
