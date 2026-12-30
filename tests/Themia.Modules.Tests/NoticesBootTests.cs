using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Storage;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-880]..[S-883] the notice stack's rules, [S-890] the crash-loop guard, [S-893] the first-run layout.
/// </summary>
public sealed class NoticesBootTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "themia-boot-" + Guid.NewGuid().ToString("n"));

    public void Dispose()
    {
        if (Directory.Exists(_dir))
        {
            Directory.Delete(_dir, recursive: true);
        }
    }

    // ---------------------------------------------------------------------------------------
    // Notices
    // ---------------------------------------------------------------------------------------

    [Fact]
    public void S880_every_notice_has_its_own_id()
    {
        var a = Notice.Info("a");
        var b = Notice.Info("a");

        Assert.NotEqual(a.Id, b.Id);
        Assert.Equal(NoticeKind.Info, a.Kind);
        Assert.Equal(NoticeKind.Error, Notice.Error("x").Kind);
    }

    [Fact]
    public void S881a_a_notice_of_a_title_alone_is_one_line_with_or_without_its_button()
    {
        // Regression (owner, 2026-11-21): "the toast on the bottom right has a weird shape if there is not desctiption in
        // it, the spacing on the bottom is too big". A title alone is one line, centred in the notice; a detail line is not.
        Assert.True(Notice.Info("Deleted 3 widgets").OneLine);
        Assert.True(new Notice(NoticeKind.Info, "Deleted 3 widgets") { Action = new NoticeAction("Undo", () => { }) }.OneLine);
        Assert.True(Notice.Warning("Paused", "  ").OneLine);
        Assert.False(Notice.Error("Default output not changed", "Windows did not allow it.").OneLine);
    }

    [Fact]
    public void S882_at_most_three_show_and_the_oldest_goes_first()
    {
        var stack = new NoticeStack();
        var first = Notice.Info("1");
        stack.Push(first);
        stack.Push(Notice.Info("2"));
        stack.Push(Notice.Info("3"));

        var removed = stack.Push(Notice.Info("4"));

        Assert.Equal([first], removed);
        Assert.Equal(["2", "3", "4"], stack.Visible.Select(n => n.Title));
    }

    [Fact]
    public void S882_a_keyed_notice_replaces_its_namesake_and_becomes_the_newest()
    {
        var stack = new NoticeStack();
        var first = new Notice(NoticeKind.Info, "Undid move") { Key = "undo" };
        stack.Push(first);
        stack.Push(Notice.Info("other"));

        var removed = stack.Push(new Notice(NoticeKind.Info, "Undid delete") { Key = "undo" });

        Assert.Equal([first], removed);
        Assert.Equal(["other", "Undid delete"], stack.Visible.Select(n => n.Title));
    }

    [Fact]
    public void S882_a_sticky_notice_is_pushed_out_last()
    {
        var stack = new NoticeStack();
        var sticky = new Notice(NoticeKind.Warning, "safe mode") { Sticky = true };
        stack.Push(sticky);
        stack.Push(Notice.Info("2"));
        stack.Push(Notice.Info("3"));

        var removed = stack.Push(Notice.Info("4"));

        Assert.Equal("2", Assert.Single(removed).Title);
        Assert.Contains(sticky, stack.Visible);
    }

    [Fact]
    public void S882_dismiss_takes_one_down()
    {
        var stack = new NoticeStack();
        var a = Notice.Info("a");
        stack.Push(a);

        Assert.True(stack.Dismiss(a.Id));
        Assert.False(stack.Dismiss(a.Id));
        Assert.Empty(stack.Visible);
    }

    [Fact]
    public void S883_lifetime_grows_with_weight_and_with_a_button()
    {
        Assert.Equal(TimeSpan.FromSeconds(4), NoticeStack.Lifetime(Notice.Info("i")));
        Assert.Equal(TimeSpan.FromSeconds(6), NoticeStack.Lifetime(Notice.Warning("w")));
        Assert.Equal(TimeSpan.FromSeconds(8), NoticeStack.Lifetime(Notice.Error("e")));

        var withAction = new Notice(NoticeKind.Info, "Deleted") { Action = new NoticeAction("Undo", () => { }) };
        Assert.Equal(TimeSpan.FromSeconds(7), NoticeStack.Lifetime(withAction));

        Assert.Null(NoticeStack.Lifetime(new Notice(NoticeKind.Error, "safe") { Sticky = true }));
    }

    // ---------------------------------------------------------------------------------------
    // Boot guard
    // ---------------------------------------------------------------------------------------

    private BootGuard Guard() => new(Path.Combine(_dir, BootGuard.FileName));

    [Fact]
    public void S890_the_third_start_in_a_row_without_getting_stable_is_safe()
    {
        Assert.False(Guard().Begin());
        Assert.False(Guard().Begin());
        Assert.True(Guard().Begin());
        Assert.Equal(3, Guard().Read());
    }

    [Fact]
    public void S890_a_stable_start_clears_the_count()
    {
        Guard().Begin();
        Guard().Begin();
        Guard().MarkStable();

        Assert.Equal(0, Guard().Read());
        Assert.False(Guard().Begin());
    }

    [Fact]
    public void S890_a_corrupt_counter_starts_over_rather_than_trapping_the_app()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, BootGuard.FileName), "not a number");

        Assert.Equal(0, Guard().Read());
        Assert.False(Guard().Begin());
        Assert.Equal(1, Guard().Read());
    }

    [Fact]
    public void S890_marking_stable_with_no_counter_is_harmless()
    {
        Guard().MarkStable();
        Assert.Equal(0, Guard().Read());
    }

    [Fact]
    public void S20080_a_surface_closed_before_it_was_drawn_does_not_leave_the_start_unfinished()
    {
        // Regression (owner, 2026-12-22: "sometimes themia pauses regardless"): two surfaces were counted at the start; a
        // display change closed one before it had laid out, the count never reached zero, and after two such starts the
        // next paused every widget.
        var start = new StartWatch(Guard());

        start.Surfaces([false, false]);
        start.Surfaces([true, false]);
        Assert.Equal(1, Guard().Read());

        start.Surfaces([true]);
        Assert.Equal(0, Guard().Read());
    }

    [Fact]
    public void S20080_a_start_that_never_lays_out_still_counts_against_the_next()
    {
        new StartWatch(Guard()).Surfaces([false]);
        new StartWatch(Guard()).Surfaces([true, false]);

        var third = new StartWatch(Guard());

        Assert.True(third.Safe);
        third.Surfaces([true, true]);
        Assert.True(third.Safe);
        Assert.Equal(3, Guard().Read());
    }

    [Fact]
    public void S20081_starting_the_last_paused_widget_by_hand_ends_safe_mode_for_the_next_start_too()
    {
        // Regression: only the notice's "Start widgets" ended safe mode. Widgets started one by one left it on, so the next
        // view switched to, and every later start of the app, came up paused again.
        Guard().Begin();
        Guard().Begin();
        var start = new StartWatch(Guard());
        Assert.True(start.Safe);

        Assert.False(start.Started(stillPaused: 1));
        Assert.True(start.Safe);

        Assert.True(start.Started(stillPaused: 0));
        Assert.False(start.Safe);
        Assert.False(new StartWatch(Guard()).Safe);
    }

    [Fact]
    public void S892_a_reset_keeps_the_current_settings_under_their_own_name()
    {
        var path = SettingsTransfer.BackupPath(
            Path.Combine("C:", "data", "state.json"),
            new DateTime(2026, 10, 4, 9, 5, 7),
            SettingsTransfer.ResetOccasion);

        Assert.Equal(Path.Combine("C:", "data", "state.before-reset-20261004-090507.json"), path);
    }

    [Fact]
    public void S892_a_reset_is_the_first_run_desktop_and_keeps_start_with_windows()
    {
        var state = AppState.CreateDefault();
        state.Preferences.RunAtStartup = true;
        state.Design.CornerRadiusPx = 20;
        state.Views.Add(ViewState.Create("Extra"));

        SettingsTransfer.Apply(state, AppState.CreateDefault());

        Assert.True(state.Preferences.RunAtStartup);
        Assert.Equal(new DesignState().CornerRadiusPx, state.Design.CornerRadiusPx);
        Assert.Equal(2, state.Views.Count);
        Assert.Equal(AppState.CreateDefault().Views[0].Widgets.Count, state.Views[0].Widgets.Count);
    }

    // ---------------------------------------------------------------------------------------
    // First run
    // ---------------------------------------------------------------------------------------

    [Fact]
    public void S893_a_fresh_profile_gets_a_home_and_a_work_view()
    {
        var state = AppState.CreateDefault();

        Assert.Equal(2, state.Views.Count);
        Assert.Equal(Str.Shell_View_HomeName.Text(), state.Views[0].Name);
        Assert.Equal(Str.Shell_View_WorkName.Text(), state.Views[1].Name);
        Assert.Equal(state.Views[0].Id, state.ActiveViewId);
        Assert.NotEqual(state.Views[0].Id, state.Views[1].Id);
        Assert.True(state.Views.Count <= Themia.Core.Licensing.LicenseRules.FreeViewLimit);
    }

    [Fact]
    public void S893_home_is_weather_clock_meters_quick_settings_a_fence_and_a_note()
    {
        var widgets = AppState.CreateDefault().Views[0].Design.Widgets;

        // The clock first, so it is the one drawn on top.
        Assert.Equal(
            [
                new WidgetId("clock"), new WidgetId("weatherNow"),
                new WidgetId("cpu"), new WidgetId("memory"), new WidgetId("gpu"), new WidgetId("network"),
                new WidgetId("quickToggle"), new WidgetId("quickToggle"), new WidgetId("quickToggle"),
                new WidgetId("quickToggle"), new WidgetId("quickToggle"), new WidgetId("quickToggle"),
                new WidgetId("fence"), new WidgetId("notes"),
            ],
            widgets.Select(w => w.Kind));

        var clock0 = widgets[0];
        var clock = Assert.IsType<ClockConfig>(clock0.Config);
        Assert.Equal(ClockStyle.Digital, clock.Style);
        Assert.False(clock.DrawsSeconds);

        // No desktop icon is seeded, of either source: Windows' own desktop icons arrive as desktop items
        // through the reconcile ([S-5500], [S-5520]), and an own icon is the user's to add.
        Assert.DoesNotContain(widgets, w => w.Kind == new WidgetId("desktopItem"));

        Assert.IsType<WeatherNowConfig>(widgets[1].Config);
        Assert.IsType<CpuConfig>(widgets[2].Config);
        Assert.IsType<MemoryConfig>(widgets[3].Config);
        Assert.IsType<GpuConfig>(widgets[4].Config);
        Assert.IsType<NetworkConfig>(widgets[5].Config);

        // The clock and the weather sit on the wallpaper: no card. The clock's time ends at the right.
        Assert.All(widgets.Take(2), w => Assert.Equal(FillKind.Transparent, w.Background.Kind));
        Assert.All(widgets.Skip(2), w => Assert.Equal(FillKind.Default, w.Background.Kind));
        Assert.Equal(ContentAlign.Right, clock0.Align);
        Assert.All(widgets, w => Assert.Equal(FillKind.Default, w.ItemBackground.Kind));
        AssertInsideAndApart(widgets);
    }

    /// <summary>[S-20903] The area the ready-made views state holds every box of them: their lowest and their rightmost included.</summary>
    [Fact]
    public void S20903_every_ready_made_view_stands_inside_the_visible_area_it_states()
    {
        foreach (var view in AppState.CreateDefault().Views)
        {
            Assert.Equal((256, 144), (view.Design.Grid.Cols, view.Design.Grid.Rows));
            var area = Assert.NotNull(view.Design.KnownArea);
            Assert.Equal((256, 139), (area.Cols, area.Rows));
            var boxes = view.Design.Widgets.Select(w => Themia.Core.Geometry.GridBoxes.Cells(w.Rect, view.Design.Grid).Box).ToList();
            Assert.InRange(boxes.Max(b => b.Bottom), 1, area.Rows);
            Assert.InRange(boxes.Max(b => b.Right), 1, area.Cols);
        }
    }

    /// <summary>[S-24810] Nothing stands at an edge: a cell of wallpaper on every side, over the taskbar too; the clock and the meters end on it.</summary>
    [Fact]
    public void S24810_the_first_runs_views_stand_a_cell_off_the_edges()
    {
        foreach (var view in AppState.CreateDefault().Views)
        {
            var boxes = view.Design.Widgets.Select(w => Themia.Core.Geometry.GridBoxes.Cells(w.Rect, view.Design.Grid).Box).ToList();
            Assert.Equal((1, 1), (boxes.Min(b => b.X), boxes.Min(b => b.Y)));
            Assert.Equal(255, boxes.Max(b => b.Right));
            Assert.InRange(boxes.Max(b => b.Bottom), 1, 138);
        }

        Assert.Equal(138, AppState.CreateDefault().Views[0].Design.Widgets.Max(w => Themia.Core.Geometry.GridBoxes.Cells(w.Rect, Arrangement.DesignGrid).Box.Bottom));
    }

    [Fact]
    public void S893_the_quick_settings_line_up_along_the_top_centre()
    {
        var toggles = AppState.CreateDefault().Views[0].Design.Widgets.Where(w => w.Kind == new WidgetId("quickToggle")).ToList();

        Assert.All(toggles, t => Assert.Equal(1.0 / 144, t.Y, 9));
        Assert.All(toggles, t => Assert.Equal(toggles[0].W, t.W, 9));
        for (var i = 1; i < toggles.Count; i++)
        {
            Assert.Equal(toggles[i - 1].X + toggles[i - 1].W, toggles[i].X, 9);
        }

        var middle = (toggles[0].X + toggles[^1].X + toggles[^1].W) / 2;
        Assert.InRange(middle, 0.49, 0.51);
    }

    [Fact]
    public void S893_work_is_a_clock_calendar_tasks_and_notes()
    {
        var widgets = AppState.CreateDefault().Views[1].Design.Widgets;

        Assert.Equal(
            [new WidgetId("clock"), new WidgetId("calendar"), new WidgetId("tasks"), new WidgetId("notes")],
            widgets.Select(w => w.Kind));

        var clock = Assert.IsType<ClockConfig>(widgets[0].Config);
        Assert.Equal(ClockStyle.Digital, clock.Style);
        Assert.False(clock.DrawsSeconds);
        Assert.Equal(FillKind.Transparent, widgets[0].Background.Kind);

        Assert.Equal(MonthStyle.Events, Assert.IsType<CalendarWidgetConfig>(widgets[1].Config).Style);
        Assert.Equal(Themia.Sdk.Items.ItemDensity.Compact, Assert.IsType<TasksConfig>(widgets[2].Config).Density);
        Assert.All(widgets.Skip(1), w => Assert.Equal(FillKind.Default, w.Background.Kind));
        AssertInsideAndApart(widgets);
    }

    [Fact]
    public void S893_the_first_run_desktop_holds_nobodys_data()
    {
        var widgets = AppState.CreateDefault().Views.SelectMany(v => v.Widgets).ToList();

        var weather = Assert.IsType<WeatherNowConfig>(Assert.Single(widgets, w => w.Kind == new WidgetId("weatherNow")).Config);
        Assert.Null(weather.Latitude);
        Assert.Null(weather.Longitude);
        Assert.Equal(string.Empty, weather.LocationName);

        var calendar = Assert.IsType<CalendarWidgetConfig>(Assert.Single(widgets, w => w.Kind == new WidgetId("calendar")).Config);
        Assert.Empty(calendar.AccountIds);
        Assert.Empty(calendar.Calendars);
        Assert.Empty(calendar.CalendarColors);

        var tasks = Assert.IsType<TasksConfig>(Assert.Single(widgets, w => w.Kind == new WidgetId("tasks")).Config);
        Assert.Empty(tasks.AccountIds);
        Assert.Empty(tasks.Lists);
        Assert.Empty(tasks.LocalListIds);

        // The notes are made on first show, as for any new Notes widget: Home's is the introduction ([S-24807]), Work's an empty one.
        var notes = widgets.Where(w => w.Kind == new WidgetId("notes")).Select(w => Assert.IsType<NotesConfig>(w.Config)).ToList();
        Assert.Equal([true, false], notes.Select(n => n.Introduces));
        Assert.All(notes, n => Assert.Null(n.NoteId));

        // The fence is empty until the desktop is read.
        Assert.Empty(Assert.IsAssignableFrom<IHoldsDesktopItems>(Assert.Single(widgets, w => w.Kind == new WidgetId("fence")).Config).Items);
    }

    [Fact]
    public void S24808_the_desktops_icons_arrive_in_homes_fence_and_free_on_work()
    {
        const string desk = @"C:\Users\a\Desktop\";
        var state = AppState.CreateDefault();
        List<Themia.Sdk.DesktopItem> first =
        [
            new("::{645FF040-5081-101B-9F08-00AA002F954E}", "Recycle Bin", DesktopItemKind.ShellItem),
            new(desk + "Plans", "Plans", DesktopItemKind.Folder),
            new(desk + "Game.lnk", "Game", DesktopItemKind.Shortcut),
            new(desk + "odd", "odd", DesktopItemKind.File),
        ];
        Read(first);

        var fence = state.Views[0].Widgets.Select(w => w.Config).OfType<IHoldsDesktopItems>().Single();
        Assert.Equal(first.Select(i => i.Key).Order(), fence.Items.Order());
        Assert.Empty(Themia.Core.Desktop.DesktopViews.Free(state.Views[0]));
        Assert.Equal(4, Themia.Core.Desktop.DesktopViews.Free(state.Views[1]).Count());

        // One that comes later joins them.
        Read([.. first, new(desk + "later.txt", "later.txt", DesktopItemKind.File)]);
        Assert.Contains(desk + "later.txt", fence.Items);

        void Read(IReadOnlyList<Themia.Sdk.DesktopItem> listing) => Themia.Core.Desktop.DesktopReconcile.Apply(
            state, Themia.Core.Desktop.DesktopReconcile.Plan(state, listing, []), new ScreenMetrics(2560, 1440), _ => new SizeDip(80, 100), (item, rect) =>
            {
                var icon = WidgetInstance.Create(new WidgetId("desktopItem"), rect);
                ((IDesktopItemConfig)icon.Config).Item = item.Key;
                return icon;
            });
    }

    [Fact]
    public void S24809_the_first_runs_weather_is_the_weather_here()
    {
        var weather = AppState.CreateDefault().Views.SelectMany(v => v.Widgets).Single(w => w.Kind == new WidgetId("weatherNow")).Config;
        Assert.True(((IPlaced)weather).UseDeviceLocation);
        Assert.False(Themia.Core.Widgets.WidgetSetup.Needed(weather, FeatureSet.None));
    }

    [Fact]
    public void S893_every_seeded_id_is_new_on_each_call()
    {
        static IEnumerable<string> Ids(AppState state) => state.Views.Select(v => v.Id)
            .Concat(state.Views.SelectMany(v => v.Widgets).Select(w => w.Id));

        var ids = Ids(AppState.CreateDefault()).Concat(Ids(AppState.CreateDefault())).ToList();

        Assert.Equal(ids.Count, ids.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void S893_load_validation_changes_nothing_in_the_first_run_desktop()
    {
        var state = AppState.CreateDefault();
        var before = state.Views.SelectMany(v => v.Design.Widgets).Select(w => (w.Kind, w.Rect)).ToList();

        Assert.Empty(StateRepair.Repair(state));
        Assert.Equal(before, state.Views.SelectMany(v => v.Design.Widgets).Select(w => (w.Kind, w.Rect)));

        // The same through the file's own parse: written and read back, nothing needs repair.
        var written = SettingsTransfer.Serialize(state);
        var parsed = StateDocument.Parse(written);
        Assert.NotNull(parsed.State);
        Assert.Empty(parsed.Repairs);
        Assert.Equal(written, SettingsTransfer.Serialize(parsed.State!));
    }

    /// <summary>Every widget inside the screen and none overlapping another.</summary>
    private static void AssertInsideAndApart(IReadOnlyList<WidgetInstance> widgets)
    {
        foreach (var w in widgets)
        {
            Assert.InRange(w.X, 0, 1 - w.W);
            Assert.InRange(w.Y, 0, 1 - w.H);
        }

        for (var i = 0; i < widgets.Count; i++)
        {
            for (var j = i + 1; j < widgets.Count; j++)
            {
                // In whole cells: neighbours that touch (the meters) share an edge, and a fraction of one is rounded.
                var a = Themia.Core.Geometry.GridBoxes.Cells(widgets[i].Rect, Arrangement.DesignGrid).Box;
                var b = Themia.Core.Geometry.GridBoxes.Cells(widgets[j].Rect, Arrangement.DesignGrid).Box;
                var overlap = a.X < b.X + b.W && b.X < a.X + a.W && a.Y < b.Y + b.H && b.Y < a.Y + a.H;
                Assert.False(overlap, $"{widgets[i].Kind} overlaps {widgets[j].Kind}");
            }
        }
    }

    [Fact]
    public void S893_the_seed_is_data_and_a_widget_this_build_lacks_is_left_out()
    {
        // Ids and fragments only: the seed names no config type, so a widget can move out of Core.
        var seeds = FirstRunDesktop.Home.Concat(FirstRunDesktop.Work).ToList();
        Assert.All(seeds, s => Assert.True(WidgetPick.TryParse(s.Id, out _), s.Id));

        Assert.Null(FirstRunDesktop.Build(new FirstRunDesktop.Seed("notInThisBuild", new FracRect(0, 0, 0.1, 0.1))));
        var view = FirstRunDesktop.View("v", [new("notInThisBuild", new FracRect(0, 0, 0.1, 0.1)), new("clock", new FracRect(0, 0, 0.1, 0.1))]);
        Assert.Equal([new WidgetId("clock")], view.Widgets.Select(w => w.Kind));
    }

    [Fact]
    public async Task S893_the_first_run_desktop_survives_a_save_and_load()
    {
        Directory.CreateDirectory(_dir);
        var path = Path.Combine(_dir, "state.json");
        var store = new AppStateStore(path);
        var state = AppState.CreateDefault();

        store.SaveSoon(StateSnapshot.Take(state));
        await store.FlushAsync();

        var loaded = new AppStateStore(path).Load();
        Assert.Equal(LoadOutcome.Loaded, loaded.Outcome);
        Assert.Equal(2, loaded.State.Views.Count);
        Assert.Equal(state.Views[0].Widgets.Select(w => w.Kind), loaded.State.Views[0].Widgets.Select(w => w.Kind));
        Assert.Equal(
            [new WidgetId("clock"), new WidgetId("calendar"), new WidgetId("tasks"), new WidgetId("notes")],
            loaded.State.Views[1].Widgets.Select(w => w.Kind));
    }
}
