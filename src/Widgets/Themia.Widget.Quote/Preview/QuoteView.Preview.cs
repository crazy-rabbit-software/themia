using Themia.Core.Model;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917]): <c>sample</c> the quote's sample (<see cref="ShowSampleAsync"/>), <c>tree</c> the longest bundled one
/// (the plant-a-tree proverb), <c>long</c> a paragraph, <c>unsigned</c> one nobody's name stands under, <c>off</c> the sample with
/// What comes next off, <c>none</c> an empty list.
/// </summary>
internal sealed partial class QuoteView
{
    /// <summary>The days after the sample's on which the bundled order reaches the longest of the sixteen.</summary>
    private const int TreeDays = 10;

    protected override IReadOnlyList<string> OwnPreviewStates { get; } = ["sample", "tree", "long", "unsigned", "off", "none"];

    protected override Task ShowOwnPreviewStateAsync(string state)
    {
        var shown = (QuoteConfig)_config.Clone();
        if (state is "long" or "unsigned")
        {
            foreach (var quote in shown.Quotes)
            {
                quote.Text = state == "long" ? string.Join(' ', Enumerable.Repeat(quote.Text, 6)) : quote.Text;
                quote.Author = state == "long" ? quote.Author : string.Empty;
            }
        }

        if (state == "none")
        {
            shown.Quotes = [];
        }

        if (state == "off")
        {
            shown.HiddenParts = [QuotePart.Next];
        }

        ApplyConfig(shown);
        Pin(state == "tree" ? SampleDay.AddDays(TreeDays) : SampleDay);
        return Task.CompletedTask;
    }
}
