using Microsoft.UI.Xaml;

namespace Themia.App.Widgets;

/// <summary>
/// What a widget view is allowed to ask of the surface it is drawn on.
/// <para>
/// The selection's page is the writer, and the card owns input. A view that needs more — a note,
/// whose text <i>is</i> its config, a list that is typed into — gets it through <see cref="IWidgetSurfaceAware"/> rather than through a static hook or a widened
/// <see cref="IWidgetView.Attach"/>, so nothing that does not need it has to know it exists.
/// </para>
/// </summary>
public interface IWidgetSurface
{
    /// <summary>
    /// Persist the config this view has just changed. Must not re-run layout: a relayout would push
    /// the config back into the control the user is typing in.
    /// </summary>
    void RequestSave();

    /// <summary>
    /// [S-23704] The widget's own stored config: what a view that changes its config writes into before <see cref="RequestSave"/>. The one it was
    /// handed may be a copy (a place at the device's location, [S-2853]), which is never stored. Null where there is no widget behind the view.
    /// </summary>
    Themia.Core.Model.WidgetConfig? Stored => null;

    /// <summary>
    /// Ask for, or give up, the keyboard.
    /// <para>
    /// Outside edit mode the surface carries <c>WS_EX_NOACTIVATE</c>, so it never becomes the
    /// foreground window and no keystroke reaches it — a text box on it would show a caret while the
    /// typing went to whatever app actually had focus. Asking here lifts that for as long as the
    /// widget is being typed into. The cost is inherent to Win32 focus and worth naming: while you
    /// type into a widget, the window you were in loses focus.
    /// </para>
    /// <para>
    /// [S-801] This is the shell's keyboard lease, held for typing: call it from a text box's
    /// GotFocus / LostFocus. A widget that navigates with keys implements <see cref="IWidgetKeys"/>
    /// instead and gets the lease on a click; when its editor closes it keeps the arrows. The lease
    /// ends by itself on Escape, a click elsewhere and the widget going away.
    /// </para>
    /// </summary>
    void RequestTextInput(bool wanted);

    /// <summary>[S-23824] The user asked for a Refresh in the widget's own menu: the host refreshes every widget shown, this one too.</summary>
    void RequestRefresh();

    /// <summary>
    /// [S-25021] Whether something in the widget asks for attention now (it rings, a level warns: <see cref="Attention"/>): while it does the widget
    /// does not fade unused. Said by the frames a view is made of (<c>HeadFrame.Asks</c>).
    /// </summary>
    void AskAttention(bool asks)
    {
        // ignore: nothing fades where this is not the desktop
    }

    /// <summary>[S-25028] The widget's title bar stands on this surface (<paramref name="stands"/>), or left it: the host dresses it as the widget is set.</summary>
    void StandTitle(ITitleBar bar, bool stands)
    {
        // ignore: a surface without a widget of the user's has no look to give it
    }

    /// <summary>
    /// [S-1251] True when the card is a preview (a debug render) rather than a widget on the
    /// desktop. A view whose buttons act on the machine — the power tile — must be inert there.
    /// </summary>
    bool IsPreview => false;

    /// <summary>
    /// [S-16724] A preview whose views read what they show live (the widget gallery's quick toggles: this PC's own state, as a
    /// placed card shows it); it still acts on nothing. False everywhere else.
    /// </summary>
    bool ReadsLive => false;

    /// <summary>
    /// [S-1911] Whether the desktop is in edit mode right now. There a click on a widget selects and
    /// moves it; a view whose whole tile is a button (the power widgets) leaves the press to the card.
    /// </summary>
    bool EditMode => false;

    /// <summary>
    /// [S-3412] The placed widget's id, for state a view keeps across being built again (a view
    /// switch): the gallery's slide. Null where there is no placed widget (a debug render).
    /// </summary>
    string? WidgetId => null;

    /// <summary>
    /// [S-3300] [S-24550] The links of the widgets shown: what they hover and select, shared over every display.
    /// Read in Attach, join with
    /// <see cref="Themia.Core.Links.LinkBoard.Join"/>, dispose the member in Detach. Null where a host
    /// has none.
    /// </summary>
    Themia.Core.Links.LinkBoard? Links => null;

    /// <summary>
    /// [S-11962] [S-11963] Light the whole card as one item in <paramref name="state"/> (the hover fill while it, or the
    /// thing it is, is pointed at; <see cref="Themia.Core.Widgets.ItemState.Rest"/> to let go): the item layer's fill over
    /// the card's whole box, edge to edge, in its corners, under the view. Through <see cref="LinkLook.Card"/> only.
    /// </summary>
    void LightCard(Themia.Core.Widgets.ItemState state)
    {
    }

    /// <summary>
    /// [S-13012] [S-20162] Roll the placed widget up to its head, or let it down (its config an <c>IHeaded</c>): on every
    /// layout of its view, each keeping its open box; no undo step. The head base's own ask (<c>HeadFrame</c>), nothing elsewhere.
    /// </summary>
    void RollUp(bool rolledUp)
    {
        // ignore: a host without a desktop (a debug render) rolls nothing
    }

    /// <summary>[S-20163] A rolled-up widget stands open for now, or that ends: never stored.</summary>
    void Peek(bool open)
    {
        // ignore: as above
    }

    /// <summary>
    /// [S-22211] Go where this widget is set up, as its Set up button does ([S-1862]): its page, at the line its module marks with
    /// <c>WidgetMenuLines.SetsUp</c>. For a message whose one way out is a setting of the widget's own (a folder that is gone).
    /// </summary>
    void RequestSetup()
    {
        // ignore: a host without a desktop (a debug render) has no page to open
    }

    /// <summary>
    /// [S-873] Paint nothing, or paint again: the card drops its fill, border and content, so the
    /// wallpaper shows where it stood. For a widget that has nothing
    /// to show right now (music with nothing playing). Edit mode always shows it, so a hidden widget
    /// can still be found, moved and configured. Not persisted: the view decides it from its state.
    /// </summary>
    void SetHidden(bool hidden);

    /// <summary>
    /// [S-23711] The ground of this widget's full screen: its own card's, over a whole display, painted again as the card is.
    /// <paramref name="leave"/>: full screen has to end now (another app came to the front, edit mode begins). For <c>FullScreen</c>
    /// alone, which disposes it; null where there is no card.
    /// </summary>
    IFullScreenGround? OpenFullScreen(Action leave) => null;
}

/// <summary>[S-23711] What a widget's full screen stands on, for as long as it is open.</summary>
public interface IFullScreenGround : IDisposable
{
    /// <summary>The whole of it, what the popup shows: opaque, in the card's theme and font.</summary>
    FrameworkElement Layer { get; }

    /// <summary>What stands on it.</summary>
    FrameworkElement? Content { set; }
}

/// <summary>Implemented by the few views that edit their own config or take typing.</summary>
public interface IWidgetSurfaceAware
{
    void Bind(IWidgetSurface surface);
}
