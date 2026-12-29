using Themia.Core.Settings;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>The uninstall plan as it meets the Store package ([S-1070], [S-1071]).</summary>
public sealed class StorePackageUninstallTests
{
    private const string Roaming = @"C:\Users\someone\AppData\Roaming";
    private const string Local = @"C:\Users\someone\AppData\Local";

    [Fact]
    public void S1070_packaged_data_always_goes_with_the_package()
    {
        var plan = UninstallPlan.Create(packaged: true, Roaming, Local, "Themia 2", "1.0.0");

        Assert.True(plan.DataGoesWithPackage);
        Assert.Equal([$@"{Roaming}\Themia 2", $@"{Local}\Themia 2", $@"{Roaming}\Themia", $@"{Local}\Themia\sync", $@"{Local}\Themia\logs"], plan.FoldersToDelete);
    }

    [Fact]
    public void S1071_packaged_steps_clear_autostart_then_data_then_package()
        => Assert.Equal(
            [UninstallStep.OpenSurvey, UninstallStep.Close, UninstallStep.RemoveAutostart, UninstallStep.DeleteDataNow, UninstallStep.RemovePackage],
            UninstallPlan.Create(packaged: true, Roaming, Local, "Themia", "1.0.0").Steps(UninstallAnswer.DeleteData));

    [Fact]
    public void S1071_loose_steps_clear_autostart_first_and_purge_only_when_asked()
    {
        var plan = UninstallPlan.Create(packaged: false, Roaming, Local, "Themia", "1.0.0");

        Assert.False(plan.DataGoesWithPackage);
        Assert.Equal(
            [UninstallStep.OpenSurvey, UninstallStep.Close, UninstallStep.RemoveAutostart, UninstallStep.OpenInstalledApps],
            plan.Steps(UninstallAnswer.KeepData));
        Assert.Equal(
            [UninstallStep.OpenSurvey, UninstallStep.Close, UninstallStep.RemoveAutostart, UninstallStep.StartDataPurge, UninstallStep.OpenInstalledApps],
            plan.Steps(UninstallAnswer.DeleteData));
    }

    [Fact]
    public void S1071_loose_with_nothing_safe_to_delete_starts_no_purge()
    {
        // A missing profile root yields no folders: then there is nothing for the helper to do.
        var plan = UninstallPlan.Create(packaged: false, null, null, "Themia", "1.0.0");
        Assert.DoesNotContain(UninstallStep.StartDataPurge, plan.Steps(UninstallAnswer.DeleteData));
    }
}
