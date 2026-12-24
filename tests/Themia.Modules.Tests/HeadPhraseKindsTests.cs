using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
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
        Assert.Equal(["Bluetooth", "DeviceBatteries", "Drives", "Email", "Notifications", "Rss", "Tasks"], Saying("Head.CountPhrase("));
        Assert.Equal(["Calendar", "Folder", "Meetings", "Notes", "Stock", "TopProcesses"], Saying("Head.Phrase = "));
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

    /// <summary>The modules whose views write <paramref name="call"/>, by name.</summary>
    private static List<string> Saying(string call)
        => [.. RepoFiles.WidgetModules()
            .Where(m => RepoFiles.CSharp(m).Any(f => File.ReadAllText(f).Contains(call, StringComparison.Ordinal)))
            .Select(m => Path.GetFileName(m)!.Replace("Themia.Widget.", string.Empty, StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)];
}
