using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Themia.Widget.Quote;

namespace Themia.App.Widgets;

/// <summary>
/// A line worth rereading, on a rotation: a face of the text base (<see cref="TextView"/>), which lays it out; this view picks
/// the quote and maps it to the base's record (<see cref="QuoteText"/>).
/// <para>
/// Offline by construction: the quotes are the user's own list, seeded with a bundled set, and
/// which one shows is a pure function of the clock, the seed and how many times the widget has been
/// clicked — see <see cref="QuoteRotation"/>. There is no quote service and nothing to be signed in
/// to, which is why this widget is as good on a train as on a desk.
/// </para>
/// <para>
/// Clicking shows the next one (the base's step, [S-14945]). That step is deliberately <b>not</b> persisted: it is a nudge,
/// not a setting, and writing to the state file every time someone clicks a quote would be a file write per click for
/// something that is supposed to come back to today's quote in the morning.
/// </para>
/// </summary>
internal sealed partial class QuoteView : TextView
{
    private QuoteConfig _config = new();
    private Ticker? _ticker;

    /// <summary>The ticker subscription at the cadence the view needs now (<see cref="Ticker.Slot"/>).</summary>
    private readonly Ticker.Slot _tick = new();

    /// <summary>
    /// How many times the user has asked for the next one. Ephemeral on purpose: a reload comes back
    /// to the quote the rotation says it should be showing.
    /// </summary>
    private long _step;

    /// <summary>[S-11850] The bundled quote a sample or a debug render pins in place of the day's; null on the desktop.</summary>
    private int? _pinned;

    private bool _detached;

    public QuoteView(IWidgetHost host)
        : base(host, QuoteText.Kind)
    {
    }

    /// <summary>
    /// [S-5711] [S-12481] Show another quote on the card's right-click menu, with two quotes or more (a click
    /// on the quote does the same).
    /// </summary>
    protected override IReadOnlyList<WidgetAction> OwnActions => !_detached && _config.EffectiveQuotes.Count > 1
        ? [new(Glyphs.Reset, QuoteStr.WidgetsC_Quote_ShowAnother.Text(), OnAnother)]
        : [];

    protected override void OnAttach(Ticker ticker, WidgetConfig config)
    {
        _ticker = ticker;
        OnApply(config);
    }

    /// <summary>A config (or [S-1110] another language: the base asks again, the marks the new language's).</summary>
    protected override void OnApply(WidgetConfig config)
    {
        _config = config as QuoteConfig ?? new QuoteConfig();
        Subscribe();
        Render();
    }

    protected override void OnDetach()
    {
        if (_detached)
        {
            return;
        }

        _detached = true;
        _tick.Dispose();
        _ticker = null;
        Steps(null);
    }

    /// <summary>
    /// Wake only as often as the cadence needs, and not at all for a quote that only changes when it
    /// is clicked. A widget that is a sentence has no business waking the process once a second.
    /// </summary>
    private void Subscribe()
    {
        if (_detached)
        {
            return;
        }

        _ = _tick.Set(_ticker, _config.TickInterval, Render);
    }

    /// <summary>
    /// [S-1495] The card menu's Show another quote shows a <i>random</i> other quote, as the original's shuffle did;
    /// a tap on the quote itself steps to the next one. Both are ephemeral (S-02).
    /// </summary>
    private void OnAnother()
    {
        if (_detached)
        {
            return;
        }

        var count = _config.EffectiveQuotes.Count;
        var period = QuoteRotation.Period(DateTimeOffset.Now, _config.Cadence) + _step;
        _step += QuoteRotation.RandomStep(count, period, _config.Seed, _config.Shuffle, Random.Shared.Next());
        Render();
    }

    /// <summary>[S-1990] [S-14945] A click, Right, Space or Enter the next quote, Left the one before.</summary>
    private void Step(int by)
    {
        if (_detached)
        {
            return;
        }

        _pinned = null;
        _step += by;
        Render();
    }

    /// <summary>
    /// Pick the quote for right now and hand it to the face. Cheap enough to run on every tick, because choosing is
    /// arithmetic and the face's parts are already built.
    /// </summary>
    private void Render()
    {
        if (_detached)
        {
            return;
        }

        // [S-11306] The face for the config: its lines, its author's line, its style's mark, set for the whole list.
        Shape(QuoteText.Face(_config));

        // [S-1990] Only a list with somewhere to go steps (and takes the keyboard on a click).
        var quotes = _config.EffectiveQuotes;
        Steps(quotes.Count > 1 ? Step : null);

        var period = QuoteRotation.Period(DateTimeOffset.Now, _config.Cadence) + _step;
        var index = _pinned is { } pinned && pinned < quotes.Count ? pinned : QuoteRotation.Select(quotes.Count, period, _config.Seed, _config.Shuffle);

        // An empty list is a real state (the user cleared it), not a failure to load: the card says so with the message
        // base's Set up in the face's place ([S-1862], WR-44), so the face under it shows nothing of its own.
        Present(index < 0 ? new TextShown(string.Empty) : QuoteText.Shown(quotes[index], _config.Style, Strings.Current));
    }
}
