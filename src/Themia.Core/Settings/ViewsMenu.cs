using Themia.App.Shell;
using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Settings;

/// <summary>
/// [S-3541] What the edit bar's Views page reads and writes on one display: the state (every write one
/// change, one undo step), the connected displays (where each view is shown), and the host's view
/// commands, which keep the licence, the display assignments and the undo notice as they are everywhere else.
/// </summary>
public interface IViewsMenuHost
{
    /// <summary>The live state, read as it is now.</summary>
    AppState State { get; }

    /// <summary>[S-842] The display the page is open on: "this display".</summary>
    string DisplayId { get; }

    /// <summary>[S-2313] Every connected display, in Windows' order: where a view is shown, said under its name.</summary>
    IReadOnlyList<MenuDisplay> Displays { get; }

    /// <summary>One change of the state: saved, one undo step.</summary>
    void Mutate(Action<AppState> change, bool relayout = true);

    /// <summary>[S-24390] Add-view mode on this display: the views to choose from, each previewed on the desktop.</summary>
    void Add();

    /// <summary>[S-900] A copy of a view right after it, shown here; within the licence.</summary>
    void Duplicate(string viewId);

    /// <summary>[S-902] Delete a view (never the last), repairing what named it; the undo notice offers it back ([S-881]).</summary>
    void Delete(string viewId);

    /// <summary>[S-901] Move a view into another's place in the order, one undo step.</summary>
    void Reorder(string viewId, string targetId);

    /// <summary>[S-2313] [S-19] Show a view on this display, as a click on its chip in the view bar does.</summary>
    void Show(string viewId);

    /// <summary>[S-24433] Windows' picker for a picture file; <paramref name="chosen"/> gets its full path, nothing on a cancel.</summary>
    void PickImage(Action<string> chosen);

    /// <summary>[S-24434] Whether the picture at <paramref name="path"/> is known to be gone or not to open.</summary>
    bool ImageUnusable(string path);
}

/// <summary>
/// [S-2313] The edit bar's Views page as data, after Karpo's Layouts (karpo-app, Karpo.Core/BarLooks.cs
/// <c>LayoutsRows</c>, docs/widgets.md §585, §595): under "Your views" every view in the user's order, each a card
/// that opens (a thing): its mark in its colour, its name, where it is shown and how many widgets it holds under
/// it, Show on this display, Duplicate and Delete at its head's end, dragged or Ctrl+Up / Down into order; opened, its
/// Name, Icon and Colour, and what it does with new desktop icons. Then "Add a view". Nothing here acts on "the selected view": every line is
/// one view's. Which view a display shows is that display's (the Display page, [S-2314]); Show on this display
/// is a command, as the view bar's chip is. Keys hold the views' ids, so a rename, a language switch or a move
/// keeps what is open open.
/// </summary>
public static class ViewsMenu
{
    /// <summary>[S-2313] The page's lines: the heading, every view's card, then Add a view.</summary>
    public static IReadOnlyList<SettingsLine> Root(IViewsMenuHost host)
    {
        ArgumentNullException.ThrowIfNull(host);

        var views = host.State.Views;
        var lines = new List<SettingsLine>(views.Count + 3)
        {
            new SettingsHeading(Keys.Heading, Str.SettingsPages_Views_Yours.Text()),
        };

        // [S-3732] One move for the whole list: the page drags a card among the cards of the same move.
        Action<int, int> move = (from, to) => Move(host, from, to);
        for (var i = 0; i < views.Count; i++)
        {
            lines.Add(View(host, views[i], new SettingsOrder(i, views.Count, move)));
        }

        lines.Add(new SettingsSeparator("-" + Keys.Add));

        // [S-24390] One button (owner, 2026-12-26: "there should just be an add a view button, not the previews yet").
        lines.Add(new SettingsCommand(Keys.Add, Str.SettingsPages_Views_Add.Text(), Glyphs.Add, host.Add));
        return lines;
    }

    /// <summary>
    /// [S-2313] One view's card: its head (mark, name, where it is shown and its widgets, Show on this display, Duplicate and
    /// Delete), and opened its Name, Icon, Colour, what it does with new desktop icons, how it draws them and the picture it stands on.
    /// </summary>
    private static SettingsSubmenu View(IViewsMenuHost host, ViewState view, SettingsOrder order)
    {
        var id = view.Id;
        var key = Keys.View(id);
        var state = host.State;
        var widgets = Str.Shell_Views_WidgetCount.Plural(view.Widgets.Count);
        var here = ShownOn(state, host.DisplayId) == id;
        var last = state.Views.Count <= 1;

        // [S-24434] Its picture is chosen and cannot be shown.
        var gone = view.BackgroundImage is { } chosen && host.ImageUnusable(chosen);

        SettingsRadio Size(DesktopIconSize value, Str text) => new(
            Keys.IconSize(id) + "/" + value.ToString().ToLowerInvariant(), text.Text(), view.IconSize == value, () => Set(target => target.IconSize = value));
        SettingsRadio Layout(DesktopIconLayout value, Str text) => new(
            Keys.IconLayout(id) + "/" + value.ToString().ToLowerInvariant(), text.Text(), view.IconLayout == value, () => Set(target => target.IconLayout = value));
        void Set(Action<ViewState> set) => host.Mutate(s =>
        {
            if (s.FindView(id) is { } target)
            {
                set(target);
            }
        });

        List<SettingsLine> lines =
        [
            // [S-1707] Its name, kept trimmed as it is typed in its box.
            new SettingsAsk(Keys.Name(id), Str.View_Name_Label.Text(), Glyphs.Rename, Str.View_Name_Label.Text(),
                view.Name, _ => null, name => host.Mutate(s => ViewOps.Rename(s, id, name))),

            // [S-903] Its mark: a glyph, or its initials. [S-20335] Said at its end, never in the icon column its neighbours leave empty.
            new SettingsIcon(Keys.Icon(id), Str.View_Icon_Label.Text(), null,
                string.IsNullOrEmpty(view.Icon) ? null : view.Icon, ViewListRules.Initials(view.Name), Str.Shell_View_Initials.Text(),
                glyph => host.Mutate(s =>
                {
                    if (s.FindView(id) is { } target)
                    {
                        target.Icon = glyph;
                    }
                }))
            {
                GlyphColour = view.Color,
            },

            // [S-3810] The colour its mark is drawn in.
            new SettingsColour(Keys.Colour(id), Str.Shell_View_Colour.Text(), view.Color ?? string.Empty,
                value => host.Mutate(s => ViewOps.SetColor(s, id, value), relayout: false), Str.Shell_View_ColourDefault.Text(), ColorPresets.Windows),

            // [S-5529] Whether an icon new on the desktop is placed on it; off, where it waits is said under it.
            new SettingsToggle(Keys.NewIcons(id), Str.Desktop_ViewIcons_PlaceNew.Text(), Glyphs.Apps, view.NewIcons == NewDesktopIcons.Placed,
                on => host.Mutate(s =>
                {
                    if (s.FindView(id) is { } target)
                    {
                        target.NewIcons = on ? NewDesktopIcons.Placed : NewDesktopIcons.Unplaced;
                    }
                }))
            {
                Value = view.NewIcons == NewDesktopIcons.Placed ? null : Str.Desktop_ViewIcons_Waiting.Format(("view", view.Name)),
            },

            // [S-24430] How its desktop icons are drawn, the setting its desktop's own View › menu sets too.
            new SettingsChoice(Keys.IconSize(id), Str.Desktop_ViewIcons_Size.Text(), Glyphs.View,
            [
                Size(DesktopIconSize.Small, Str.Desktop_Icons_Small),
                Size(DesktopIconSize.Medium, Str.Desktop_Icons_Medium),
                Size(DesktopIconSize.Large, Str.Desktop_Icons_Large),
            ]),
            new SettingsChoice(Keys.IconLayout(id), Str.Desktop_ViewIcons_Layout.Text(), Glyphs.BulletList,
            [
                Layout(DesktopIconLayout.Below, Str.Desktop_Icons_TextBelow),
                Layout(DesktopIconLayout.Beside, Str.Desktop_Icons_TextBeside),
                Layout(DesktopIconLayout.IconOnly, Str.Desktop_Icons_IconOnly),
            ]),

            // [S-24433] The picture it stands on: chosen and taken away by its two buttons, so the card still opens in place.
            new SettingsItem(Keys.Image(id), Str.Shell_Fill_Image.Text(), Glyphs.Photo, ImageTools(host, view))
            {
                Value = view.BackgroundImage is { } image ? BackgroundImage.Name(image) : null,
                PictureFile = gone ? null : view.BackgroundImage,
                Caption = gone ? Str.Shell_Fill_ImageUnusable.Text() : null,
            },
        ];

        return new SettingsSubmenu(key, view.Name, Mark(view), lines)
        {
            Card = true,

            GlyphColour = view.Color,
            Caption = string.Join(" · ", Where(host, id), widgets),
            Order = order,
            Tools =
            [
                // [S-19] [S-20334] A command, as the view bar's chip: the Display page holds which view each display shows. Greyed
                // where it is shown, its name why ([S-2375]).
                new SettingsTool(Keys.Show(id), Glyphs.Display, (here ? Str.SettingsPages_Views_ShownHereNow : Str.SettingsPages_Views_ShowHere).Text(), SettingsToolKey.None)
                {
                    Run = () => host.Show(id),
                    Disabled = here,
                },

                // [S-900] A copy of it, shown here.
                new SettingsTool(key + "/duplicate", Glyphs.Duplicate, Str.App_DuplicateView.Text(), SettingsToolKey.None) { Run = () => host.Duplicate(id) },

                // [S-902] [S-12] Asked first with what goes with it in Windows' dialog ([S-3727]); greyed on the last view.
                new SettingsTool(key + "/delete", Glyphs.Delete, Str.App_DeleteView.Text(), SettingsToolKey.Delete)
                {
                    Confirm = new SettingsConfirm(
                        Str.BarMenus_View_DeleteQuestion.Format(("name", view.Name)),
                        Str.Common_Delete.Text(),
                        () => host.Delete(id),
                        Str.BarMenus_View_DeleteDetail.Format(("widgets", widgets)),
                        Danger: true),
                    Disabled = last,
                },
            ],
        };
    }

    /// <summary>[S-24433] What the row of a view's picture does: another picked, by Windows' picker, and the one there is taken away.</summary>
    private static List<SettingsTool> ImageTools(IViewsMenuHost host, ViewState view)
    {
        var id = view.Id;
        List<SettingsTool> tools =
        [
            new SettingsTool(Keys.Image(id) + "/choose", Glyphs.FolderOpen, Str.Shell_Fill_ImageChoose.Text(), SettingsToolKey.None)
            {
                Run = () => host.PickImage(path => host.Mutate(s => ViewOps.SetBackgroundImage(s, id, path))),
            },
        ];
        if (view.BackgroundImage is not null)
        {
            tools.Add(new SettingsTool(Keys.Image(id) + "/remove", Glyphs.Delete, Str.Shell_Fill_ImageRemove.Text(), SettingsToolKey.Delete)
            {
                Run = () => host.Mutate(s => ViewOps.SetBackgroundImage(s, id, null)),
            });
        }

        return tools;
    }

    /// <summary>
    /// [S-2313] Where a view is shown, under its name: "Shown on this display, DELL U2720Q" (the page's own display
    /// named so, the others by their names, in Windows' order; a display Themia is off on not counted), or that no
    /// display shows it.
    /// </summary>
    public static string Where(IViewsMenuHost host, string viewId)
    {
        ArgumentNullException.ThrowIfNull(host);
        var state = host.State;
        var names = host.Displays
            .Where(d => !state.DisabledMonitors.Contains(d.Id) && ShownOn(state, d.Id) == viewId)
            .Select(d => d.Id == host.DisplayId ? Str.BarMenus_Display_This.Text().ToLowerInvariant() : d.Name)
            .ToList();
        return names.Count == 0
            ? Str.SettingsPages_Views_NotShown.Text()
            : Str.SettingsPages_Views_ShownOn.Format(("displays", string.Join(", ", names)));
    }

    /// <summary>[S-3810] A view's mark: its own icon, or the shared view glyph where it has none.</summary>
    internal static string Mark(ViewState view) => string.IsNullOrEmpty(view.Icon) ? Glyphs.View : view.Icon;

    /// <summary>[S-3732] A drop or Ctrl+arrow: the view at <paramref name="from"/> takes the place of the one at <paramref name="to"/>, as the state holds them now.</summary>
    private static void Move(IViewsMenuHost host, int from, int to)
    {
        var views = host.State.Views;
        if (from == to || from < 0 || to < 0 || from >= views.Count || to >= views.Count)
        {
            return;
        }

        host.Reorder(views[from].Id, views[to].Id);
    }

    /// <summary>
    /// [S-1706] The view a display shows: its own assignment, or the active view when it has none yet
    /// ([S-18]). Read only, unlike <see cref="AppState.ViewForMonitor"/>, which repairs.
    /// </summary>
    public static string ShownOn(AppState state, string displayId)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.MonitorViews.TryGetValue(displayId, out var assigned) && state.FindView(assigned) is not null
            ? assigned
            : state.ActiveView().Id;
    }

    /// <summary>The page's keys that something outside it opens (a deep link, a render, a test).</summary>
    public static class Keys
    {
        /// <summary>"Your views": the section every view's card stands in.</summary>
        public const string Heading = "views";

        public const string Add = "views/add";

        /// <summary>[S-2313] A view's card, by its id: the same in every language and through a rename.</summary>
        public static string View(string viewId) => "view:" + viewId;

        public static string Name(string viewId) => View(viewId) + "/name";

        public static string Icon(string viewId) => View(viewId) + "/icon";

        public static string Colour(string viewId) => View(viewId) + "/colour";

        public static string Show(string viewId) => View(viewId) + "/show";

        /// <summary>[S-5529] A view's switch for new desktop icons.</summary>
        public static string NewIcons(string viewId) => View(viewId) + "/new-icons";

        /// <summary>[S-24430] The size of a view's desktop icons.</summary>
        public static string IconSize(string viewId) => View(viewId) + "/icon-size";

        /// <summary>[S-24430] How a view's desktop icons lay out their names.</summary>
        public static string IconLayout(string viewId) => View(viewId) + "/icon-layout";

        /// <summary>[S-24433] The picture a view stands on.</summary>
        public static string Image(string viewId) => View(viewId) + "/image";
    }
}
