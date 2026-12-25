using Microsoft.UI.Xaml.Input;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk.Bases.Head;

namespace Themia.Sdk.WinUI.Bases.Head;

/// <summary>
/// [S-20160]..[S-20164] Rolling up, the one mechanism of every kind with a head (owner, 2026-12-22, WR-142: "rolling up fences
/// should be extended to other widgets as well"): a click on the head rolls the widget up or lets it down, a double-click that
/// renames takes its first click back, its search opens a rolled-up widget while it is open (never the pointer, WR-190), and
/// the card's menu has Roll up and Unroll. All of it only while the widget's option is on (<see cref="HeadConfig.RollUp"/>).
/// Its rules are <see cref="RollUps"/> and <see cref="HeadPeek"/>; the host changes the config, stands the card in its head's rows and glides it
/// (<see cref="IWidgetSurface.RollUp"/>, <see cref="IWidgetSurface.Peek"/>). The kind's <see cref="HeadFrame"/> owns it and tells it of the config.
/// </summary>
internal sealed class HeadRoll
{
    private readonly HeadView _head;
    private readonly HeadFrame _view;
    private readonly HeadPeek _peek = new();

    private HeadConfig? _config;
    private IWidgetSurface? _surface;

    /// <summary>How the widget stood before the last click on its head, which a double-click takes back.</summary>
    private bool? _before;

    /// <summary>[S-13028] The roll-up last drawn; null before the first.</summary>
    private bool? _shown;

    /// <summary>[S-13028] Rolled up, the card still gliding down to its head: the body stays till it is there.</summary>
    private bool _closing;

    public HeadRoll(HeadFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        (_head, _view) = (frame.Head, frame);
        _head.TakesBack = TakeBack;
        _head.BoxChanged += Look;
        _view.SizeChanged += (_, _) => OnSized();
    }

    /// <summary>Whether the body is not drawn: rolled up and at rest.</summary>
    public bool BodyHidden { get; private set; }

    /// <summary>The body went or came back (a list whose items stand on cards of their own tells its grounds again).</summary>
    public event Action? BodyChanged;

    /// <summary>[S-20164] The card menu's line: Roll up or Unroll, while the option is on.</summary>
    public IReadOnlyList<WidgetAction> Actions => Acts && _config is { } config && RollUps.Rolls(config)
        ? [new(config.RolledUp ? Glyphs.ChevronDown : Glyphs.ChevronUp, (config.RolledUp ? Str.Kit_HeadUnroll : Str.Kit_HeadRollUp).Text(), FromMenu)]
        : [];

    /// <summary>Whether gestures act: on the desktop, outside edit mode, never in a preview.</summary>
    private bool Acts => _surface is { EditMode: false, IsPreview: false, WidgetId: not null };

    /// <summary>The view is on a card: hear its gestures.</summary>
    public void Attach(IWidgetSurface? surface)
    {
        Detach();
        _surface = surface;
        _head.Tapped += OnTapped;
    }

    /// <summary>
    /// The view leaves its card: before the head's search or rename is closed. [S-20163] A widget it held open is rolled up
    /// again on its config alone (the card is going; the next layout draws it so).
    /// </summary>
    public void Detach()
    {
        _head.Tapped -= OnTapped;
        if (_peek.Open && _config is { } config)
        {
            RollUps.Peek(config, open: false);
        }

        _peek.Ended();
        (_closing, _before, _surface) = (false, null, null);
    }

    /// <summary>
    /// The config as it is now: the head and the body follow. [S-13028] Rolled up just now, the body stays while the card's foot
    /// glides up over it, so what it draws is covered rather than gone at once; let down, it is there at once.
    /// </summary>
    public void Show(HeadConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        _config = config;
        if (!config.Peeking)
        {
            _peek.Ended();
        }

        var up = RollUps.IsUp(config);
        _closing = up && (_closing || (_shown == false && _surface is { IsPreview: false }));
        _shown = up;
        _head.Rolled = RollUps.Rolls(config) ? up : null;
        ShowBody(!up || _closing);
    }

    private void ShowBody(bool shown)
    {
        if (BodyHidden == shown)
        {
            BodyHidden = !shown;
            BodyChanged?.Invoke();
        }
    }

    /// <summary>[S-13028] The card reached its head's height: the rolled-up body goes.</summary>
    private void OnSized()
    {
        if (_closing && _view.AtHead)
        {
            _closing = false;
            ShowBody(false);
        }
    }

    // ---- the gestures -------------------------------------------------------------------------------

    /// <summary>[S-10912] A click on the head rolls the widget up or lets it down; one on a widget open for now keeps it open.</summary>
    private void OnTapped(object sender, TappedRoutedEventArgs e)
    {
        _before = null;

        // [S-20300] A title that is renamed by a double-click never opens what the card opens: the first click would, under it.
        e.Handled |= Acts && _head.Renames is not null;
        if (!Acts || _head.Searching || _head.Renaming || _config is not { } config || !RollUps.Rolls(config))
        {
            return;
        }

        e.Handled = true;
        _before = config.RolledUp;
        Roll(!config.RolledUp);
    }

    /// <summary>[S-10910] The click before a rename's double-click rolled nothing for good: the widget as it stood before it.</summary>
    private void TakeBack()
    {
        if (_before is not { } before)
        {
            return;
        }

        _before = null;
        Roll(before);
    }

    /// <summary>[S-20164] The menu's Roll up ends a search first: a rolled-up widget has nothing found to show.</summary>
    private void FromMenu()
    {
        _head.CloseSearch();
        if (_config is { } config)
        {
            Roll(!config.RolledUp);
        }
    }

    private void Roll(bool up) => _surface?.RollUp(up);

    /// <summary>[S-20163] Whether the widget stands open for now, asked whenever the head's box (its search, a rename) comes or goes.</summary>
    private void Look()
    {
        if (_surface is { } surface && _config is { } config && (Acts || _peek.Open)
            && _peek.Step(RollUps.Rolls(config) && config.RolledUp, _head.Searching, _head.Renaming) is { } open)
        {
            surface.Peek(open);
        }
    }
}
