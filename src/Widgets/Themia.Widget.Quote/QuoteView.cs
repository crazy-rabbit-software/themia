using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Widget.Quote;

namespace Themia.App.Widgets;

/// <summary>
/// A line worth rereading, on a rotation: this view picks the quote; who said it stands in the title bar, the quote fills the card under it (<see cref="WordFill"/>).
/// <para>
/// Offline by construction: the quotes are the user's own list, seeded with a bundled set, and
/// which one shows is a pure function of the clock, the seed and how many times the widget has been
/// clicked (<see cref="QuoteRotation"/>). There is no quote service and nothing to be signed in
/// to, which is why this widget is as good on a train as on a desk.
/// </para>
/// <para>
/// Clicking shows the next one. That step is deliberately <b>not</b> persisted: it is a nudge,
/// not a setting, and writing to the state file every time someone clicks a quote would be a file write per click for
/// something that is supposed to come back to today's quote in the morning.
/// </para>
/// </summary>
internal sealed partial class QuoteView : WordsView, IWidgetAligned, IWidgetKeys, IWidgetContextActions
{
    private readonly IWidgetHost _host;
    private QuoteConfig _config = new();
    private Ticker? _ticker;
    private QuoteWords _words = new(string.Empty, string.Empty, string.Empty);

    /// <summary>The ticker subscription at the cadence the view needs now (<see cref="Ticker.Slot"/>).</summary>
    private readonly Ticker.Slot _tick = new();

    /// <summary>
    /// How many times the user has asked for the next one. Ephemeral on purpose: a reload comes back
    /// to the quote the rotation says it should be showing.
    /// </summary>
    private long _step;

    /// <summary>[S-11850] The moment a sample or a debug render stands at in place of now; null on the desktop.</summary>
    private DateTimeOffset? _pinned;

    private bool _detached = true;

    /// <summary>[S-21290] What stands in place of the words while there are none.</summary>
    private MessageView? _none;

    public QuoteView(IWidgetHost host)
        : base(barred: true)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));

        // [S-1990] Tapped, not the press, so the card's own drag in edit mode (which captures the pointer on the press) never steps it.
        Tapped += OnTapped;
    }

    private DateTimeOffset Now => _pinned ?? DateTimeOffset.Now;

    private long Turn => QuoteRotation.Period(Now, _config.Cadence) + _step;

    private int Index => QuoteRotation.Select(_config.EffectiveQuotes.Count, Turn, _config.Seed, _config.Shuffle);

    /// <summary>[S-1990] Only a list with somewhere to go steps (and takes the keyboard on a click).</summary>
    public bool WantsKeys => !_detached && !RolledUp && _config.EffectiveQuotes.Count > 1;

    /// <summary>[S-5711] [S-21297] On the card's right-click menu: another quote, with two or more; and this one copied, with who said it.</summary>
    public IReadOnlyList<WidgetAction> ContextActions =>
    [
        .. WantsKeys ? (WidgetAction[])[new(Glyphs.Reset, QuoteStr.WidgetsC_Quote_ShowAnother.Text(), OnAnother)] : [],
        .. _words.Quote.Length > 0 ? (WidgetAction[])[new(Glyphs.Copy, QuoteStr.Quote_Copy.Text(), OnCopy)] : [],
        .. BarActions,
    ];

    protected override void OnAttach(Ticker ticker)
    {
        _detached = false;
        _ticker = ticker;
    }

    /// <summary>A config (or [S-1110] another language: the marks are the new language's).</summary>
    protected override void OnApply(WidgetConfig config)
    {
        _config = config as QuoteConfig ?? new QuoteConfig();
        if (!_detached)
        {
            // Wake only as often as the cadence needs, and not at all for a quote that only changes when it is clicked.
            _ = _tick.Set(_ticker, _config.TickInterval, Turned);
        }

        Turned();
    }

    protected override void OnDetach()
    {
        _detached = true;
        _tick.Dispose();
        _ticker = null;
    }

    protected override WordPlan Arrange(double width, double height, WordMeasure measure)
        => WordFill.Arrange(new FilledWords([_words.Quote]) { Mark = _words.Mark, Align = Align, Bare = Bare }, width, height, measure, Beside);

    /// <summary>[S-21292] Who said it; a quote nobody's name stands under says what the widget is.</summary>
    protected override string? Titled => _words.Author.Length > 0 ? _words.Author : QuoteStr.WidgetsA_Catalog_Quote_Label.Text();

    /// <summary>[S-21290] No quote to say: the message base says so over the whole face, in the words and the size its own ladder gives the card.</summary>
    protected override FrameworkElement? Bar(WordPlan plan)
    {
        if (_words.Quote.Length > 0)
        {
            return null;
        }

        _none ??= new MessageView { Margin = default };
        _none.Show(new ItemListState(StatusKind.Empty, QuoteStr.Quote_None.Text()));
        return _none;
    }

    protected override string Whole => _words.Author.Length > 0 ? $"{_words.Quote}\n{_words.Author}" : _words.Quote;

    /// <summary>
    /// Pick the quote for right now. Cheap enough to run on every tick, because choosing is arithmetic; drawn again only where
    /// the words changed. An empty list says "No quote" (<see cref="Bar"/>); on a desktop the card's Set up stands in the face's place ([S-1862], WR-44).
    /// </summary>
    private void Turned()
    {
        LightsUp(WantsKeys);
        var words = QuoteText.Said(_config, Index, Strings.Current);
        if (words != _words)
        {
            _words = words;
            ShowBar();
            Draw();
        }
    }

    /// <summary>[S-1990] A click, Right, Space or Enter the next quote, Left the one before.</summary>
    public bool HandleKey(WidgetKey key)
    {
        var by = key switch { WidgetKey.Right or WidgetKey.Space or WidgetKey.Enter => 1, WidgetKey.Left => -1, _ => 0 };
        return by != 0 && Step(by);
    }

    private void OnTapped(object sender, TappedRoutedEventArgs args) => args.Handled |= !args.Handled && Step(1);

    private bool Step(int by)
    {
        if (!WantsKeys)
        {
            return false;
        }

        _step += by;
        Turned();
        return true;
    }

    /// <summary>
    /// [S-1495] The card menu's Show another quote shows a <i>random</i> other quote, as the original's shuffle did;
    /// a tap on the quote itself steps to the next one. Both are ephemeral (S-02).
    /// </summary>
    private void OnAnother()
    {
        if (WantsKeys)
        {
            _step += QuoteRotation.RandomStep(_config.EffectiveQuotes.Count, Turn, _config.Seed, _config.Shuffle, Random.Shared.Next());
            Turned();
        }
    }

    /// <summary>[S-21297] The quote in its marks and who said it on the clipboard.</summary>
    private void OnCopy()
    {
        if (!_host.CopyText(Whole))
        {
            Log.Warn("quote", "the quote was not copied");
        }
    }
}
