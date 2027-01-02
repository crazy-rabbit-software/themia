using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-2008] [S-11874]..[S-11879] The locked desktop's moves, its local grid, desktop icons on the widget
/// grid, the one selection of icons, and when an icon's move becomes the shell's drag.
/// </summary>
public sealed class DesktopGridTests
{
    /// <summary>100 × 100 DIPs: a 10 × 10 grid, one cell 0.1 of the screen.</summary>
    private static readonly ScreenMetrics Ten = new(100, 100);

    private sealed class CardConfig : WidgetConfig
    {
        public override WidgetConfig Clone() => new CardConfig();
    }

    private static void Near(FracRect expected, FracRect? actual)
    {
        Assert.NotNull(actual);
        var a = actual.Value;
        Assert.True(
            Math.Abs(expected.X - a.X) < 1e-9 && Math.Abs(expected.Y - a.Y) < 1e-9 && Math.Abs(expected.W - a.W) < 1e-9 && Math.Abs(expected.H - a.H) < 1e-9,
            $"expected {expected}, was {a}");
    }

    private static WidgetInstance Card(string id, FracRect rect) => new() { Id = id, Config = new CardConfig(), Rect = rect };

    private static WidgetInstance Icon(string id, string key, FracRect rect) => new() { Id = id, Config = new DeskIconFake { Item = key }, Rect = rect };

    // ---- [S-2008] [S-12950] ---------------------------------------------------------------------------

    [Fact]
    public void S2008_dragging_an_icon_moves_it_and_never_turns_on_edit_mode()
    {
        // Regression (owner, 2026-11-15): a widget dragged outside edit mode went into full edit mode. The press there starts no
        // edit-mode press at all; on an icon it is its move.
        Assert.Equal(CardPress.None, CardGestures.Press(editMode: false, leftButton: true, ctrl: false, onHandle: false));
        Assert.True(CardGestures.MovesLocked(editMode: false, preview: false, leftButton: true, isIcon: true, typing: false));
    }

    [Fact]
    public void S12950_outside_edit_mode_every_widget_but_an_icon_is_held_and_edit_mode_holds_none()
    {
        // Owner, 2026-12-25: "the widgets should always be locked when not in edit mode. (except for the icon widgets)".
        var icon = Icon("i", @"C:\d\a.txt", new FracRect(0, 0, 0.1, 0.1));
        var card = Card("clock", new FracRect(0.2, 0, 0.3, 0.2));

        Assert.False(WidgetLock.Holds(editMode: false, WidgetLock.IsIcon(icon)));
        Assert.True(WidgetLock.Holds(editMode: false, WidgetLock.IsIcon(card)));
        Assert.False(WidgetLock.Holds(editMode: true, WidgetLock.IsIcon(icon)));
        Assert.False(WidgetLock.Holds(editMode: true, WidgetLock.IsIcon(card)));
    }

    // ---- [S-12953] [S-11877] [S-11879] The one selection holds icons -------------------------------------

    /// <summary>
    /// [S-12954] The host's one desk as it runs a gesture: lays the view out before each step and again after it, as every
    /// repaint of the icons does, so a rule that forgets across a layout fails here.
    /// </summary>
    private sealed class Desk(ViewState view)
    {
        public DesktopSelection Selection { get; } = new();

        public static string? KeyOf(WidgetInstance w) => DesktopPicks.KeyOf(w, _ => true);

        public void Layout() => Selection.SetLayout(
            view.Design.Widgets.Select(w => (W: w, Key: KeyOf(w))).Where(p => p.Key is not null)
                .Select(p => new DesktopBox(p.Key!, 0, p.W.Rect.X * 100, p.W.Rect.Y * 100, p.W.Rect.W * 100, p.W.Rect.H * 100)),
            _ => null);

        /// <summary>A left click on the icon <paramref name="id"/>.</summary>
        public void Click(string id, bool ctrl = false, bool shift = false)
        {
            var key = KeyOf(view.Design.Widgets.First(w => w.Id == id))!;
            Layout();
            Selection.Press(key, ctrl, shift);
            Layout();
            Selection.Release(key);
            Layout();
        }

        public void Band(BandRect band)
        {
            Layout();
            Selection.BeginBand(ctrl: false, shift: false);
            Layout();
            Selection.Band(DesktopBand.Hits(band, Selection.Ordered));
            Layout();
            Selection.EndBand();
        }

        public void Key(WidgetKey key)
        {
            Layout();
            _ = Selection.Key(key, shift: false);
            Layout();
        }

        public List<string> Selected => DesktopPicks.Selected(view.Design, Selection, KeyOf);

        public List<string> Moving(string held) => DesktopPicks.Moving(view.Design, Selection, held, KeyOf);
    }

    /// <summary>[S-25163] Edit mode selects widgets of every kind: a fence of the selection takes the icons among them.</summary>
    [Fact]
    public void S25163_of_edit_modes_selection_a_fence_takes_the_icons_alone()
    {
        var view = ViewState.Create("Home");
        view.Add(Card("clock", new FracRect(0, 0, 0.2, 0.1)));
        view.Add(Icon("a", @"C:\d\a.txt", new FracRect(0.8, 0, 0.1, 0.1)));
        view.Add(Icon("b", @"C:\d\b.txt", new FracRect(0.8, 0.1, 0.1, 0.1)));
        view.Add(new WidgetInstance { Id = "own", Config = new DeskIconFake { ItemId = "own" }, Rect = new FracRect(0.8, 0.2, 0.1, 0.1) });
        string[] selected = ["own", "clock", "a"];

        Assert.Equal([@"C:\d\a.txt", DesktopItemKeys.Own("own")], DesktopPicks.KeysOf(view.Design, selected.Contains, Desk.KeyOf));
    }

    [Fact]
    public void S12954_icons_are_selected_by_every_gesture_and_no_other_widget_by_any()
    {
        var view = ViewState.Create("Home");
        view.Add(Card("clock", new FracRect(0, 0, 0.2, 0.1)));
        view.Add(Card("tasks", new FracRect(0, 0.2, 0.2, 0.2)));
        view.Add(Icon("a", @"C:\d\a.txt", new FracRect(0.8, 0, 0.1, 0.1)));
        view.Add(Icon("b", @"C:\d\b.txt", new FracRect(0.8, 0.1, 0.1, 0.1)));
        view.Add(new WidgetInstance { Id = "own", Config = new DeskIconFake { ItemId = "own" }, Rect = new FracRect(0.8, 0.2, 0.1, 0.1) });
        var desk = new Desk(view);
        desk.Layout();

        // [S-12953] A card has no key: nothing can reach it.
        Assert.Null(Desk.KeyOf(view.Design.Widgets[0]));
        Assert.Equal(3, desk.Selection.Ordered.Count);

        // Ctrl+click adds; again takes one out.
        desk.Click("a", ctrl: true);
        desk.Click("own", ctrl: true);
        Assert.Equal(["a", "own"], desk.Selected);
        desk.Click("a", ctrl: true);
        Assert.Equal(["own"], desk.Selected);

        // Shift+click: the range; a click on one of the selection selects it alone on the release, across the layouts between.
        desk.Click("a");
        desk.Click("b", shift: true);
        Assert.Equal(["a", "b"], desk.Selected);
        desk.Click("b");
        Assert.Equal(["b"], desk.Selected);

        // The band over everything, the arrows, Ctrl+A.
        desk.Band(new BandRect(0, 0, 100, 100));
        Assert.Equal(["a", "b", "own"], desk.Selected);
        desk.Click("a");
        desk.Key(WidgetKey.Down);
        Assert.Equal(["b"], desk.Selected);
        desk.Key(WidgetKey.SelectAll);
        Assert.Equal(["a", "b", "own"], desk.Selected);
        Assert.False(DesktopPicks.Selects(desk.Selection, view.Design.Widgets[0], Desk.KeyOf));

        // [S-11879] A move carries the selection when it holds the held icon, the held one alone otherwise.
        Assert.Equal(["a", "b", "own"], desk.Moving("a"));
        desk.Click("a");
        Assert.Equal(["b"], desk.Moving("b"));
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    [InlineData(2.0)]
    public void S11879_a_mixed_block_moves_by_one_translation_on_the_grid_without_drift(double scale)
    {
        var screen = new ScreenMetrics(1920 / scale, 1080 / scale);
        var (cols, rows) = GridGeometry.GridDims(screen);
        FracRect[] start = [new(8.0 / cols, 4.0 / rows, 8.0 / cols, 10.0 / rows), new(20.0 / cols, 6.0 / rows, 30.0 / cols, 12.0 / rows)];

        var delta = BlockGeometry.Move(start, 0.1234, 0.0567, screen);
        var moved = start.Select(r => BlockGeometry.Apply(r, delta, screen)).ToArray();

        // One translation for all: the offsets between them never change.
        Assert.Equal(start[1].X - start[0].X, moved[1].X - moved[0].X, 12);
        Assert.Equal(start[1].Y - start[0].Y, moved[1].Y - moved[0].Y, 12);

        // [S-11892] Whole cells: every card on the grid's lines, at every scale.
        foreach (var r in moved)
        {
            Assert.Equal(Math.Round(r.X * cols), r.X * cols, 9);
            Assert.Equal(Math.Round(r.Y * rows), r.Y * rows, 9);
        }
    }

    [Fact]
    public void S11879_icons_dropped_back_on_another_display_keep_their_shape_and_land_on_its_grid()
    {
        // Two icons dragged out and dropped on a display of other DIPs, as the host hands them over (its fractions).
        var screen = new ScreenMetrics(1000, 1000);
        FracRect[] moving = [new(0, 0, 0.08, 0.1), new(0.08, 0, 0.08, 0.1)];
        var dropped = DesktopGrid.Drop(moving, held: 1, 0.5331, 0.4209, screen);

        Near(new FracRect(0.53, 0.42, 0.08, 0.1), dropped[1]);
        Near(new FracRect(0.45, 0.42, 0.08, 0.1), dropped[0]);
        Assert.Same(moving, DesktopGrid.Drop(moving, held: 5, 0.5, 0.5, screen));
    }

    // ---- [S-11878] the drag out ---------------------------------------------------------------------

    [Theory]
    [InlineData(true, true, true, false, false)]   // an icon on the desktop: a move
    [InlineData(true, true, false, false, true)]   // past the desktop (the taskbar, an app's window): the shell's drag
    [InlineData(true, true, true, true, true)]     // over a folder icon on it: the shell's drag
    [InlineData(false, true, false, false, false)] // a card held: never dragged out
    [InlineData(true, false, false, false, false)] // nothing to give (a web link's icon): stays a move
    public void S11878_an_icons_move_becomes_the_shells_drag_only_off_the_desktop_or_over_a_drop_target(bool icon, bool files, bool overDesktop, bool overTarget, bool starts)
        => Assert.Equal(starts, DesktopDragOut.Starts(icon, files, overDesktop, overTarget));
}
