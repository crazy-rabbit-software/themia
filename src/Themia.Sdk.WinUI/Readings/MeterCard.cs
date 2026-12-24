using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.App.Widgets.Meters;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Kit;

namespace Themia.Sdk.WinUI.Readings;

/// <summary>
/// [S-20964] A system meter's view, whole: its source read through the <see cref="MeterFeed"/> and drawn by the <see cref="MeterFrame"/>. A kind
/// writes its source (<see cref="MeterSource.Say"/>: what it read as facts) and its config (<see cref="MeterConfig"/>), and no view.
/// </summary>
public sealed partial class MeterCard : Grid, IWidgetView, IWidgetOpens, IWidgetSizeAware, IWidgetSurfaceAware, IWidgetContextActions, IMeterFace, IWidgetInset, IWidgetCorners, IWidgetGroundAware
{
    private readonly MeterFeed _feed;
    private readonly MeterFrame _frame;
    private IWidgetSurface? _surface;

    public MeterCard(IWidgetHost host, MeterSource source)
    {
        _feed = new MeterFeed(host, this, source, this, lights: false);
        _frame = new MeterFrame(host, () => source.Titles, this);
        _frame.ProgramsChanged += () => _feed.ReadsPrograms(_frame.Programs > 0);
        Children.Add(_frame);
    }

    /// <summary>[S-20056] The body keeps the card's box and stands its words in from it itself.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <inheritdoc />
    public CardOpen? Opens => _feed.Opens;

    /// <summary>[S-1167] [S-20164] The title bar's own commands, then the reading's.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => [.. _frame.Actions, .. _feed.ContextActions];

    public void Bind(IWidgetSurface surface)
    {
        _surface = surface;
        _feed.Bind(surface);
    }

    public void ApplyGround(WidgetGround ground) => _frame.Ground = ground;

    /// <summary>[S-20969] The plate under a figure that warns takes the card's corners ([S-11883]).</summary>
    public void ApplyCorners(CornerRadius corners) => _frame.Corners = corners;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        _frame.Attach(_surface);
        Use(config);
        _feed.Attach(config);
        _frame.Relabel();
        _feed.ReadsPrograms(_frame.Programs > 0);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        Use(config);
        _feed.ApplyConfig(config);
        _frame.Relabel();
    }

    public void ApplySize(WidgetArea area) => _frame.Size(area);

    public void Detach()
    {
        Strings.Changed -= OnLanguage;
        _frame.Detach();
        _feed.Detach();
    }

    private void Use(WidgetConfig config)
    {
        if (config is IHeaded { Head: { } head })
        {
            _frame.Use(head);
        }
    }

    private void OnLanguage(Locale locale)
    {
        _frame.Relabel();
        Show(_feed.Last, ColourRole.TextPrimary);
    }

    /// <summary>[S-6330] A reading; the figure's colour is the facts' own ([S-20955]).</summary>
    public void Show(MeterReading reading, ColourRole role) => _frame.Show(_feed.Facts(reading));

    /// <summary>[S-11912] [S-11914] The card at a moment pointed at: its value then, and when.</summary>
    public void Moment(string value, string caption) => _frame.Show(_feed.FactsAt(caption));

    /// <summary>A figure is on a step at every size: there is no scale to hold.</summary>
    public void Hold(bool held)
    {
    }
}

#if DEBUG
/// <summary>Debug renders ([S-1917]): the feed's states, and those of its span: nothing read yet, and twelve minutes of it.</summary>
public sealed partial class MeterCard : Themia.App.Shell.Gallery.IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates => [.. _feed.PreviewStates, "waiting", "filling", "stale"];

    public Task ShowPreviewStateAsync(string state)
    {
        _feed.ShowPreviewState(state);
        return Task.CompletedTask;
    }
}
#endif
