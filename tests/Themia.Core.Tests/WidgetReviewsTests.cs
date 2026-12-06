using Themia.Core.Settings;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-17240]..[S-17244] The owner's widget review file: what is stored, what is dropped, round trip and its list.</summary>
public sealed class WidgetReviewsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void S17242_kept_items_without_a_note_blanks_and_repeats_are_not_stored()
    {
        var review = WidgetReviews.Tidy(new WidgetReview
        {
            Kind = "clock",
            Tags = [ReviewTag.TextTooBig, ReviewTag.ImproveDesign, ReviewTag.TextTooBig],
            Comment = "   ",
            Styles = [new() { Key = "flip", Verdict = ReviewItemVerdict.Keep }, new() { Key = "word", Verdict = ReviewItemVerdict.Remove }, new() { Key = "analog", Note = " hands thinner " }],
            AddStyles = [" neon ", "", "Neon", "binary"],
            Settings = [new() { Key = "seconds", Verdict = ReviewItemVerdict.Refine }, new() { Key = "seconds", Verdict = ReviewItemVerdict.Remove }],
        });

        Assert.Equal([ReviewTag.ImproveDesign, ReviewTag.TextTooBig], review.Tags);
        Assert.Null(review.Comment);
        Assert.Equal(["word", "analog"], review.Styles.Select(s => s.Key));
        Assert.Equal("hands thinner", review.Styles[1].Note);
        Assert.Equal(["neon", "binary"], review.AddStyles);
        Assert.Equal(ReviewItemVerdict.Remove, Assert.Single(review.Settings).Verdict);
    }

    [Fact]
    public void S17243_a_change_clears_handled_and_a_review_that_says_nothing_is_removed()
    {
        var book = new WidgetReviewBook { Widgets = new Dictionary<string, WidgetReview> { ["clock"] = new() { Kind = "clock", Verdict = ReviewVerdict.Polish, Handled = "2026-12-05" } } };

        var changed = WidgetReviews.Set(book, book.Widgets["clock"] with { Verdict = ReviewVerdict.NeedsWork }, Now);
        Assert.Null(changed.Widgets["clock"].Handled);
        Assert.Equal(Now, changed.Widgets["clock"].Updated);

        var cleared = WidgetReviews.Set(changed, new WidgetReview { Kind = "clock" }, Now);
        Assert.Empty(cleared.Widgets);
    }

    [Fact]
    public void S17240_the_file_round_trips_and_a_file_that_is_no_review_is_refused()
    {
        var book = WidgetReviews.Set(new WidgetReviewBook(), new WidgetReview
        {
            Kind = "weatherNow",
            Name = "Weather now",
            Verdict = ReviewVerdict.Rethink,
            Priority = ReviewPriority.High,
            Tags = [ReviewTag.MergeWidget],
            Comment = "merge with forecast",
            Settings = [new() { Key = "units", Text = "Units", Verdict = ReviewItemVerdict.Remove }],
            AddSettings = ["wind gusts"],
        }, Now);

        var text = WidgetReviews.Write(book);
        Assert.Contains("\"verdict\": \"Rethink\"", text, StringComparison.Ordinal);
        var back = WidgetReviews.Read(text);
        Assert.NotNull(back);
        Assert.Equal(text, WidgetReviews.Write(back));

        Assert.Empty(WidgetReviews.Read(null)!.Widgets);
        Assert.Null(WidgetReviews.Read("{ not json"));
    }

    [Fact]
    public void S17244_the_list_puts_open_high_priority_rethinks_first_and_says_every_note()
    {
        var book = new WidgetReviewBook();
        book = WidgetReviews.Set(book, new WidgetReview { Kind = "a", Name = "Alpha", Verdict = ReviewVerdict.Good }, Now);
        book = WidgetReviews.Set(book, new WidgetReview
        {
            Kind = "b",
            Name = "Beta",
            Verdict = ReviewVerdict.Rethink,
            Priority = ReviewPriority.High,
            Styles = [new() { Key = "flip", Text = "Flip", Verdict = ReviewItemVerdict.Refine, Note = "slower" }],
            AddStyles = ["neon"],
        }, Now);

        var digest = WidgetReviews.Digest(book);
        Assert.True(digest.IndexOf("## Beta", StringComparison.Ordinal) < digest.IndexOf("## Alpha", StringComparison.Ordinal));
        Assert.Contains("- Style \"Flip\": Refine: slower", digest, StringComparison.Ordinal);
        Assert.Contains("- Add style: neon", digest, StringComparison.Ordinal);
        Assert.Contains("Good: 1, Rethink: 1", digest, StringComparison.Ordinal);
    }

    [Fact]
    public void S17242_the_settings_listed_are_the_lines_that_set_something_a_submenu_s_under_its_name()
    {
        SettingsLine[] lines =
        [
            new SettingsHeading("h", "Shows"),
            new SettingsToggle("seconds", "Show seconds", null, false, _ => { }),
            new SettingsSeparator("s"),
            new SettingsNote("n", "A note"),
            new SettingsSubmenu("units", "Units", null, [new SettingsToggle("wind", "Wind", null, true, _ => { })]),
            new SettingsCommand("refresh", "Refresh", null, () => { }),
        ];

        Assert.Equal([("seconds", "Show seconds"), ("wind", "Units › Wind"), ("refresh", "Refresh")], WidgetReviews.SettingRows(lines));
    }
}
