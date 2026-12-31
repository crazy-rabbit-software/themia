using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Widget.Bluetooth;
using Themia.Widget.Contacts;
using Themia.Widget.DeviceBatteries;
using Themia.Widget.Drives;
using Themia.Widget.Email;
using Themia.Widget.Folder;
using Themia.Widget.NetworkAdapters;
using Themia.Widget.TopProcesses;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-24470] (owner, 2026-12-26: "for the same widths it should not change the amount or size of the columns based on the contents") The columns of every
/// kind's table are planned from its fields, the card's width and the type (<see cref="ItemTable.Columns"/> takes no item), so each field says how wide it is by itself.
/// </summary>
public sealed class TableColumnsTests
{
    private const double Mb = 1024 * 1024;

    private static readonly ItemPart[] Parts = [ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle, ItemPart.Note, ItemPart.Bar, ItemPart.End];

    /// <summary>Every kind whose items stand in a table of the item base, with the fields it hands on in each of its settings.</summary>
    private static readonly Dictionary<string, Func<Locale, IReadOnlyList<ItemField>[]>> Tables = new()
    {
        ["bluetooth"] = l => [BluetoothItems.Fields(new BluetoothShows(true, true, true), l), BluetoothItems.Fields(new BluetoothShows(true, false, false), l)],
        ["contacts"] = l => [ContactItems.Fields(l)],
        ["deviceBatteries"] = l => [DeviceBatteriesItems.Fields(l)],
        ["drives"] = l => [DriveRows.Fields(l), DriveRows.Fields(l, counted: false)],
        ["email"] = l => [MailSpec.Fields(l, merged: true), MailSpec.Fields(l, merged: false, preview: false)],
        ["networkAdapters"] = l => [AdapterRows.Fields(l)],
        ["topProcesses"] = l => [TopProcessesRules.Fields(l, ProcessSort.Cpu), TopProcessesRules.Fields(l, ProcessSort.Memory, grouped: false)],
    };

    /// <summary>These tables have columns of their own: the files' (<see cref="FolderColumns"/>) and the forecast's days (its <c>ForecastWidths</c>), each with its own test.</summary>
    private static readonly string[] Own = ["apps", "fileQuery", "folder", "recentFiles", "weatherForecast"];

    [Fact]
    public void S24470_every_kind_with_a_table_is_listed_here()
        => Assert.Equal(
            Tables.Keys.Concat(Own).Order(StringComparer.Ordinal),
            WidgetStyles.StyledKinds.Where(k => WidgetStyles.For(k).Any(s => s.Name is "table" or "details")).Select(k => k.Value).Order(StringComparer.Ordinal));

    [Fact]
    public void S24470_every_column_but_the_name_says_how_wide_it_is_and_a_wider_table_keeps_it()
    {
        foreach (var locale in Enum.GetValues<Locale>())
        {
            foreach (var (kind, of) in Tables)
            {
                foreach (var fields in of(locale))
                {
                    Assert.All(fields.Where(f => !ItemTable.IsName(f)), f => Check.True(f.Hold.Length > 0 || f.Least > 0 || f.Others.Count > 0, $"{kind} {locale}: {f.Part} {f.Cell} says no width"));
                    IReadOnlyList<ItemColumn> before = [];
                    for (var width = 100; width <= 1200; width += 10)
                    {
                        var columns = ItemTable.Columns(fields, Parts, width - 24, ListWalk.Measure, p => p.ToString(), lead: true);
                        Check.True(before.All(b => columns.Any(c => (c.Part, c.Cell) == (b.Part, b.Cell))), $"{kind} {locale} {width}: a column left");
                        before = columns;
                    }

                    Check.True(fields.All(f => before.Any(c => (c.Part, c.Cell) == (f.Part, f.Cell))), $"{kind} {locale}: a column never comes");
                }
            }
        }
    }

    /// <summary>A figure is as wide as its column at most, whatever it is: none is cut, and none would have asked for more.</summary>
    [Fact]
    public void S24470_the_widest_figures_fit_the_width_their_column_says()
    {
        double[] amounts = [0, 1, 999, 1000, 1023, 1024, 9.94 * 1024, 999 * 1024, 1000 * 1024, 1023.4 * 1024, 8.8 * Mb, 88.8 * Mb, 888 * Mb, 999.9 * Mb, 1023 * Mb, 88.8 * 1024 * Mb, 999 * 1024 * Mb, 1023 * 1024 * Mb, 8.8 * Mb * Mb, 88.8 * Mb * Mb];
        foreach (var locale in Enum.GetValues<Locale>())
        {
            void Fits(string what, ItemField field, params IEnumerable<string> said)
            {
                var step = field is { Part: ItemPart.End, Cell: < 0 } ? FamilyType.BodyStrong : FamilyType.Caption;
                var room = ListWalk.Measure.Wide(field.Hold, step);
                Assert.All(said, s => Check.True(ListWalk.Measure.Wide(s, step) <= room, $"{what} {locale}: '{s}' is wider than '{field.Hold}'"));
            }

            string End(ItemEnd end) => ItemRows.EndFact(end)!.Drawn;
            var bytes = amounts.Select(a => Formatting.Bytes(locale, a));
            foreach (var sort in new[] { ProcessSort.Cpu, ProcessSort.Memory })
            {
                var fields = TopProcessesRules.Fields(locale, sort);
                var shares = new[] { 0, 0.0994, 0.4, 1 }.Select(c => TopProcessesRules.Cpu(locale, c));
                Fits("topProcesses end", fields[1], sort == ProcessSort.Memory ? bytes : shares);
                Fits("topProcesses other", fields[2], sort == ProcessSort.Memory ? shares : bytes);
            }

            var drives = DriveRows.Fields(locale);
            Fits("drives", drives[1], End(ItemEnd.Percent(locale, 1)));
            Fits("drives", drives[2], bytes);
            Fits("drives", drives[3], bytes);
            Fits("drives", drives[4], amounts.Select(a => MeterWords.Rate(locale, a)));
            var adapters = AdapterRows.Fields(locale);
            Fits("networkAdapters", adapters[2], amounts.Select(a => MeterWords.Rate(locale, a)));
            Fits("networkAdapters", adapters[4], new[] { 100_000_000, 866_700_000, 2_500_000_000, 10_000_000_000 }.Select(s => NetworkDetailRules.LinkSpeed(locale, s)));
            Fits("networkAdapters", adapters[5], amounts.Select(a => MeterWords.Amount(locale, a)));
            Fits("batteries", DeviceBatteriesItems.Fields(locale)[1], End(ItemEnd.Percent(locale, 1)));

            Fits("files", new ItemField(ItemPart.Note) { Hold = Widest(FileItems.Sizes(locale, true, 1000).Split('\n')) }, [.. bytes, FileItems.Items(locale, 88, 1000)!]);
        }

        static string Widest(string[] texts) => texts.MaxBy(t => ListWalk.Measure.Wide(t, FamilyType.Caption))!;
    }
}
