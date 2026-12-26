using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services;
using Themia.App.Services.Web;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Widget.Rss;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Lists;

namespace Themia.App.Widgets;

/// <summary>
/// Headlines from one or several feeds, merged newest first, as a Windows 11 list: a kit list
/// ([S-7060]) over the feed sync, shaped by <see cref="RssSpec"/>.
/// <para>
/// Everything on this widget was written by somebody else and fetched over the network: a title, a
/// summary, a link. All of it is <b>text</b> here and nothing else. The parser strips tags before
/// any of it arrives and refuses a link that is not http or https, and the kit's item rules check
/// it again ([S-7002]), so the worst a hostile feed can do to this widget is put rude words in it.
/// </para>
/// <para>
/// Double-click to open, not single. A widget sits under the pointer's path across the desktop, and
/// one stray click sending a browser to a stranger's URL is how a glanceable surface becomes a
/// hazard.
/// </para>
/// </summary>
internal sealed partial class RssView : Grid, IWidgetView, IWidgetSurfaceAware,
    IWidgetSizeAware, IWidgetContextActions, IWidgetKeys, IWidgetGrounds
{
    private readonly KitBinding _binding;

    /// <summary>[S-20303] The head (its title, the search over the headlines) and the list beside it.</summary>
    private readonly HeadFrame _frame = new();

    /// <summary>[S-22110] What the widget says where its card is too small for a list.</summary>
    private readonly ListFaceView _small = new();
    private IWidgetSurface? _surface;
    private readonly FeedSource _source;

    private RssConfig _config = new();

    /// <summary>
    /// [S-13a] A copy of the settings this view last acted on, which is what a change is measured
    /// against. Not <c>_config</c>: the selection's page edits the live config object in place.
    /// </summary>
    private RssConfig _applied = new();

    private Ticker? _ticker;

    public RssView(IWidgetHost host)
    {
        _source = new FeedSource(host.Feeds);
        var kit = new ItemKit(host, (item, now) => RssSpec.Base(item, _config.Drawn(), _config.Shows, now), () => _config.Drawn())
        {
            Flow = ItemFlow.One,
            CanOpen = () => _surface is not { EditMode: true } && !host.IsPreview,
        };
        kit.List.GroundsChanged += () => GroundsChanged?.Invoke();
        _binding = new KitBinding(host, RssSpec.Spec, kit, RssSpec.Actions);

        // [S-22097] "News" until the user gives it another title: each headline says its feed, and several names are no title.
        _frame.Head.Searched += query => _binding.Query = query;
        _frame.Head.PickFirst = () => kit.List.Point(0);
        _frame.Titled(static () => RssStr.Rss_Head_Title.Text());
        _frame.BodySized = _binding.Size;
        _frame.Over(kit.List);
        _frame.SmallFace(_small, static size => !HeadForms.IsList(size.Width, size.Height));
        _frame.Message(_binding.State);
        Children.Add(_frame);

        _frame.GroundsChanged += () => GroundsChanged?.Invoke();

        // Rolled up, the head says how many headlines the feeds hold; open, how many are from today.
        _binding.Drawn += () =>
        {
            var now = _binding.Clock();
            _frame.Head.CountPhrase(ItemFact.Of(RssSpec.Phrase(Strings.Current, _binding.Last.Items, now)));
            // Before the feeds have answered it counts nothing: "0 today" would be a claim.
            _small.Show(_binding.Last.Items.Count == 0
                ? new Themia.Sdk.Lists.ListFace { Glyph = Glyphs.Rss }
                : RssSpec.Face(Strings.Current, _binding.Last.Items, now, Themia.Sdk.Items.ItemDensities.Drawn(_config), _config.Shows));
            _frame.Head.Overview(Glyphs.Rss, _binding.Last.Items.Count, static n => RssStr.Rss_Head_Headlines.Plural(n));
        };

        // [S-12481] The problem glyph while a feed failed under the articles on screen ([S-7042]) and the
        // ring while a refresh is out ([S-1303]), over the content's top end.
        _binding.Status.Place(this);
    }

    public void Bind(IWidgetSurface surface) => _surface = surface;

    /// <inheritdoc />
    public event Action? GroundsChanged;

    /// <summary>[S-16640] While they stand apart, every headline's box (under the head).</summary>
    public IReadOnlyList<Themia.Core.Geometry.DipRect>? Grounds => _frame.Grounds(_binding.List.Grounds);

    /// <summary>[S-20054] Transparent, its items stand apart as cards of their own.</summary>
    public void ApplyGround(WidgetGround ground) => _frame.Ground = ground;

    /// <summary>[S-1303] The head's own, and Refresh: the network now, past the cache and any back-off.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => [.. _frame.Actions, .. _binding.CardActions];

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _ticker = ticker;
        Configure(config);
        Strings.Changed += OnLanguage;
        _frame.Attach(_surface);
        _frame.Show(_config.Head);

        // [S-1300] What the sync service holds is drawn at once: a feed restored at launch, or one
        // another widget already reads, is not "Loading" until its next fetch.
        _binding.Attach(ticker, _source, _config, _config.TickInterval);
    }

    public void ApplySize(WidgetArea area) => _binding.Size(_frame.Size(area));

    private void OnLanguage(Locale locale) => _frame.Relabel();

    public void ApplyConfig(WidgetConfig config)
    {
        if (_ticker is null)
        {
            Configure(config);
            return;
        }

        // Only the addresses change what comes back. Toggling the preview or the source
        // line redraws what is already in hand — it must not fetch the feeds again.
        var needsFetch = Configure(config);
        _frame.Show(_config.Head);
        if (needsFetch)
        {
            _binding.ReleaseCursor();
        }

        _binding.Apply(_source, _config, _config.TickInterval, show: needsFetch);
    }

    /// <summary>Take the config; true when the feeds it reads changed.</summary>
    private bool Configure(WidgetConfig config)
    {
        var next = config as RssConfig ?? new RssConfig();
        var previous = _applied;
        _config = next;
        _applied = (RssConfig)next.Clone();

        var needsFetch = !previous.FeedUrls.SequenceEqual(next.FeedUrls);

        _source.Configure(next, needsFetch);
        return needsFetch;
    }

    /// <summary>
    /// [S-1306] [S-1568] A key from the shell's keyboard lease ([S-800], a click in the widget takes
    /// it). Returns whether the key was used.
    /// </summary>
    public bool HandleKey(WidgetKey key) => !_frame.TakesNoKeys && _binding.HandleKey(key);

    public void Detach()
    {
        Strings.Changed -= OnLanguage;
        _frame.Detach();
        _binding.Dispose();
        _source.Detach();
        _ticker = null;
    }

    /// <summary>
    /// [S-2661] The widget's feeds as a kit source: what the feed sync holds for each address, kept
    /// through failures ([S-25]), merged newest first ([S-1302]). The sync is the one place a feed is
    /// fetched; this only reads it and says which feeds are on screen.
    /// </summary>
    private sealed class FeedSource(IFeedAnswers feeds) : IKitSource
    {
        /// <summary>The last answer per feed address, held through failures ([S-25]).</summary>
        private readonly Dictionary<string, Fetched<FeedDocument>> _parts = new(StringComparer.Ordinal);

        private RssConfig _config = new();
        private bool _listening;

        public event Action? Changed;

        public bool Busy => _config.FeedUrls.Any(feeds.Busy);

        public void Configure(RssConfig config, bool changed)
        {
            _config = config;
            if (changed)
            {
                _parts.Clear();
            }

            if (!_listening)
            {
                _listening = true;
                feeds.Updated += OnFeedUpdated;
            }
        }

        /// <summary>[S-2661] Tell the sync service the feeds are on screen; <paramref name="refresh"/> (the user's Refresh) asks now.</summary>
        public void Show(bool refresh)
        {
            var urls = _config.FeedUrls;
            if (urls.Count == 0)
            {
                return;
            }

            feeds.Show(urls, _config.TickInterval, refresh);
            Take();
        }

        /// <summary>[S-2661] A feed's answer or state changed in the sync service.</summary>
        private void OnFeedUpdated(string url)
        {
            if (!_config.FeedUrls.Contains(url))
            {
                return;
            }

            Take();
            Changed?.Invoke();
        }

        /// <summary>Take what the service holds for each feed, keeping the articles through a failure.</summary>
        private void Take()
        {
            foreach (var url in _config.FeedUrls)
            {
                var last = feeds.Last(url);
                var held = feeds.Held(url);

                if (last is { Value: not null })
                {
                    _parts[url] = last;
                }
                else if (held is not null)
                {
                    // The articles stay on screen; the header says how old they are and what failed.
                    _parts[url] = last is null ? held : held.Stale(last.Status, last.Detail);
                }
                else if (last is not null)
                {
                    _parts[url] = last;
                }
            }
        }

        /// <summary>The feeds in the order the user listed them, each with whatever is held for it.</summary>
        private List<FeedPart> Parts()
            => [.. _config.FeedUrls.Select(url => _parts.TryGetValue(url, out var part)
                ? new FeedPart(url, part.Value, part.Status, part.Detail, part.At)
                : new FeedPart(url, null, FetchStatus.Loading, null))];

        public KitRead Read()
        {
            if (_config.FeedUrls.Count == 0)
            {
                // No feed at all is the card's Set up button ([S-1862]); refused ones say why.
                var refused = _config.ResolvedFeeds.FirstOrDefault(r => !r.IsValid);
                return new KitRead([], [], Stated: new KitStated(_config.ResolvedFeeds.Count == 0 ? string.Empty : WebInput.Explain(refused.Problem)));
            }

            var parts = Parts();
            var merged = FeedAggregate.Merge(parts);
            return new KitRead(
                [.. merged.Entries.Select(RssSpec.Item)],
                FeedAggregate.Outcomes(parts));
        }

        /// <summary>[S-11850] A sample only: hold these answers as if the sync had brought them.</summary>
        public void HoldForPreview(RssConfig config, IReadOnlyDictionary<string, Fetched<FeedDocument>> parts)
        {
            _config = config;
            _parts.Clear();
            foreach (var (url, part) in parts)
            {
                _parts[url] = part;
            }

            Changed?.Invoke();
        }

        public void Detach()
        {
            if (_listening)
            {
                _listening = false;
                feeds.Updated -= OnFeedUpdated;
            }
        }
    }
}
