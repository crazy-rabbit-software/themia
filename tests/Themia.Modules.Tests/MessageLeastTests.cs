using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Message;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-18674] No kind that can show the message base with its action has a least under the message's own: at its least size the
/// action stands whole and the sentence keeps a few characters (a coordinator's call, 2026-12-10, after the forecast curve's
/// least of 60 cut its Retry to "R").
/// </summary>
public sealed class MessageLeastTests
{
    /// <summary>The kinds whose own view shows the message with Retry when a load fails with nothing held.</summary>
    public static TheoryData<string> Online() => new()
    {
        "weatherNow", "weatherForecast", "airQuality", "stock", "rainNextHour", "gallery", "videoStream", "calendar", "meeting", "contact",
    };

    [Theory]
    [MemberData(nameof(Online))]
    public void S18674_a_kind_whose_view_shows_the_message_says_so(string kind)
        => Assert.True(ModuleCatalog.Of(new WidgetId(kind)).ShowsMessage, kind);

    [Fact]
    public void S18674_every_kind_that_can_show_the_message_holds_it_whole_at_its_least_in_every_style()
    {
        var short_ = new List<string>();
        var count = 0;
        foreach (var kind in ModuleCatalog.Widgets)
        {
            var styles = WidgetStyles.For(kind.Id);
            foreach (var style in styles.Count == 0 ? [(StyleOption?)null] : styles.Select(s => (StyleOption?)s))
            {
                var config = kind.CreateDefault();
                if (style is { } chosen)
                {
                    WidgetStyles.Set(config, chosen.Value);
                }

                if (!kind.HoldsMessage(config))
                {
                    continue;
                }

                count++;
                var least = kind.Sizing(config).Min;
                if (!MessageLayout.Holds(least.Width, least.Height, MessageLayout.Widest))
                {
                    short_.Add($"{kind.Id.Value}@{style?.Name ?? "-"} {least.Width}x{least.Height}");
                }
            }
        }

        Assert.True(count > 20, $"only {count} looks found");
        Assert.True(short_.Count == 0, string.Join("; ", short_));
    }
}
