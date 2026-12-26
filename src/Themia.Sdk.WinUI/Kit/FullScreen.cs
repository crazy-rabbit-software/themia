using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Windows.System;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>
/// [S-23710] A widget's full screen, the one of every kind: the live part of its view (the pad, the note's text) moved, never copied, into a
/// popup over the whole display, on the card's own ground ([S-23711]), under a toolbar of the widget's tools with the way back at its end.
/// Escape and that button leave it. The kind offers it by <see cref="Line"/>: on its menu, and with the same words and glyph in its title bar.
/// <para>
/// A windowed popup rather than one inside the surface: a window of its own over the display, whatever the surface under it shows
/// ([S-851]: the surface itself stops at the work area).
/// </para>
/// </summary>
public sealed class FullScreen
{
    private readonly IWidgetSurface _surface;
    private readonly IFullScreenGround _ground;
    private readonly XamlRoot _root;
    private readonly Popup _popup;
    private readonly Grid _stage;
    private readonly ContentControl _keys;
    private readonly Border _exit;
    private readonly StackPanel _bar;
    private readonly Action _leaving;
    private readonly Action<bool> _left;
    private bool _closed;

    /// <summary>[S-24594] What Ctrl+Z does while the widget is full screen, where no text of it takes the key; null: nothing.</summary>
    public Action? Undo { get; set; }

    private FullScreen(XamlRoot root, IWidgetSurface surface, FrameworkElement tools, FrameworkElement content, Action leaving, Action<bool> left)
    {
        (_root, _surface, _leaving, _left) = (root, surface, leaving, left);
        _ground = surface.OpenFullScreen(() => Close(keepsKeys: false)) ?? throw new InvalidOperationException("a widget on no card has no full screen");

        _exit = ToolLine.Tool(Family.Glyph(Glyphs.BackToWindow), FamilyShape.LineButton, string.Empty, () => Close());
        _bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = FamilySpace.S3, Children = { tools, Divider(), _exit } };
        var bar = new Border
        {
            Child = _bar,
            Padding = new Thickness(FamilySpace.S2, FamilySpace.S1, FamilySpace.S2, FamilySpace.S1),
            Margin = new Thickness(FamilySpace.S6, FamilySpace.S6, FamilySpace.S6, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        ChromeFrame.Apply(bar);
        Grid.SetRow(content, 1);
        _stage = new Grid
        {
            RowSpacing = FamilySpace.S4,
            RowDefinitions = { new RowDefinition { Height = GridLength.Auto }, new RowDefinition { Height = new GridLength(1, GridUnitType.Star) } },
            Children = { bar, content },
        };

        // Something of it always has the focus, so Escape is heard whatever is being done.
        _keys = new ContentControl
        {
            Content = _stage,
            IsTabStop = true,
            UseSystemFocusVisuals = false,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch,
        };
        _keys.KeyDown += OnKeyDown;
        _keys.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler((_, _) => TakeKeys()), handledEventsToo: true);
        _ground.Content = _keys;
        _popup = new Popup { Child = _ground.Layer, XamlRoot = root, ShouldConstrainToRootBounds = false, IsLightDismissEnabled = false };
    }

    /// <summary>
    /// Open it for <paramref name="view"/>, or null where the view stands in no window. <paramref name="content"/> has left the card.
    /// </summary>
    /// <param name="tools">The widget's own tools, at the toolbar's start.</param>
    /// <param name="content">What fills the display under the toolbar; its margins are its own.</param>
    /// <param name="leaving">It is about to close, everything still in its place.</param>
    /// <param name="left">It is closed and <paramref name="content"/> is free to go back; false: another app has the keys, take none.</param>
    public static FullScreen? Open(FrameworkElement view, IWidgetSurface surface, FrameworkElement tools, FrameworkElement content, Action leaving, Action<bool> left)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(surface);
        if (view.XamlRoot is not { } root)
        {
            return null;
        }

        var full = new FullScreen(root, surface, tools, content, leaving, left);
        full.Cover();
        full.Retell(Strings.Current);
        root.Changed += full.OnRootChanged;
        Strings.Changed += full.Retell;
        full._popup.IsOpen = true;
        full.TakeKeys();
        return full;
    }

    /// <summary>The widget's menu line for it, the same on every kind ([S-23691]).</summary>
    public static WidgetAction Line(Action enter) => new(Glyphs.FullScreen, Str.Kit_FullScreen.Text(), enter);

    /// <summary>[S-23713] The keyboard is the widget's while it is full screen: asked for as it opens, on every press in it and after a question.</summary>
    public void TakeKeys()
    {
        if (_closed)
        {
            return;
        }

        for (var at = FocusManager.GetFocusedElement(_root) as DependencyObject; !ReferenceEquals(at, _keys); at = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(at))
        {
            if (at is null)
            {
                _keys.Focus(FocusState.Programmatic);
                break;
            }
        }

        _surface.RequestTextInput(true);
    }

    /// <summary>Close it; the widget has its part back when this returns.</summary>
    public void Close(bool keepsKeys = true)
    {
        if (_closed)
        {
            return;
        }

        _leaving();
        _closed = true;
        _root.Changed -= OnRootChanged;
        Strings.Changed -= Retell;
        _popup.IsOpen = false;
        _popup.Child = null;
        _ground.Content = null;
        _ground.Dispose();
        _stage.Children.Clear();
        _bar.Children.Clear();
        _left(keepsKeys);
    }

    private void OnKeyDown(object sender, KeyRoutedEventArgs args)
    {
        if (args.Key == VirtualKey.Escape)
        {
            args.Handled = true;
            Close();
        }
        else if (args.Key == VirtualKey.Z && Undo is { } undo
            && Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control).HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down))
        {
            args.Handled = true;
            undo();
        }
    }

    private void Retell(Locale locale) => ToolLine.Retip(_exit, Str.Kit_ExitFullScreen.Text());

    /// <summary>The display changed size or scale: it is covered again.</summary>
    private void OnRootChanged(XamlRoot sender, XamlRootChangedEventArgs args) => Cover();

    private void Cover() => (_ground.Layer.Width, _ground.Layer.Height) = (_root.Size.Width, _root.Size.Height);

    private static Border Divider() => new()
    {
        Width = FamilyShape.Hairline,
        Margin = new Thickness(0, FamilySpace.S1, 0, FamilySpace.S1),
        Background = Family.Brush(ColourRole.Track),
    };
}
