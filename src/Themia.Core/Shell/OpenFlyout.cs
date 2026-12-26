using Themia.Core.Geometry;
using Themia.Core.Settings;

namespace Themia.Core.Shell;

/// <summary>[S-23751] What a press outside the bar and its open flyout does to that flyout.</summary>
public enum OutsidePress
{
    /// <summary>Nothing: none is open, or what was pressed decides itself.</summary>
    Stays,

    /// <summary>It closes at the press, which goes on to do what it does.</summary>
    Closes,

    /// <summary>[S-23752] It closes when the press lets go without having moved: a press that drags leaves it open.</summary>
    ClosesOnClick,
}

/// <summary>
/// [S-2325]..[S-2327] [S-11707] [S-14910] The one flyout of the edit bar open on a display, as one value: none, a settings
/// page's, the selection's, the add page (into a lassoed area or not) the widget gallery or the icon gallery. One
/// at a time: opening one is a step from the one open to it. What the bar marks as open is read from it.
/// </summary>
public abstract record OpenFlyout
{
    private OpenFlyout()
    {
    }

    /// <summary>Nothing open.</summary>
    public static OpenFlyout None { get; } = new Nothing();

    /// <summary>[S-2343] The selection's page.</summary>
    public static OpenFlyout Selection { get; } = new SelectionPage();

    /// <summary>[S-14910] The widget gallery.</summary>
    public static OpenFlyout Gallery { get; } = new WidgetGallery();

    /// <summary>[S-23460] The icon gallery.</summary>
    public static OpenFlyout Icons { get; } = new IconGallery();

    /// <summary>[S-2327] <paramref name="page"/>'s flyout.</summary>
    public static OpenFlyout Of(SettingsPageId page) => new Page(page);

    /// <summary>[S-11707] [S-13018] The add page, placing into <paramref name="area"/> (a lassoed area of the display) or after the pointer.</summary>
    public static OpenFlyout Adding(FracRect? area = null) => new Add(area);

    /// <summary>Whether a flyout is open.</summary>
    public bool IsOpen => this is not Nothing;

    /// <summary>The settings page whose flyout is open; null for any other.</summary>
    public SettingsPageId? PageId => (this as Page)?.Id;

    /// <summary>[S-2343] The selection's page is open.</summary>
    public bool IsSelection => this is SelectionPage;

    /// <summary>[S-11707] The add page is open.</summary>
    public bool IsAdd => this is Add;

    /// <summary>[S-14910] The widget gallery is open.</summary>
    public bool IsGallery => this is WidgetGallery;

    /// <summary>[S-23460] The icon gallery is open.</summary>
    public bool IsIcons => this is IconGallery;

    /// <summary>[S-13018] The lassoed area the open add page places into; null for none.</summary>
    public FracRect? AddArea => (this as Add)?.Area;

    /// <summary>A page of the bar's flyout layer stands open (a settings page's, the selection's).</summary>
    public bool HoldsPage => this is Page or SelectionPage;

    /// <summary>
    /// [S-24183] Whether what is open is about how the widgets look: the bar's Appearance page, or the selection's page standing on its
    /// Appearance tab (<paramref name="tab"/>, the key of the tab shown). The widgets then stand without edit mode's lines and marks.
    /// </summary>
    public bool JudgesLook(string? tab) => this switch
    {
        Page { Id: SettingsPageId.Appearance } => true,
        SelectionPage => string.Equals(tab, nameof(SelectionTab.Appearance), StringComparison.OrdinalIgnoreCase),
        _ => false,
    };

    /// <summary>
    /// [S-23751] What a press outside it and the bar does to it, the galleries as every page. <paramref name="onWidget"/>: the
    /// press is on a widget, whose click opens and closes the selection's page itself ([S-23592]). [S-23752]
    /// <paramref name="takesIcons"/>: the icon gallery shows Not on view, onto which icons are dragged off the desktop.
    /// </summary>
    public OutsidePress PressedOutside(bool onWidget, bool takesIcons) => this switch
    {
        Nothing => OutsidePress.Stays,
        SelectionPage when onWidget => OutsidePress.Stays,
        IconGallery when takesIcons => OutsidePress.ClosesOnClick,
        _ => OutsidePress.Closes,
    };

    private sealed record Nothing : OpenFlyout;

    private sealed record Page(SettingsPageId Id) : OpenFlyout;

    private sealed record SelectionPage : OpenFlyout;

    private sealed record Add(FracRect? Area) : OpenFlyout;

    private sealed record WidgetGallery : OpenFlyout;

    private sealed record IconGallery : OpenFlyout;
}
