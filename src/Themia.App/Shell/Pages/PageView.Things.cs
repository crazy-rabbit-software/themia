using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Settings;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Windows.System;
using static Themia.App.Shell.RowFrame;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell;

/// <summary>[S-2311] A page's preview: drawn once, shown again as the page is drawn again, told the state changed.</summary>
internal interface IPagePreview : IDisposable
{
    /// <summary>The settings changed: draw the cards in the look as it stands now.</summary>
    void Refresh();

    /// <summary>[S-2380] Drawn again from <paramref name="row"/>, the newest model's row it stands for (what it pictures may have changed).</summary>
    void Show(PageRow row) => Refresh();

    /// <summary>[S-24360] Outline in it what a setting changes, under its <paramref name="name"/>; null for nothing.</summary>
    void Point(LookPart? part, string name)
    {
        // ignore: only the Appearance's preview pictures settings.
    }
}

/// <summary>
/// [S-2310] The user's own things as cards that open (a view, a display, an account: Karpo's things, docs/widgets.md
/// §585), and [S-2311] the Appearance's preview.
/// </summary>
internal sealed partial class PageView
{
    /// <summary>[S-2310] The grip of each thing put in order, by its row's key, as this drawing made them.</summary>
    private readonly Dictionary<string, UIElement> _grips = new(StringComparer.Ordinal);

    /// <summary>[S-2311] The preview, kept from one drawing to the next: its cards are built once.</summary>
    private FrameworkElement? _preview;

    /// <summary>
    /// [S-2310] [S-2317] The grip a thing is dragged by (Windows' gripper, in the secondary text colour), at its head's
    /// start, 16 × 32 (Karpo's §551 handle): a press on it is the drag's, never the head's click.
    /// </summary>
    private FrameworkElement Grip(PageRow row)
    {
        var grip = new Border
        {
            Width = P.Handle,
            Height = P.Control,
            Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(), // hit-testable, clear
            Child = new FontIcon
            {
                Glyph = Glyphs.GripperVertical,
                FontSize = Fluent.IconSize,
                Foreground = Family.Brush(Themia.Sdk.Kit.ColourRole.TextSecondary),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            },
            Tag = row.Key + "#grip",
        };
        ToolTipService.SetToolTip(grip, Str.Menu_ReorderHint.Text());
        _grips[row.Key] = grip;
        return grip;
    }

    /// <summary>
    /// [S-2310] [S-3732] A thing's head with the keyboard: Ctrl+Up / Down moves it in its list, its icon buttons' keys
    /// (Delete) work on it.
    /// </summary>
    private void ThingKeys(Button head, PageRow row, bool inside)
    {
        if (row.Order is null && row.Tools is not { Count: > 0 })
        {
            return;
        }

        head.KeyDown += (_, e) =>
        {
            var ctrl = InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control).HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);
            if (ctrl && row.Order is { } order && e.Key is VirtualKey.Up or VirtualKey.Down)
            {
                var to = order.Index + (e.Key == VirtualKey.Up ? -1 : 1);
                if (to >= 0 && to < order.Count)
                {
                    Do(() => order.Move(order.Index, to));
                    Refocus(new FocusTag(row.Key + "#head", 0));
                }

                e.Handled = true;
                return;
            }

            if (row.Tools?.FirstOrDefault(t => t.Shortcut == e.Key && !t.Disabled) is { } keyed)
            {
                UseTool(keyed);
                e.Handled = true;
            }
        };
    }

    /// <summary>
    /// [S-2311] The Appearance's preview, bare at the page's top: built by its host once and kept while the page
    /// stands, told to draw the look again each time the page is (every change of the state).
    /// </summary>
    private FrameworkElement PreviewRow(PageRow row)
    {
        if (_preview is null)
        {
            try
            {
                _preview = row.Picker?.Invoke();

                // [S-2380] [S-2361] The Layout tab's pictures pick through this drawing's rows, bound late: never a model's before.
                if (row.Looks is not null && _preview is IPagePreview built)
                {
                    built.Show(row);
                }

                if (_preview is StyleGallery looks)
                {
                    looks.Picked += () => Shut(row.Key);
                }
            }
            catch (Exception ex)
            {
                Log.Error(Scope, "the appearance preview could not be built; the page shows without it", ex);
            }
        }
        else if (_preview is IPagePreview live)
        {
            live.Show(row);
        }

        if (_preview is null)
        {
            return new Border();
        }

        _preview.Margin = new Thickness(0, 0, 0, P.CardGap);
        AutomationProperties.SetName(_preview, row.Text);
        return _preview;
    }

    /// <summary>[S-24360] The rows whose part the preview outlines: the one under the pointer, else the one the keyboard is on.</summary>
    private (Border Row, LookPart Part, string Name)? _pointed, _keyedOn;

    /// <summary>[S-24360] <paramref name="ground"/>, the row of <paramref name="row"/>, says in the preview what it changes, by pointer and by keyboard.</summary>
    private void Marks(Border ground, PageRow row)
    {
        if (row.Changes is not { } part)
        {
            return;
        }

        var mark = (ground, part, row.Text);
        ground.PointerEntered += (_, _) => Point(ref _pointed, mark);
        ground.PointerExited += (_, _) => Leave(ref _pointed, ground);
        ground.GettingFocus += (_, e) =>
        {
            if (e.FocusState == FocusState.Keyboard)
            {
                Point(ref _keyedOn, mark);
            }
        };
        ground.LosingFocus += (_, _) => Leave(ref _keyedOn, ground);
        ground.Unloaded += (_, _) =>
        {
            if (!ground.IsLoaded)
            {
                Leave(ref _pointed, ground);
                Leave(ref _keyedOn, ground);
            }
        };
    }

    private void Point(ref (Border Row, LookPart Part, string Name)? held, (Border Row, LookPart Part, string Name) mark)
    {
        held = mark;
        SayPart();
    }

    private void Leave(ref (Border Row, LookPart Part, string Name)? held, Border row)
    {
        if (held is { } mark && ReferenceEquals(mark.Row, row))
        {
            held = null;
            SayPart();
        }
    }

    private void SayPart()
    {
        if (_preview is IPagePreview preview)
        {
            var mark = _pointed ?? _keyedOn;
            preview.Point(mark?.Part, mark?.Name ?? string.Empty);
        }
    }

    /// <summary>[S-24106] This drawing put the pictures inside a card (which it always draws anew while it is open).</summary>
    private bool _previewPut;

    /// <summary>
    /// [S-24106] The looks' dropdown open: their pictures, the ones that stood there kept while the page is drawn anew (their cards
    /// are costly to build), taken out of the card drawn before.
    /// </summary>
    private Border LooksBody(PageRow row, bool inside)
    {
        if (_preview?.Parent is Border before)
        {
            before.Child = null;
        }

        _previewPut = true;
        var pictures = PreviewRow(row);
        pictures.Margin = new Thickness(P.StyleGap, 0, P.StyleGap, 0);
        return RowFrame.Opened(pictures, inside);
    }

    /// <summary>[S-24106] The card open under <paramref name="key"/> shut, as a dropdown is once one of its options is picked; the keyboard back on its head.</summary>
    private void Shut(string key)
    {
        if (_nav.Open == key)
        {
            // ignore: whether it is open now; the drawing says it.
            _ = _nav.ToggleCard(key, inside: false);
            Redraw();
            Refocus(new FocusTag(key + "#head", 0));
        }
    }

    /// <summary>
    /// [S-2380] After a drawing: a preview it did not put (its tab left, a sub-page standing over it) goes with its cards, so
    /// none ticks or holds its samples unseen; drawn again, it is built anew.
    /// </summary>
    private void DropUndrawnPreview()
    {
        if (_preview is not null && !_previewPut && !_drawn.Contains(_preview))
        {
            DropPreview();
        }
    }

    /// <summary>[S-2311] The page goes: the preview's cards and their samples go with it.</summary>
    private void DropPreview()
    {
        if (_preview is IDisposable owned)
        {
            owned.Dispose();
        }

        _preview = null;
    }
}
