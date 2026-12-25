using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Themia.Core.Links;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Widgets;

/// <summary>
/// [S-17707] The widget on its view's links ([S-11910]..[S-11912]): the pointer over its graph is the moment of the history under
/// it (the bar or the day nearest), published with the symbol or the pair as its subject; a moment pointed at on another history
/// of the same subject puts the card at it: the headline then, the moment where the change stands ([S-21110]), live again when
/// the pointer goes.
/// </summary>
internal sealed partial class StockView
{
    private readonly WidgetLinks _links = new();

    /// <summary>The history drawn now, oldest first: each sample's moment, its value as the headline writes it and, [S-20094], the price then where that value is a worth (else empty).</summary>
    private IReadOnlyList<(DateTimeOffset At, string Value, string Price)> _history = [];

    /// <summary>[S-11912] The moment the card stands at now, or null while it is live.</summary>
    private InstantLink? _standsAt;

    /// <summary>What a moment is of: the symbol's, or the pair's.</summary>
    private string Subject => _config.Shows == StockShows.ExchangeRate
        ? LinkInstants.Subject("rate", $"{_config.EffectiveBase}/{_config.EffectiveQuote}")
        : LinkInstants.Subject("stock", _config.EffectiveSymbol);

    /// <summary>Take part on the one path a chart's moments take (from the constructor): it lives as long as the view.</summary>
    private void JoinInstants()
        => _ = new ChartMoments(_links, LinkTopics.HoveredInstant, this, InstantUnder, () => Subject, _ => { }, OnInstant, () => _frame.Trend is not null);

    /// <summary>[S-11911] The pointer over the graph: the sample nearest across it, its moment.</summary>
    private DateTimeOffset? InstantUnder(PointerRoutedEventArgs args)
        => _history.Count >= 2 && _frame.Trend is { } graph && LinkInstants.IndexAt(Along(args, graph), graph.Width, _history.Count) is { } i
            ? _history[i].At
            : null;

    /// <summary>How far along the graph the pointer is; time runs left to right where the card is mirrored, too.</summary>
    private double Along(PointerRoutedEventArgs args, GraphBox graph)
    {
        var x = args.GetCurrentPoint(_frame).Position.X - graph.X;
        return _frame.FlowDirection == FlowDirection.RightToLeft ? graph.Width - x : x;
    }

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

    /// <summary>[S-11912] The facts at the moment pointed at, or as they are.</summary>
    private MeterFacts AtInstant(MeterFacts facts, InstantCaption caption)
    {
        if (_standsAt is not { } moment || LinkInstants.Nearest([.. _history.Select(h => h.At)], moment.At) is not { } index)
        {
            return facts;
        }

        var (at, value, price) = _history[index];
        return StockFactRules.At(facts, value, price, LinkInstants.Caption(at, Now, caption));
    }
}
