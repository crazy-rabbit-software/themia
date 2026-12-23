using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;

namespace Themia.App.Widgets;

/// <summary>
/// [S-15000]..[S-15004] The one face of every icon widget (owner, 2026-11-21: "there should be a shared widget backend for
/// widgets that show just an icon"): one glyph on a step in the middle, with its name under or beside it where the person gave
/// one, drawn as <see cref="IconArrangement"/> says. A kind that opens something (<see cref="IconKind.Opens"/>) lights under the
/// pointer and opens it on a click (the card's, [S-2000]), Enter and its card menu's first line; one that opens nothing lights
/// nothing. A family subclasses it and says what it shows (<see cref="Shown"/>).
/// </summary>
public abstract partial class IconView : WordsView, IWidgetOpens, IWidgetContextActions, IWidgetKeys
{
    private readonly IWidgetHost _host;
    private readonly IconKind _kind;
    private WidgetConfig? _config;
    private IconShown _shown;

    /// <param name="host">The card's host: the launcher a click opens through.</param>
    /// <param name="kind">The kind: its glyph and what it opens.</param>
    protected IconView(IWidgetHost host, IconKind kind)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
        _kind = kind ?? throw new ArgumentNullException(nameof(kind));
        _shown = new IconShown(kind.Glyph);
    }

    /// <summary>What the icon shows for <paramref name="config"/>.</summary>
    protected abstract IconShown Shown(WidgetConfig config);

    /// <summary>[S-15004] What a click opens: the kind's source for the card's config and what it shows; null for none now.</summary>
    public CardOpen? Opens => _config is { } config && _kind.Opens is { } open ? open.Target(config, _shown) : null;

    /// <summary>[S-15004] The card menu's own line: the one that opens the source.</summary>
    public IReadOnlyList<WidgetAction> ContextActions
        => _kind.Opens is { } open && Opens is not null ? [new WidgetAction(Glyphs.Open, open.Label.Text(), () => Open())] : [];

    /// <summary>[S-15004] A click takes the keyboard only where Enter opens something.</summary>
    public bool WantsKeys => Opens is not null;

    public bool HandleKey(WidgetKey key) => key == WidgetKey.Enter && Open();

    protected override void OnApply(WidgetConfig config)
    {
        _config = config;
        Show(Shown(config));
    }

    /// <summary>[S-15001] Put <paramref name="shown"/> on the face.</summary>
    protected void Show(IconShown shown)
    {
        _shown = shown ?? throw new ArgumentNullException(nameof(shown));
        LightsUp(Opens is not null);
        Draw();
    }

    protected override string Whole => _shown.Name;

    protected override WordPlan Arrange(double width, double height, WordMeasure measure)
        => IconArrangement.Arrange(_shown.Glyph, _shown.Name, width, height, measure);

    /// <summary>[S-15004] Open the source through the host's launcher; said in the log where nothing opened.</summary>
    private bool Open()
    {
        if (Opens is not { } target)
        {
            return false;
        }

        var outcome = _host.Launcher.OpenCard(target);
        if (outcome != LaunchOutcome.Opened)
        {
            Log.Warn("icons", $"{_kind.Id}: opening its source opened nothing ({outcome})");
        }

        return true;
    }
}
