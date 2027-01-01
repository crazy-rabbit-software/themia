using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;

namespace Themia.App.Widgets;

/// <summary>What stands on a ground whose ink may be the other mode's: a widget's card, its full screen, the view bar.</summary>
internal interface IInkScopeOwner
{
    InkScope Inks { get; }
}

/// <summary>
/// [S-24885] Which mode's colours what stands on one ground is drawn in. A theme colour is one shared brush for the whole app
/// (<see cref="DesignApplier.Brush"/>), so by itself every card's text is the app's mode's, and a black card in light mode had black
/// text on it. Every such brush has a twin in the other mode (<see cref="DesignApplier.Counterpart"/>); on a ground that asks for
/// the other mode this puts the twins in the place of the shared brushes, on everything inside, and back when it does not. A view knows nothing of it:
/// it goes on asking for its roles, and what it sets later is exchanged as it is set. Colours that are no theme's (a user's, a
/// calendar's) are never touched, and the items' own text is the item palette's (<see cref="ItemPalette"/>).
/// <para>
/// [S-24917] The same exchange draws the colours the user gave this one widget (<see cref="CardColours"/>): a role with one is that colour's brush here
/// and the theme's on every other card.
/// </para>
/// <para>Costs nothing on a ground of the app's own mode without colours of its own: only the others are walked, and only after a brush was handed out.</para>
/// </summary>
internal sealed class InkScope
{
    private const string Scope = "ink";

    /// <summary>Marks an element whose colours are watched. On the element itself: a table of managed wrappers forgets those the collector takes.</summary>
    private static readonly DependencyProperty WatchedProperty = DependencyProperty.RegisterAttached("InkWatched", typeof(bool), typeof(InkScope), new PropertyMetadata(false));

    private readonly FrameworkElement _root;
    private bool _dark = DesignApplier.IsDark;
    private CardColours? _own;
    private bool _hooked;
    private bool _due;
    private long _seen;

    /// <param name="root">What stands on the ground, as one element: it carries the mode to Windows' own controls inside too.</param>
    public InkScope(FrameworkElement root)
    {
        ArgumentNullException.ThrowIfNull(root);
        _root = root;
    }

    /// <summary>Whether what stands here is the dark theme's.</summary>
    public bool Dark => _dark;

    /// <summary>The mode of the ground from now on, and the colours of its own the widget on it has (null: none). Cheap where it is the app's with none, and was.</summary>
    public void Set(bool dark, CardColours? own = null)
    {
        var against = dark != DesignApplier.IsDark;
        var apart = against || own is not null;
        if (!apart && !_hooked)
        {
            _dark = dark;
            return;
        }

        var turned = _dark != dark || !_hooked || !apart || !CardColours.Same(_own, own);
        (_dark, _own) = (dark, own);
        if (turned)
        {
            // Before the theme turns: Windows' controls read their resources again as it does.
            Walk(force: true);
            _root.RequestedTheme = !against ? ElementTheme.Default : dark ? ElementTheme.Dark : ElementTheme.Light;
        }

        if (apart && !_hooked)
        {
            _hooked = true;
            _due = true;
            _root.LayoutUpdated += OnLayout;
        }
        else if (!apart)
        {
            Release();
        }
    }

    /// <summary>The ground goes: nothing is watched for any more.</summary>
    public void Release()
    {
        if (_hooked)
        {
            _hooked = false;
            _root.LayoutUpdated -= OnLayout;
        }
    }

    /// <summary>The brush of a theme key for something inside <paramref name="element"/>'s ground: for a part that copies its colour rather than draws with the brush.</summary>
    public static Brush? Of(FrameworkElement element, string key)
        => Above(element) is { } scope && (scope._dark != DesignApplier.IsDark || scope._own is not null)
            ? DesignApplier.Worn(DesignApplier.Brush(key, default), scope._dark, scope._own, text: false)
            : null;

    /// <summary>New content was laid out, before it is drawn: what of it holds a brush of the app's mode takes this ground's.</summary>
    private void OnLayout(object? sender, object args)
    {
        if (!_due && _seen == DesignApplier.HandedOut)
        {
            return;
        }

        try
        {
            Walk(force: _due);
            _due = false;
        }
        catch (Exception ex)
        {
            // What was not reached stays in the app's mode: hard to read, never a failed surface.
            Log.Error(Scope, "a card's colours could not be turned to its ground", ex);
        }
    }

    private void Walk(bool force)
    {
        Visit(_root, force);
        _seen = DesignApplier.HandedOut;
    }

    private void Visit(DependencyObject node, bool force)
    {
        // Parents first: a template's part that takes its colour from its control has the right one when it is reached.
        var properties = Colours(node);
        if (properties.Length > 0)
        {
            var known = (bool)node.GetValue(WatchedProperty);
            if (!known)
            {
                node.SetValue(WatchedProperty, true);
                foreach (var property in properties)
                {
                    node.RegisterPropertyChangedCallback(property, OnColourSet);
                }
            }

            foreach (var property in properties)
            {
                Exchange(node, property, node is TextBlock or RichTextBlock);
            }

            if (node is Control control && (force || !known))
            {
                ExchangeResources(control);
            }

            if (node is TextBlock text)
            {
                foreach (var inline in text.Inlines)
                {
                    Exchange(inline, TextElement.ForegroundProperty, text: true);
                }
            }
        }

        if (force && node is ICopiesInk copies)
        {
            copies.CopyInk();
        }

        // An icon's own text inside takes the icon's colour.
        if (node is IconElement)
        {
            return;
        }

        var count = VisualTreeHelper.GetChildrenCount(node);
        for (var i = 0; i < count; i++)
        {
            Visit(VisualTreeHelper.GetChild(node, i), force);
        }
    }

    /// <summary>The properties of <paramref name="node"/> that hold a colour.</summary>
    internal static DependencyProperty[] Colours(DependencyObject node) => node switch
    {
        TextBlock => TextColours,
        RichTextBlock => RichTextColours,
        IconElement => IconColours,
        Shape => ShapeColours,
        Border => BorderColours,
        ContentPresenter => PresenterColours,
        Control => ControlColours,
        Grid => GridColours,
        StackPanel => StackColours,
        Panel => PanelColours,
        _ => [],
    };

    private static readonly DependencyProperty[] TextColours = [TextBlock.ForegroundProperty];
    private static readonly DependencyProperty[] RichTextColours = [RichTextBlock.ForegroundProperty];
    private static readonly DependencyProperty[] IconColours = [IconElement.ForegroundProperty];
    private static readonly DependencyProperty[] ShapeColours = [Shape.FillProperty, Shape.StrokeProperty];
    private static readonly DependencyProperty[] BorderColours = [Border.BackgroundProperty, Border.BorderBrushProperty];
    private static readonly DependencyProperty[] PresenterColours = [ContentPresenter.ForegroundProperty, ContentPresenter.BackgroundProperty, ContentPresenter.BorderBrushProperty];
    private static readonly DependencyProperty[] ControlColours = [Control.ForegroundProperty, Control.BackgroundProperty, Control.BorderBrushProperty];
    private static readonly DependencyProperty[] GridColours = [Panel.BackgroundProperty, Grid.BorderBrushProperty];
    private static readonly DependencyProperty[] StackColours = [Panel.BackgroundProperty, StackPanel.BorderBrushProperty];
    private static readonly DependencyProperty[] PanelColours = [Panel.BackgroundProperty];

    private static void OnColourSet(DependencyObject sender, DependencyProperty property)
    {
        try
        {
            if (sender.GetValue(property) is Brush && Above(sender) is { } scope)
            {
                scope.Exchange(sender, property, sender is TextBlock or RichTextBlock);
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "a colour could not be turned to its ground; it stays as set", ex);
        }
    }

    /// <param name="text">It draws words, which need more contrast than a shape.</param>
    private void Exchange(DependencyObject node, DependencyProperty property, bool text)
    {
        if (node.GetValue(property) is Brush current && DesignApplier.Worn(current, _dark, _own, text) is { } right && !ReferenceEquals(current, right))
        {
            node.SetValue(property, right);
        }
    }

    /// <summary>The brushes a control's template takes by name (a box's text, a slider's track). They are read as its theme turns, so it is turned there and back.</summary>
    private void ExchangeResources(Control control)
    {
        var resources = control.Resources;
        if (resources.Count == 0)
        {
            return;
        }

        var changed = false;
        foreach (var (key, value) in resources.ToList())
        {
            if (value is Brush current && DesignApplier.Worn(current, _dark, _own, text: false) is { } right && !ReferenceEquals(current, right))
            {
                resources[key] = right;
                changed = true;
            }
        }

        if (changed)
        {
            var own = control.RequestedTheme;
            control.RequestedTheme = control.ActualTheme == ElementTheme.Dark ? ElementTheme.Light : ElementTheme.Dark;
            control.RequestedTheme = own;
        }
    }

    private static InkScope? Above(DependencyObject node)
    {
        for (DependencyObject? at = node; at is not null; at = VisualTreeHelper.GetParent(at) ?? (at as FrameworkElement)?.Parent)
        {
            if (at is IInkScopeOwner owner)
            {
                return owner.Inks;
            }
        }

        return null;
    }
}
