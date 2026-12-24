using System.Reflection;
using Themia.Modules.Tests.Modules;
using Themia.Sdk.Parts;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-19008] The parts' guards (owner, WR-81: "i would like the settings to actually always have the same structure, for all
/// the configuration options"): what a face shows is a part, never a loose switch; every parts enum (a detail's too, [S-19018])
/// has its table and the table names every member, each once; details stand only beside the item base's parts.
/// </summary>
public sealed class PartsGuardTests
{
    /// <summary>
    /// Today's loose switches that are not a part, each with why. Shrink-only: a name leaves when it moves onto the
    /// contract, and none is added (a new shown piece is a part).
    /// </summary>
    private static readonly Dictionary<string, string> Loose = new(StringComparer.Ordinal)
    {
        ["CalendarAgendaConfig.ShowBirthdays"] = "a filter, which items the list holds, not a piece of the face (the birthdays read with the events)",
        ["CalendarDayConfig.ShowBirthdays"] = "a filter, which items the list holds, not a piece of the face (the birthdays read with the events)",
        ["CalendarStripConfig.ShowBirthdays"] = "a filter, which items the list holds, not a piece of the face (the birthdays read with the events)",
        ["CalendarWeekConfig.ShowBirthdays"] = "a filter, which items the list holds, not a piece of the face (the birthdays read with the events)",
        ["CalendarWidgetConfig.ShowBirthdays"] = "a filter, which items the list holds, not a piece of the face (the birthdays read with the events)",
        ["CalendarYearConfig.ShowBirthdays"] = "a filter, which items the list holds, not a piece of the face (the birthdays read with the events)",
        ["DeviceBatteriesConfig.ShowCharging"] = "a filter, which items the list holds, not a piece of the face (a charging device is left out)",
        ["FolderConfig.ShowExtensions"] = "how a name reads (report or report.docx), not a piece of the face",
        ["FolderConfig.ShowHidden"] = "a filter, which items the list holds, not a piece of the face (Windows' hidden and system items)",
        ["MeetingConfig.ShowBirthdays"] = "a filter, which items the list holds, not a piece of the face (the birthdays read with the events)",
        ["MeetingsConfig.ShowBirthdays"] = "a filter, which items the list holds, not a piece of the face (the birthdays read with the events)",
        ["MixerConfig.ShowSystemSounds"] = "a filter, which items the list holds, not a piece of the face (the system sounds' row)",
        ["FileQueryConfig.ShowExtensions"] = "how a name reads: the Folder's own setting ([S-20250])",
        ["FileQueryConfig.ShowHidden"] = "which files are found, hidden ones too: the Folder's own setting ([S-20267])",
        ["RecentFilesConfig.ShowExtensions"] = "how a name reads (report or report.docx), not a piece of the face: the Folder's own setting ([S-20250])",
        ["StockConfig.ShowExtendedHours"] = "which prices the chart reads (the pre- and after-market session's), not a piece of the face",
        ["TasksConfig.ShowCompleted"] = "a filter, which items the list holds, not a piece of the face (finished tasks)",
    };

    /// <summary>The loose names list 4 of the parts' design named besides the <c>Show*</c> ones.</summary>
    private static readonly string[] Named = ["SearchBox", "YearNumbers", "HoverControls"];

    private static IEnumerable<Type> ConfigTypes => ModuleRegistry.Widgets.Select(m => m.Descriptor.ConfigType).Distinct();

    /// <summary>[S-19010] Every set's enum: a config's parts and its details alike (both an <see cref="IPartSet{TPart}"/>).</summary>
    private static IEnumerable<Type> PartEnums => ConfigTypes
        .SelectMany(t => t.GetInterfaces())
        .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IPartSet<>))
        .Select(i => i.GetGenericArguments()[0])
        .Distinct();

    private static IEnumerable<Type> Implementing(Type config, Type open) => config.GetInterfaces()
        .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == open);

    private static Type? TableOf(Type part) => AppDomain.CurrentDomain.GetAssemblies()
        .Where(a => !a.IsDynamic)
        .SelectMany(a =>
        {
            try
            {
                return a.GetTypes();
            }
            catch (ReflectionTypeLoadException e)
            {
                return e.Types.OfType<Type>();
            }
        })
        .FirstOrDefault(t => t.GetInterfaces().Contains(typeof(IPartTable<>).MakeGenericType(part)));

    private static object? Call(Type table, string method, object part)
        => table.GetMethod(method, BindingFlags.Public | BindingFlags.Static, [part.GetType()])!.Invoke(null, [part]);

    [Fact]
    public void S19008_no_widget_config_holds_a_loose_show_switch()
    {
        var found = ConfigTypes
            .SelectMany(t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.PropertyType == typeof(bool) && p.CanWrite && (p.Name.StartsWith("Show", StringComparison.Ordinal) || Named.Contains(p.Name)))
                .Select(p => $"{t.Name}.{p.Name}"))
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToList();

        var loose = found.Where(f => !Loose.ContainsKey(f)).ToList();
        Assert.True(loose.Count == 0, "a widget config holds a loose switch for what its face shows (make it a part, [S-19000]): " + string.Join(", ", loose));

        // Shrink-only: a name that moved leaves the list.
        var gone = Loose.Keys.Where(k => !found.Contains(k)).ToList();
        Assert.True(gone.Count == 0, "the loose list names what is gone; take it off: " + string.Join(", ", gone));
        Assert.All(Loose.Values, why => Assert.False(string.IsNullOrWhiteSpace(why)));
    }

    [Fact]
    public void S19008_every_parts_enum_has_its_table()
    {
        var enums = PartEnums.ToList();
        Assert.True(enums.Count >= 15, $"only {enums.Count} parts enums found");
        var missing = enums.Where(e => TableOf(e) is null).Select(e => e.Name).ToList();
        Assert.True(missing.Count == 0, "a parts enum has no IPartTable: " + string.Join(", ", missing));
    }

    [Fact]
    public void S19008_every_table_names_and_groups_every_member_each_name_once()
    {
        foreach (var part in PartEnums)
        {
            var table = TableOf(part)!;
            var names = new List<string>();
            foreach (var member in Enum.GetValues(part))
            {
                var name = Assert.IsType<string>(Call(table, "Name", member));
                Assert.False(string.IsNullOrWhiteSpace(name), $"{table.Name} names {member} nothing");
                Assert.True(Enum.IsDefined((PartGroup)Call(table, "Group", member)!), $"{table.Name} puts {member} in no group");
                names.Add(name);
            }

            var twice = names.GroupBy(n => n, StringComparer.Ordinal).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            Assert.True(twice.Count == 0, $"{table.Name} names two parts alike: " + string.Join(", ", twice));
        }
    }

    [Fact]
    public void S19018_details_stand_only_beside_the_item_bases_parts_one_set_of_each()
    {
        foreach (var config in ConfigTypes)
        {
            var details = Implementing(config, typeof(IHasDetails<>)).ToList();
            var parts = Implementing(config, typeof(IHasParts<>)).ToList();
            Assert.True(details.Count <= 1, $"{config.Name} holds {details.Count} detail sets: one enum holds a kind's details");
            Assert.True(parts.Count <= 1, $"{config.Name} holds {parts.Count} part sets");
            if (details.Count == 1)
            {
                // A kind with its own parts makes a new piece one of them: a second set is only for the item base's kinds. A card its size
                // alone draws ([S-21671]) has no parts, its details are its one set.
                Assert.True(parts.Count == 0 || typeof(Themia.Sdk.Items.IItemParts).IsAssignableFrom(config), $"{config.Name} holds details but is not on the item base: make them its parts ([S-19011])");
                Assert.NotNull(config.GetProperty("HiddenDetails")!.GetCustomAttributes(typeof(System.Text.Json.Serialization.JsonConverterAttribute), false).SingleOrDefault());
            }
        }

        // Most cards are drawn by their size alone: these four kinds hold details, and a fifth is a choice to be made here.
        Assert.Equal(["BluetoothConfig", "BluetoothDeviceConfig", "EmailConfig", "MeetingsConfig"], ConfigTypes.Where(t => Implementing(t, typeof(IHasDetails<>)).Any()).Select(t => t.Name).Order(StringComparer.Ordinal));
    }
}
