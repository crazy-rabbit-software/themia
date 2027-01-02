using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.WinUI;

namespace Themia.Widget.ViewSwitcher;

/// <summary>
/// [S-24610] The view switcher's view: the views of <see cref="IWidgetHost.Views"/>, drawn and switched as the view bar does
/// (<see cref="SwitcherFace"/>, over the bar's own parts).
/// </summary>
internal sealed partial class ViewSwitcherView : Grid, IWidgetView, IWidgetSizeAware, IWidgetKeys, IWidgetTopEdge, IWidgetInset, IViewSwitchOwner
{
    /// <summary>The part of the window a long list of views may be high.</summary>
    private const double MenuShare = 0.6;

    private readonly IWidgetHost _host;
    private readonly SwitcherFace _face;
    private ViewSwitcherConfig _config = new();
    private WidgetArea? _area;

    /// <summary>[S-11850] The sample's views, in place of the display's.</summary>
    private IReadOnlyList<ViewBarItem>? _sample;

    private int _stop = -1;

    public ViewSwitcherView(IWidgetHost host)
    {
        _host = host;
        _face = new SwitcherFace(this, (button, viewId, e) => Menu(button, viewId, e));
        Children.Add(_face);
        AutomationProperties.SetName(this, ViewSwitcherStr.ViewSwitcher_Label.Text());
    }

    /// <summary>The parts keep the view bar's own room to the edge.</summary>
    public ContentInset Inset => ContentInset.None;

    public bool OwnsTopEdge => true;

    private IReadOnlyList<ViewBarItem> Views => _sample ?? _host.Views.Items;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        Detach();
        _host.Views.Changed += Render;
        Strings.Changed += OnLanguage;
        ApplyConfig(config);
    }

    public void Detach()
    {
        _host.Views.Changed -= Render;
        Strings.Changed -= OnLanguage;
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as ViewSwitcherConfig ?? new ViewSwitcherConfig();
        Render();
    }

    public void ApplySize(WidgetArea area)
    {
        _area = area;
        Render();
    }

    private void OnLanguage(Locale locale) => Render();

    private void Render()
    {
        if (_area is { } area && Views is { Count: > 0 } views)
        {
            _face.Show(views, Enum.IsDefined(_config.Style) ? _config.Style : ViewBarType.Inline, _config.Labels, area.Width, area.Height);
        }
    }

    // ---- what the parts ask --------------------------------------------------------------------

    public void SwitchTo(string viewId)
    {
        if (_sample is { } sample)
        {
            _sample = [.. sample.Select(v => v with { Shown = v.Id == viewId })];
            Render();
            return;
        }

        _host.Views.Show(viewId);
    }

    public void ShowChipMenu(FrameworkElement chip, string viewId, RightTappedRoutedEventArgs args) => Menu(chip, viewId, args);

    public void ShowViewMenu(FrameworkElement button, IReadOnlyList<ViewBarItem> views, ViewBarLabels labels)
    {
        var menu = ViewSwitchPart.ViewMenu(views, labels, SwitchTo, (XamlRoot?.Size.Height ?? double.PositiveInfinity) * MenuShare);
        FlyoutShow.At(menu, button, new FlyoutShowOptions { ShowMode = FlyoutShowMode.Standard, Placement = FlyoutPlacementMode.Bottom });
    }

    /// <summary>
    /// [S-24615] A right-click: the view bar's own entries for the view, Duplicate and its settings; on a button that shows one view
    /// alone, every view to pick first.
    /// </summary>
    private void Menu(FrameworkElement part, string? viewId, RightTappedRoutedEventArgs args) => ItemMenu.Show(part, args, Entries(viewId));

    internal IReadOnlyList<ItemMenuEntry> Entries(string? viewId)
    {
        var entries = new List<ItemMenuEntry>();
        if (viewId is null)
        {
            entries.AddRange(Views.Select(v => new ItemMenuEntry(null, v.Name, () => SwitchTo(v.Id), Checked: v.Shown, Group: "views", Shortcut: ViewSwitchRules.NumberKey(v.Number))));
        }

        if ((viewId ?? Views.FirstOrDefault(v => v.Shown)?.Id) is { } id)
        {
            entries.Add(new ItemMenuEntry(Glyphs.Duplicate, Str.App_DuplicateView.Text(), () => _host.Views.Duplicate(id), Quick: QuickCommand.Duplicate));
            entries.Add(new ItemMenuEntry(Glyphs.View, Str.App_ViewSettingsBtn.Text(), () => _host.Views.OpenSettings(id)));
        }

        return entries;
    }

    // ---- keys ----------------------------------------------------------------------------------

    /// <summary>
    /// [S-24616] While it has the keyboard: with a part per view the arrows, Home and End go through them and Enter or Space shows
    /// the one they are on; with one view alone the arrows step and Enter does what a click does.
    /// </summary>
    public bool HandleKey(WidgetKey key)
    {
        if (key == WidgetKey.Escape)
        {
            _face.Mark(_stop = -1);
            return false;
        }

        if (!ViewSwitchRules.HasChips(_config.Style))
        {
            return Steps(key);
        }

        if (key is WidgetKey.Enter or WidgetKey.Space)
        {
            if (_stop < 0)
            {
                return false;
            }

            if (_face.At(_stop) is { } id)
            {
                SwitchTo(id);
            }
            else if (_face.MenuButton is { } more)
            {
                ShowViewMenu(more, _face.MenuViews, _config.Labels);
            }

            return true;
        }

        var move = key switch
        {
            WidgetKey.Left => WidgetKey.Up,
            WidgetKey.Right => WidgetKey.Down,
            _ => key,
        };
        var step = ListKeys.Decide(move, _stop < 0 ? _face.ShownStop : _stop, _face.Stops);
        if (step.Command != ListCommand.Focus)
        {
            return false;
        }

        _face.Mark(_stop = step.Index);
        return true;
    }

    private bool Steps(WidgetKey key)
    {
        switch (key)
        {
            case WidgetKey.Left or WidgetKey.Up:
                _face.Step(-1);
                return true;
            case WidgetKey.Right or WidgetKey.Down:
                _face.Step(1);
                return true;
            case WidgetKey.Enter or WidgetKey.Space when _config.Style == ViewBarType.Cycle:
                _face.Step(1);
                return true;
            case WidgetKey.Enter or WidgetKey.Space when _face.MenuButton is { } button:
                ShowViewMenu(button, _face.MenuViews, _config.Labels);
                return true;
            default:
                return false;
        }
    }
}
