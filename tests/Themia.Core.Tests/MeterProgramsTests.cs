using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21966] What the programs that use a thing are called.</summary>
public sealed class MeterProgramsTests
{
    [Fact]
    public void S21966_a_program_is_called_what_it_calls_itself_and_windows_own_what_they_do()
    {
        Assert.Equal(("Blender", null), MeterPrograms.Names(Locale.En, "blender.exe", "Blender", 1));
        Assert.Equal(("tool", null), MeterPrograms.Names(Locale.En, "tool.exe", "Microsoft® Windows® Operating System", 1));
        Assert.Equal(("Desktop Window Manager", "Desktop"), MeterPrograms.Names(Locale.En, "dwm.exe", null, 1));
        Assert.Equal(("Windows services (12)", "Services (12)"), MeterPrograms.Names(Locale.En, "svchost.exe", null, 12));
    }
}
