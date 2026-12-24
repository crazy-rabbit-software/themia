using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Timers;
using Themia.Tests;
using Themia.Widget.Bluetooth;
using Themia.Widget.DeviceBatteries;
using Themia.Widget.Drives;
using Themia.Widget.Email;
using Themia.Widget.Folder;
using Themia.Widget.Notes;
using Themia.Widget.Notifications;
using Themia.Widget.Rss;
using Themia.Widget.Stock;
using Themia.Widget.Tasks;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-22485] [S-22488] Every kind with a phrase in its title bar, and the least a narrow bar says of it.</summary>
public sealed class HeadPhraseKindsTests
{
    private static readonly Locale[] Languages = [Locale.En, Locale.De];

    [Fact]
    public void S22485_a_kind_says_what_its_phrases_figure_is_or_has_none()
    {
        // A kind with a new phrase stands here: its phrase opens with its count, or it is said whole unless the kind names another figure.
        Assert.Equal(["Bluetooth", "DeviceBatteries", "Email", "Notifications", "Rss", "Tasks"], Saying("Head.CountPhrase("));
        Assert.Equal(["Calendar", "Drives", "Folder", "Meetings", "Notes", "Stock", "TopProcesses"], Saying("Head.Phrase = "));
    }

    [Fact]
    public void S22485_what_a_phrase_counts_is_the_number_it_opens_with_in_every_language()
    {
        foreach (var locale in Languages)
        {
            var count = LocaleFormat.Integer(locale, 1204);
            string[] phrases =
            [
                BluetoothStr.Bluetooth_Head_Low.Format(locale, ("count", count)),
                BluetoothStr.Bluetooth_Head_Connected.Format(locale, ("count", count)),
                BluetoothStr.Bluetooth_Head_ConnectedOf.Format(locale, ("count", count), ("total", "9")),
                DeviceBatteriesStr.DeviceBatteries_Head_Low.Format(locale, ("count", count)),
                DrivesStr.Drives_Head_AlmostFull.Plural(locale, 1204),
                EmailStr.Email_Head_Unread.Plural(locale, 1204),
                NotificationsStr.Notifications_Head_New.Plural(locale, 1204),
                RssStr.Rss_Phrase_Today.Format(locale, ("count", count)),
                TasksStr.Tasks_Phrase_Late.Format(locale, ("count", count)),
                TasksStr.Tasks_Phrase_Today.Format(locale, ("count", count)),
                TasksStr.Tasks_Phrase_Open.Format(locale, ("count", count)),
                Strings.Format(locale, Str.Schedule_Left, ("count", count)),
            ];
            Assert.All(phrases, p =>
            {
                Assert.StartsWith(count, p, StringComparison.Ordinal);
                Assert.Equal(count, HeadPhrase.Count(ItemFact.Of(p))?.Text);
            });

            // A search that stopped at its bound says so in its least word too.
            var found = FolderStr.FileQuery_InFolder.Format(locale, ("files", count + "+"), ("folder", "2026"));
            Assert.Equal(count + "+", HeadPhrase.Count(ItemFact.Of(found))?.Text);
        }
    }

    [Fact]
    public void S22488_a_day_a_time_or_an_age_is_said_whole_or_not_at_all()
    {
        foreach (var locale in Languages)
        {
            string[] phrases =
            [
                StockStr.Stocks_Rate_Of.Format(locale, ("date", "Dec 23")),
                StockStr.Stocks_State_Opens.Format(locale, ("time", "15:30")),
                LocaleFormat.Relative(locale, TimeSpan.FromMinutes(-38)),
                NotesStr.Notes_Edited.Format(locale, ("when", LocaleFormat.Relative(locale, TimeSpan.FromHours(-3)))),
            ];
            Assert.All(phrases, p =>
            {
                var (words, figured) = HeadPhrase.Wordings(ItemFact.Of(p));
                Assert.Equal((p, false), (Assert.Single(words).Text, figured));
            });
        }
    }

    /// <summary>What a headed kind's view hands its rolled-up bar goes through: the bar itself, or the frame of the meters or of the timers.</summary>
    private static readonly string[] Overviews = [".Overview(", "MeterFrame", "TimeFrameView"];

    [Fact]
    public void S22493_a_new_kind_with_a_title_bar_says_something_rolled_up()
    {
        // These say their name alone rolled up; a new kind does not join them.
        string[] named = ["AirQuality", "HabitHistory", "HabitTracker", "Moon", "RainNextHour", "Scratchpad", "ScreenTime", "Sun", "VideoStream", "WeatherNow"];
        var silent = Saying("IHeaded").Except(Overviews.SelectMany(Saying)).ToList();
        Assert.Empty(silent.Except(named));
    }

    [Fact]
    public void S22493_every_kinds_rolled_up_bar_says_its_figure_at_every_width()
    {
        const double Chevron = 24;
        var kinds = ModuleCatalog.Widgets.Where(w => w.CreateDefault() is IHeaded).ToList();
        Assert.True(kinds.Count > 40, $"{kinds.Count} kinds");
        foreach (var locale in Languages)
        {
            foreach (var kind in kinds)
            {
                // An icon or a glyph and a digit, "12 ms", "1h 24m", "3.4 MB/s".
                var title = kind.Label.Text(locale);
                var least = Math.Min(Strong(title), Strong(HeadForms.Letters(title)) * 9 / 14);
                foreach (var overview in new double[] { 28, 40, 52, 64 })
                {
                    HeadSaid? before = null;
                    for (var width = 60; width <= 400; width++)
                    {
                        var room = width - (2 * HeadLayout.Side);
                        var said = HeadForms.Up(room, Strong(title), 0, 0, 0, Chevron, overview, mark: true, lead: false, least, end: 8);
                        var at = $"{kind.Id.Value} {locale} {width} wide beside {overview}: ";
                        Assert.True(said.Line.Overview, at + "no figure");
                        // The layout's own tolerance, as every fit of the bar is judged.
                        Assert.Equal(room + LayoutMath.Tolerance >= overview - 8 + least, said.Line.Title);
                        Assert.True(said.Line.Type >= 14 || said.Line.Title, at + "smaller type for no title");
                        if (before is { } less)
                        {
                            Assert.True((said.Line.Title || !less.Line.Title) && (said.Line.Chevron || !less.Line.Chevron) && (said.Line.Type >= less.Line.Type || !less.Line.Title), at + "less than one narrower");
                        }

                        before = said;
                    }

                    Assert.True(Strong(title) + overview + Chevron > 400 - (2 * HeadLayout.Side) || before is { Line: { Title: true, Type: >= 14, Chevron: true } }, $"{kind.Id.Value}: not whole at 400");
                }
            }
        }
    }

    [Fact]
    public void S22494_rolled_up_a_timer_says_what_follows_its_title_only_beside_all_of_the_rest()
    {
        // "Focus", "2 of 4", "24m 30s", as the frame shares them out rolled up.
        var (name, aside, time) = (Strong("Focus"), 42.0, HeadLayout.PartGap + 8 + Strong("24m 30s"));
        var stood = false;
        for (var card = 60; card <= 400; card++)
        {
            var stands = TimeFrameLayout.BarAside(TimeFrameLayout.BarRoom(card, apart: false, chevron: true), name, aside, time);
            Assert.True(stands || !stood, $"{card}: gone again");
            stood = stands;
            var said = HeadForms.Up(card - (2 * HeadLayout.Side), name + (stands ? aside : 0), 0, 0, 0, 24, time, mark: true, lead: false, name);
            Assert.True(said.Line.Overview, $"{card}: no time");
            Assert.True(!stands || said.Line is { Title: true, Type: >= 14, Chevron: true }, $"{card}: the round beside something cut");
        }

        Assert.True(stood);
        Assert.Contains("trail = Head.Head.OverviewRoom;", File.ReadAllText(RepoFiles.Source("TimeFrameView.cs")), StringComparison.Ordinal);
    }

    /// <summary>A text's width at the title's type, about: an even width a letter.</summary>
    private static double Strong(string text) => text.Length * 7.6;

    /// <summary>The modules whose views write <paramref name="call"/>, by name.</summary>
    private static List<string> Saying(string call)
        => [.. RepoFiles.WidgetModules()
            .Where(m => RepoFiles.CSharp(m).Any(f => File.ReadAllText(f).Contains(call, StringComparison.Ordinal)))
            .Select(m => Path.GetFileName(m)!.Replace("Themia.Widget.", string.Empty, StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)];
}
