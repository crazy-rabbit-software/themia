using Themia.App.Services;
using Themia.Core.Localization;
using Themia.Sdk.Readings;

namespace Themia.Sdk.WinUI.Readings;

/// <summary>[S-20964] What a kind has to say its facts from.</summary>
/// <param name="Reading">The newest reading.</param>
/// <param name="Spans">What each of its series did over the config's span (<c>MeterSource.SpanCount</c>).</param>
/// <param name="Programs">What uses it most (<c>MeterSource.UsedBy</c>); empty for a kind that lists none.</param>
/// <param name="Now">When.</param>
public sealed record MeterTold(MeterReading Reading, IReadOnlyList<MeterSpan> Spans, IReadOnlyList<MeterRow> Programs, DateTimeOffset Now)
{
    /// <summary>The first series' span.</summary>
    public MeterSpan Span => Spans.Count > 0 ? Spans[0] : MeterSpan.Empty;

    /// <summary>[S-21389] The first series' points themselves, up to the longest span.</summary>
    public MeterPoints Held { get; init; } = MeterPoints.None;

    /// <summary>The language the words are in.</summary>
    public Locale Locale { get; } = Strings.Current;
}
