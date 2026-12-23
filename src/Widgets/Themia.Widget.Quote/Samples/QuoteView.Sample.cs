namespace Themia.App.Widgets;

/// <summary>
/// [S-11850] [S-1917] The quote's sample: a day whose quote in the bundled order is Newton's (a sentence of a typical length), so the picture and
/// the quotes to come under it are the same on every day.
/// </summary>
internal sealed partial class QuoteView : IWidgetSample
{
    /// <summary>A Wednesday whose turn in the bundled sixteen is the fourth.</summary>
    internal static readonly DateTimeOffset SampleDay = new(2026, 5, 6, 10, 42, 0, TimeSpan.Zero);

    public Task ShowSampleAsync()
    {
        Pin(SampleDay);
        return Task.CompletedTask;
    }

    private void Pin(DateTimeOffset day)
    {
        (_pinned, _step) = (day, 0);
        Turned();
    }
}
