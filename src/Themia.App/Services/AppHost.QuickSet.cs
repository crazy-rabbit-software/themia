using Themia.App.Widgets;
using Themia.Sdk.WinUI;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Sdk;

namespace Themia.App.Services;

/// <summary>
/// [S-3703]/[S-3704] The selection page's writes: header, background, item background ([S-6521]), scale
/// ([S-6531]), alignment ([S-6584]) and title, of the widgets it names (the selection); a shared setting set on every widget that holds it ([S-11751]).
/// Each through <see cref="Mutate"/>, one change each.
/// </summary>
internal sealed partial class AppHost
{
    /// <summary>[S-11754] The selection page's model on the display showing <paramref name="shown"/>; null while nothing there is selected.</summary>
    public SelectionModel? SelectionModelFor(Arrangement? shown) => SelectionPage.Of(State, Selection, shown);

    /// <summary>[S-20051] What the widgets stand on, their card or nothing, in one step.</summary>
    public void SetGround(IReadOnlyList<string> ids, WidgetGround ground) => Change(ids, (view, of) => QuickSet.SetGround(view, of, State.Design.Background, ground));

    /// <summary>[S-3703] [S-6566] The widgets' background, in one step.</summary>
    public void SetBackground(IReadOnlyList<string> ids, FillChoice fill) => Change(ids, (view, of) => QuickSet.SetBackground(view, of, State.Design.Background, fill));

    /// <summary>[S-6593] The widgets' background image (a picture file's full path, or empty for none), in one step.</summary>
    public void SetBackgroundImage(IReadOnlyList<string> ids, string path) => Change(ids, (view, of) => QuickSet.SetBackgroundImage(view, of, State.Design.Background, path));

    /// <summary>[S-24839] How much of their background image shows, in one step.</summary>
    public void SetBackgroundImageOpacity(IReadOnlyList<string> ids, double opacity) => Change(ids, (view, of) => QuickSet.SetBackgroundImageOpacity(view, of, State.Design.Background, opacity));

    /// <summary>[S-6521] The widgets' own item background (the ones that have items, [S-6571]), in one step.</summary>
    public void SetItemBackground(IReadOnlyList<string> ids, FillChoice fill) => Change(ids, (view, of) => QuickSet.SetItemBackground(view, of, fill));

    /// <summary>[S-6544] The widgets' own item text colour, or empty for the app-wide one, in one step.</summary>
    public void SetItemText(IReadOnlyList<string> ids, ColourPair colours) => Change(ids, (view, of) => QuickSet.SetItemText(view, of, colours));

    /// <summary>[S-25016] The tone of the widgets' file icons (the ones that show some), in one step.</summary>
    public void SetIconTint(IReadOnlyList<string> ids, FillChoice tint) => Change(ids, (view, of) => QuickSet.SetIconTint(view, of, tint));

    /// <summary>[S-25020] Whether the widgets stay whole while the others fade unused, in one step.</summary>
    public void SetNeverFades(IReadOnlyList<string> ids, bool never) => Change(ids, (view, of) => QuickSet.SetNeverFades(view, of, never));

    /// <summary>[S-25025] The font of the widgets' titles, empty for their card's, in one step.</summary>
    public void SetTitleFont(IReadOnlyList<string> ids, string font) => Change(ids, (view, of) => QuickSet.SetTitleFont(view, of, font));

    /// <summary>[S-25026] The colour of their titles, or none for the theme's, in one step.</summary>
    public void SetTitleColour(IReadOnlyList<string> ids, ColourPair colours) => Change(ids, (view, of) => QuickSet.SetTitleColour(view, of, colours));

    /// <summary>[S-25027] Whether their title bars show their buttons only while they are used, in one step.</summary>
    public void SetTitleButtonsOnHover(IReadOnlyList<string> ids, bool onHover) => Change(ids, (view, of) => QuickSet.SetTitleButtonsOnHover(view, of, onHover));

    /// <summary>[S-24919] One colour of the widgets' own, or none for the theme's, in one step.</summary>
    public void SetColour(IReadOnlyList<string> ids, Themia.Sdk.Kit.ColourRole role, ColourPair colours) => Change(ids, (view, of) => QuickSet.SetColour(view, of, role, colours));

    /// <summary>[S-24919] All of the widgets' own colours back to the theme's, in one step.</summary>
    public void ResetColours(IReadOnlyList<string> ids) => Change(ids, QuickSet.ResetColours);

    /// <summary>[S-6531] The widgets' own content scale, in one step.</summary>
    public void SetScale(IReadOnlyList<string> ids, double scale) => Change(ids, (view, of) => QuickSet.SetScale(view, of, scale));

    /// <summary>[S-6584] Where the widgets that can align ([S-6581]) draw their content, in one step.</summary>
    public void SetAlign(IReadOnlyList<string> ids, ContentAlign align) => Change(ids, (view, of) => QuickSet.SetAlign(view, of, align));

    /// <summary>[S-6008] The widgets' style, in one step. Only widgets of a kind with that style change.</summary>
    public void SetStyle(IReadOnlyList<string> ids, int style) => Change(ids, (view, of) => QuickSet.SetStyle(view, of, style));

    /// <summary>
    /// [S-11751] <paramref name="setting"/> set to <paramref name="from"/>'s value (the copy its line
    /// wrote) on every one of <paramref name="ids"/> that holds it: one mutation, nothing where all agree already.
    /// </summary>
    public void SetShared(SharedSetting setting, IReadOnlyList<string> ids, WidgetConfig from)
    {
        ArgumentNullException.ThrowIfNull(setting);
        ArgumentNullException.ThrowIfNull(from);
        if (SelectionView is { } view && view.Widgets.Any(w => ids.Contains(w.Id, StringComparer.Ordinal) && setting.Holds(w.Config) && !setting.Same(from, w.Config)))
        {
            Mutate(_ => QuickSet.SetShared(view, ids, setting, from));
        }
    }

    /// <summary>
    /// [S-3719] One widget's own lines on its page, over its live config; a change they
    /// make in place is landed through the host's one landing path ([S-15662]: that widget's change, [S-15660]). Null for a widget that is gone.
    /// [S-3749] <paramref name="openSetting"/> opens a link row's level on the display the menu is on.
    /// </summary>
    public WidgetMenuLines? WidgetMenuLines(string widgetId, Action<SettingLink>? openSetting)
        => Find(widgetId) is var (_, widget) && widget is not null ? ModuleHost.MenuLines(widget.Kind, widget.Config, () => Land(null, [new Landing(widget.Id, Config: widget.Config)], UndoAction.Change), openSetting) : null;

    /// <summary>The selection's view, the widgets of <paramref name="ids"/> in it changed by <paramref name="change"/> in one step.</summary>
    private void Change(IReadOnlyList<string> ids, Func<ViewState, IReadOnlyList<string>, int> change)
    {
        if (SelectionView is { } view)
        {
            var of = ids.ToList();
            Mutate(_ => change(view, of));
        }
    }
}
