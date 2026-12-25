using Themia.App.Services.Sync;
using Themia.Core.Widgets;

namespace Themia.App.Services.Web;

/// <summary>
/// [S-2661] The feeds every Rss widget in every view reads, kept fresh in the background: the one place
/// a feed is fetched. A widget draws what <see cref="Peek"/> holds (restored from the store at
/// launch, [S-1300]) and hears <see cref="Updated"/>; a view switch, a card rebuild or a resize asks
/// nothing. The cadence, back-off, network wake and Refresh are <see cref="AnswerSync{T}"/>'s, shared
/// with weather and quotes ([S-2663]).
/// <para>
/// UI thread: the ticker and the widgets are there, and each fetch resumes there.
/// </para>
/// </summary>
internal sealed class FeedSync : IDisposable
{
    private readonly SyncHost _sync;
    private readonly AnswerSync<FeedDocument> _answers;
    private bool _disposed;

    public FeedSync(SyncHost sync, Ticker ticker)
    {
        _sync = sync;
        _answers = new AnswerSync<FeedDocument>("rss", ticker);
        _sync.InterestsChanged += Reconcile;
        _sync.NetworkAvailable += _answers.Wake;
        Reconcile();
    }

    /// <summary>Raised on the UI thread with the address of a feed whose answer or state changed.</summary>
    public event Action<string>? Updated
    {
        add => _answers.Updated += value;
        remove => _answers.Updated -= value;
    }

    /// <summary>The last good answer for a feed, regardless of age; never asks.</summary>
    public static Fetched<FeedDocument>? Peek(string url) => FeedService.Peek(url);

    /// <summary>What a widget draws of a feed: its newest articles, and how the last attempt went where that is to be told ([S-23823]).</summary>
    public Fetched<FeedDocument>? Last(string url) => _answers.Answer(url);

    public bool Busy(string url) => _answers.Busy(url);

    /// <summary>
    /// A shown widget's feeds. Nothing is asked for a feed already held; one never fetched (a feed
    /// just typed in) is asked now.
    /// </summary>
    public void Show(IReadOnlyList<string> urls, TimeSpan interval)
    {
        ArgumentNullException.ThrowIfNull(urls);
        _answers.Show(urls.Select(url => Want(url, interval)));
    }

    /// <summary>[S-1303] The user's Refresh: these feeds now, past freshness and back-off.</summary>
    public void Refresh(IReadOnlyList<string> urls, TimeSpan interval)
    {
        ArgumentNullException.ThrowIfNull(urls);
        _answers.Refresh(urls.Select(url => Want(url, interval)));
    }

    private static AnswerWant<FeedDocument> Want(string url, TimeSpan interval)
        => new(
            url,
            interval,
            (freshFor, force) => FeedService.LoadAsync(url, freshFor, CancellationToken.None, force),
            () => Peek(url));

    private void Reconcile()
    {
        if (!_disposed)
        {
            _answers.Reconcile(_sync.Interests.Feeds.Select(f => Want(f.Url, f.Interval)));
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _sync.InterestsChanged -= Reconcile;
        _sync.NetworkAvailable -= _answers.Wake;
        _answers.Dispose();
    }
}
