using Microsoft.UI.Xaml.Input;
using Themia.Core.Links;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Widgets;

/// <summary>
/// [S-17707] The Stocks widget on its view's links, as its removed charts were ([S-11910]..[S-11912]): in a graph style the
/// pointer over the card is the moment of the history under it (the bar or the day nearest across the plot), published with
/// the symbol or the pair as its subject; a moment pointed at on another history of the same subject puts the item at it:
/// the price or the rate then at its end, the moment its line ([S-11914]), live again when the pointer goes.
/// </summary>
internal sealed partial class StockView
{
    private readonly WidgetLinks _links = new();

    /// <summary>The history drawn now, oldest first: each sample's moment and its value as the item writes it.</summary>
    private IReadOnlyList<(DateTimeOffset At, string Value)> _history = [];

    /// <summary>[S-11912] The moment the item stands at now, or null while it is live.</summary>
    private InstantLink? _standsAt;

    /// <summary>What a moment is of: the symbol's, or the pair's.</summary>
    private string Subject => _config.Shows == StockShows.ExchangeRate
        ? LinkInstants.Subject("rate", $"{_config.EffectiveBase}/{_config.EffectiveQuote}")
        : LinkInstants.Subject("stock", _config.EffectiveSymbol);

    /// <summary>Take part on the one path a chart's moments take (from the constructor): it lives as long as the view.</summary>
    private void JoinInstants()
        => _ = new ChartMoments(_links, LinkTopics.HoveredInstant, this, InstantUnder, () => Subject, _ => { }, OnInstant, () => _config.GraphAt is not null);

    /// <summary>[S-11911] The pointer over the card: the sample nearest across it, its moment.</summary>
    private DateTimeOffset? InstantUnder(PointerRoutedEventArgs args)
        => _history.Count >= 2 && LinkInstants.IndexAt(args.GetCurrentPoint(this).Position.X, ActualWidth, _history.Count) is { } i
            ? _history[i].At
            : null;

    /// <summary>Another widget of the view points at a moment of this subject, or let go of it.</summary>
    private void OnInstant(InstantLink? moment)
    {
        var standsAt = moment is not null && moment.Subject == Subject ? moment : null;
        if (standsAt == _standsAt)
        {
            return;
        }

        _standsAt = standsAt;
        Render();
    }

    /// <summary>[S-11912] The first item at the moment pointed at (its value then, the moment its line), or as it is.</summary>
    private IReadOnlyList<Item> AtInstant(IReadOnlyList<Item> items, InstantCaption caption)
    {
        if (_standsAt is not { } moment || items.Count == 0 || items[0].End is not { } end
            || LinkInstants.Nearest([.. _history.Select(h => h.At)], moment.At) is not { } index)
        {
            return items;
        }

        var (at, value) = _history[index];
        var then = items[0] with
        {
            End = end with { Value = value },
            Subtitle = LinkInstants.Caption(at, DateTimeOffset.Now, caption),
            SubtitleRole = ColourRole.TextSecondary,
        };
        return [then, .. items.Skip(1)];
    }
}
