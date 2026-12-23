using System.Text.Json.Serialization;
using Themia.Core.Accounts;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Widget.Quote;
using Themia.Sdk.Parts;

namespace Themia.Core.Model;

/// <summary>[S-6074] The quote's rows that depend on another setting, in menu order.</summary>
public enum QuoteSetting
{
    /// <summary>Shuffle: only with two quotes or more to turn between.</summary>
    Shuffle,

    /// <summary>Reshuffle: only with Shuffle on.</summary>
    Reshuffle,

    /// <summary>How often it turns: only with two quotes or more.</summary>
    Cadence,
}

/// <summary>One quote, as stored.</summary>
public sealed class QuoteItem
{
    public string Text { get; set; } = string.Empty;

    public string Author { get; set; } = string.Empty;

    public QuoteItem Clone() => new() { Text = Text, Author = Author };
}

/// <summary>
/// A line worth rereading, on a rotation.
/// <para>
/// Entirely offline. The quotes are the user's own list, seeded with a bundled set, and which one
/// shows is a pure function of the clock and the seed — see <see cref="QuoteRotation"/>. There is
/// no quote service, no fetch and no cache, which is also why this widget works on the first run
/// with no network and keeps working on a laptop in a tunnel.
/// </para>
/// </summary>
public sealed class QuoteConfig : WidgetConfig, IShownSettings<QuoteSetting>, IContentAligned, ISetupRule, IHasParts<QuotePart>
{
    /// <summary>[S-6906] It waits for setup while this holds.</summary>
    public bool NeedsSetup(FeatureSet signedIn) => EffectiveQuotes.Count == 0;

    /// <summary>[S-1862] The Set up row's sentence while the list is empty: "Add a quote".</summary>
    string? ISetupRule.SetupSentence => QuoteStr.WidgetsC_Quote_Settings_Add_Title.Text();

    public QuoteConfig()
    {
        foreach (var quote in QuoteRotation.Bundled)
        {
            Quotes.Add(new QuoteItem { Text = quote.Text, Author = quote.Author });
        }
    }

    /// <summary>The user's list, in order.</summary>
    public List<QuoteItem> Quotes { get; set; } = [];

    /// <summary>How often it turns over on its own.</summary>
    public QuoteCadence Cadence { get; set; } = QuoteCadence.Daily;

    /// <summary>Walk the list in order, or each lap through it in an order of its own ([S-21296]).</summary>
    public bool Shuffle { get; set; }

    /// <summary>Which shuffle. Changing it reshuffles the whole rotation, deterministically.</summary>
    public int Seed { get; set; } = 1;

    /// <summary>
    /// [S-6074] [S-1502] The rotation's lines turn between quotes, so they are offered with two or
    /// more (one quote, or none, shows the same whatever they say); Reshuffle is a new seed, and the
    /// seed is only read by the shuffle, so it is offered with Shuffle on.
    /// </summary>
    [JsonIgnore]
    public IReadOnlyList<QuoteSetting> ShownSettings => EffectiveQuotes.Count < 2 ? []
        : Shuffle ? [QuoteSetting.Shuffle, QuoteSetting.Reshuffle, QuoteSetting.Cadence]
        : [QuoteSetting.Shuffle, QuoteSetting.Cadence];

    /// <summary>[S-19000] The parts left out.</summary>
    [JsonConverter(typeof(PartsJsonConverter<QuotePart>))]
    public List<QuotePart> HiddenParts { get; set; } = [];

    /// <summary>[S-19002] With one quote or none nothing comes next.</summary>
    public bool Offers(QuotePart part) => part != QuotePart.Next || EffectiveQuotes.Count > 1;

    /// <summary>
    /// The quotes that are actually showable: blank rows in the editor are not quotes, and a list
    /// of them is an empty list rather than a widget full of quotation marks round nothing.
    /// </summary>
    [JsonIgnore]
    public IReadOnlyList<QuoteLine> EffectiveQuotes
    {
        get
        {
            var lines = new List<QuoteLine>(Quotes.Count);

            foreach (var quote in Quotes)
            {
                if (string.IsNullOrWhiteSpace(quote.Text))
                {
                    continue;
                }

                lines.Add(new QuoteLine(quote.Text.Trim(), quote.Author?.Trim() ?? string.Empty));
            }

            return lines;
        }
    }

    /// <summary>How often the widget needs to wake. Zero means it never does.</summary>
    [JsonIgnore]
    public TimeSpan TickInterval => QuoteRotation.TickInterval(Cadence);

    public override IReadOnlyList<string> Repair() => [.. PartRules.Repair<QuotePart, QuoteParts>(this, "quote")];

    public override WidgetConfig Clone()
    {
        // Not the seeding constructor: see ColorSwatchConfig.Clone.
        var copy = new QuoteConfig
        {
            Cadence = Cadence,
            Shuffle = Shuffle,
            Seed = Seed,
            HiddenParts = [.. HiddenParts ?? []],
        };

        copy.Quotes.Clear();

        foreach (var quote in Quotes)
        {
            copy.Quotes.Add(quote.Clone());
        }

        return copy;
    }
}

/// <summary>[S-19000] A part of the quote's face that can be left out.</summary>
public enum QuotePart
{
    /// <summary>Who said it, under the quote.</summary>
    Author = 0,

    /// <summary>[S-21294] On a large card, the quotes that come next; without them it says when the quote turns.</summary>
    Next = 1,
}

/// <summary>[S-19001] The quote's part table: who said it and what comes next are details.</summary>
public sealed class QuoteParts : IPartTable<QuotePart>
{
    private QuoteParts()
    {
    }

    public static PartGroup Group(QuotePart part) => part switch
    {
        QuotePart.Author or QuotePart.Next => PartGroup.Details,
    };

    public static string Name(QuotePart part) => part switch
    {
        QuotePart.Author => QuoteStr.WidgetsC_Quote_Settings_ShowAuthor_Label.Text(),
        QuotePart.Next => QuoteStr.Quote_Next.Text(),
    };
}
