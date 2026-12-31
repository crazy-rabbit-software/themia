using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Themia.Core.Diagnostics;
using Themia.Sdk.WinUI;

namespace Themia.App.Shell.Motion;

/// <summary>
/// [S-24265] Windows' own controls move by themselves (a button fades to its hover, a switch's knob slides, a tip fades in), and WinUI
/// asks nobody but Windows' setting. With Themia's switch off, each has the moves taken out of its own template as it comes on screen;
/// with it on, nothing here costs more than one question a control. A control stilled stays so until it is made again.
/// <para>
/// Reached through the implicit style of every stock control Themia uses (<see cref="Install"/>), the styles it asks for by name
/// (<c>Fluent.ApplyStyle</c>), and <see cref="Sweep"/> for what is on screen as the switch goes off.
/// </para>
/// </summary>
public static class StillParts
{
    private const string Scope = "motion";

    /// <summary>Set on a control: it is asked, whenever it comes on screen, whether it may move.</summary>
    public static readonly DependencyProperty WatchedProperty = DependencyProperty.RegisterAttached("Watched", typeof(bool), typeof(StillParts), new PropertyMetadata(false, OnWatched));

    /// <summary>The stock controls Themia makes with no style of their own, each by the style WinUI gives it.</summary>
    private static readonly (Type Of, string Style)[] Stock =
    [
        (typeof(Button), "DefaultButtonStyle"),
        (typeof(ToggleButton), "DefaultToggleButtonStyle"),
        (typeof(ToggleSwitch), "DefaultToggleSwitchStyle"),
        (typeof(Slider), "DefaultSliderStyle"),
        (typeof(TextBox), "DefaultTextBoxStyle"),
        (typeof(PasswordBox), "DefaultPasswordBoxStyle"),
        (typeof(CheckBox), "DefaultCheckBoxStyle"),
        (typeof(RadioButton), "DefaultRadioButtonStyle"),
        (typeof(ScrollBar), "DefaultScrollBarStyle"),
        (typeof(ToolTip), "DefaultToolTipStyle"),
        (typeof(MenuFlyoutItem), "DefaultMenuFlyoutItemStyle"),
        (typeof(MenuFlyoutSubItem), "DefaultMenuFlyoutSubItemStyle"),
    ];

    /// <summary>Watch every stock control from now on. Once, before the first is made.</summary>
    public static void Install(ResourceDictionary resources)
    {
        ArgumentNullException.ThrowIfNull(resources);
        foreach (var (type, key) in Stock)
        {
            if (resources.TryGetValue(key, out var found) && found is Style stock)
            {
                resources[type] = new Style(type) { BasedOn = stock, Setters = { new Setter(WatchedProperty, true) } };
            }
            else
            {
                Log.Warn(Scope, $"the stock style '{key}' is missing; a {type.Name} moves whatever the animations switch says");
            }
        }
    }

    public static void Watch(Control control)
    {
        ArgumentNullException.ThrowIfNull(control);
        control.SetValue(WatchedProperty, true);
    }

    /// <summary>A flyout opens and closes with no move of its own while nothing is to move. Returns it, to be asked where it is made.</summary>
    public static T Flyout<T>(T flyout)
        where T : FlyoutBase
    {
        ArgumentNullException.ThrowIfNull(flyout);
        flyout.AreOpenCloseAnimationsEnabled = SystemMotion.AnimationsEnabled;

        // [S-24885] Its content is drawn in Themia's theme, so its ground is: it would take that of the card it opens from, whose own colour may ask
        // for the other mode's.
        if (flyout is Flyout { FlyoutPresenterStyle: null } plain)
        {
            plain.FlyoutPresenterStyle = new Style(typeof(FlyoutPresenter)) { Setters = { new Setter(FrameworkElement.RequestedThemeProperty, ThemeBrush.Theme) } };
        }

        return flyout;
    }

    /// <summary>The switch went off: still every control under <paramref name="root"/>, and in the popups over it.</summary>
    public static void Sweep(UIElement root)
    {
        ArgumentNullException.ThrowIfNull(root);
        Still(root, into: true);
        if (root.XamlRoot is { } at)
        {
            foreach (var popup in VisualTreeHelper.GetOpenPopupsForXamlRoot(at))
            {
                if (popup.Child is { } child)
                {
                    Still(child, into: true);
                }
            }
        }
    }

    private static void OnWatched(DependencyObject on, DependencyPropertyChangedEventArgs args)
    {
        if (on is Control control && args.NewValue is true)
        {
            control.Loaded += OnLoaded;
        }
    }

    private static void OnLoaded(object sender, RoutedEventArgs args)
    {
        try
        {
            if (!SystemMotion.AnimationsEnabled)
            {
                Still((Control)sender, into: false);
            }
        }
        catch (Exception ex)
        {
            // It goes on moving, which is a blemish; a control that throws as it loads takes the app down.
            Log.Warn(Scope, $"a {sender.GetType().Name} could not be stilled", ex);
        }
    }

    /// <summary>Take the moves out of <paramref name="element"/> and what its template is made of; <paramref name="into"/> what it holds too.</summary>
    private static void Still(DependencyObject element, bool into)
    {
        switch (element)
        {
            case ContentPresenter presenter:
                presenter.BackgroundTransition = null;
                presenter.ContentTransitions = null;
                break;
            case Border border:
                border.BackgroundTransition = null;
                border.ChildTransitions = null;
                break;
            case Panel panel:
                panel.BackgroundTransition = null;
                panel.ChildrenTransitions = null;
                break;
            default:
                break;
        }

        if (element is FrameworkElement framed)
        {
            framed.Transitions = null;
            foreach (var group in VisualStateManager.GetVisualStateGroups(framed))
            {
                group.Transitions.Clear();
                foreach (var state in group.States)
                {
                    if (state.Storyboard is { } board)
                    {
                        AtOnce(board);
                    }
                }
            }
        }

        // What a control was given to show is its owner's, and each control in it is asked itself.
        if (!into && element is ContentPresenter or ItemsPresenter or ScrollContentPresenter)
        {
            return;
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
        {
            Still(VisualTreeHelper.GetChild(element, i), into);
        }
    }

    /// <summary>
    /// A state's own moves over as it is entered: each value there at time nought, and Windows' ready-made moves (a fade, a slide), whose
    /// length nobody can set, gone. Never by <c>SpeedRatio</c>: raised on a state's storyboard it ends the process.
    /// </summary>
    private static void AtOnce(Storyboard board)
    {
        if (board.RepeatBehavior == RepeatBehavior.Forever || !IsMoving(board))
        {
            return;
        }

        // One that runs now is finished first: a running one may not be changed.
        if (board.GetCurrentState() != ClockState.Stopped)
        {
            board.SkipToFill();
        }

        for (var i = board.Children.Count - 1; i >= 0; i--)
        {
            var move = board.Children[i];
            if (!IsMoving(move))
            {
                continue;
            }

            move.BeginTime = TimeSpan.Zero;
            switch (move)
            {
                case DoubleAnimation or ColorAnimation or PointAnimation:
                    move.Duration = new Duration(TimeSpan.Zero);
                    break;
                case DoubleAnimationUsingKeyFrames frames:
                    foreach (var frame in frames.KeyFrames)
                    {
                        frame.KeyTime = KeyTime.FromTimeSpan(TimeSpan.Zero);
                    }

                    break;
                case ColorAnimationUsingKeyFrames frames:
                    foreach (var frame in frames.KeyFrames)
                    {
                        frame.KeyTime = KeyTime.FromTimeSpan(TimeSpan.Zero);
                    }

                    break;
                case ObjectAnimationUsingKeyFrames frames:
                    foreach (var frame in frames.KeyFrames)
                    {
                        frame.KeyTime = KeyTime.FromTimeSpan(TimeSpan.Zero);
                    }

                    break;
                default:
                    board.Children.RemoveAt(i);
                    break;
            }
        }
    }

    /// <summary>Whether <paramref name="move"/> takes any time; one that turns for ever (a ring) is not a state's change and is left.</summary>
    internal static bool IsMoving(Timeline move) => move.RepeatBehavior != RepeatBehavior.Forever && (move.BeginTime is { Ticks: > 0 } || move switch
    {
        Storyboard board => board.Children.Any(IsMoving),
        DoubleAnimation or ColorAnimation or PointAnimation => !move.Duration.HasTimeSpan || move.Duration.TimeSpan > TimeSpan.Zero,
        DoubleAnimationUsingKeyFrames frames => frames.KeyFrames.Any(static f => f.KeyTime.TimeSpan > TimeSpan.Zero),
        ColorAnimationUsingKeyFrames frames => frames.KeyFrames.Any(static f => f.KeyTime.TimeSpan > TimeSpan.Zero),
        ObjectAnimationUsingKeyFrames frames => frames.KeyFrames.Any(static f => f.KeyTime.TimeSpan > TimeSpan.Zero),
        _ => true,
    });
}
