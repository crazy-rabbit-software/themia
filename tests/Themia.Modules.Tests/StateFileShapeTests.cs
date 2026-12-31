using System.Runtime.CompilerServices;
using System.Text.Json;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-44] [S-19600] The state file's shape, byte for byte (Fixtures/state-shape.json): two views, one with every view property and widgets with every
/// look property set, one empty. A refactor of the model leaves the file as it was: what is read writes back the same
/// bytes, and the same state built in memory writes them too.
/// </summary>
public sealed class StateFileShapeTests
{
    private static string Fixture([CallerFilePath] string here = "")
        => Path.Combine(Path.GetDirectoryName(here)!, "Fixtures", "state-shape.json");

    /// <summary>One line ending: the serializer writes the platform's, the checkout holds LF.</summary>
    private static string Lines(string json) => json.Replace("\r\n", "\n", StringComparison.Ordinal);

    /// <summary>The state the fixture holds, built in memory with fixed ids.</summary>
    internal static AppState Built()
    {
        var clock = WidgetInstance.Create(new WidgetId("clock"), new FracRect(0.1, 0.2, 0.15, 0.1));
        clock.Id = "w-clock";
        clock.Background = FillChoice.Of("#102030", 0.5);
        clock.BackgroundImage = @"C:\walls\lake.png";
        clock.BackgroundImageOpacity = 0.4;
        clock.ItemBackground = FillChoice.Of("#405060", 0.7);
        clock.ItemTextColours = ColourPair.Of("#708090");
        clock.Scale = 1.5;
        clock.Align = ContentAlign.Center;

        var note = WidgetInstance.Create(new WidgetId("notes"), new FracRect(0.3, 0.4, 0.2, 0.25));
        note.Id = "w-note";

        var home = new ViewState
        {
            Id = "v-home",
            Name = "Home",
            Icon = "\uE80F",
            Color = "#336699",
            IconSize = DesktopIconSize.Large,
            BackgroundImage = @"C:\Pictures\Sea.jpg",
            IconLayout = DesktopIconLayout.Beside,
        };
        home.Design.MadeOn(new GridSpace(200, 100));
        home.Add(clock);
        home.Add(note);

        var work = new ViewState { Id = "v-work", Name = "Work" };

        return new AppState
        {
            Views = [home, work],
            ActiveViewId = home.Id,
            MonitorViews = { ["DISPLAY1"] = home.Id, ["DISPLAY2"] = work.Id },
            DisplaysWithoutIcons = ["DISPLAY2"],
        };
    }

    [Fact]
    public void S44_the_state_file_reads_and_writes_back_byte_for_byte()
    {
        var json = Lines(File.ReadAllText(Fixture()));
        var parsed = StateDocument.Parse(json);

        Assert.NotNull(parsed.State);
        Assert.Empty(parsed.Repairs);
        Assert.Equal(json, Lines(JsonSerializer.Serialize(parsed.State, StateJson.AppState)));
    }

    [Fact]
    public void S44_the_state_built_in_memory_writes_the_same_bytes()
    {
        Assert.Equal(Lines(File.ReadAllText(Fixture())), Lines(JsonSerializer.Serialize(Built(), StateJson.AppState)));
    }
}
