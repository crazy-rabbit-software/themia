using Themia.Core.Localization;
using Themia.Core.Settings;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-1552]..[S-1555] settings › General › Uninstall Themia's plan: the route, what it asks, the folders it may delete, the survey.</summary>
public sealed class UninstallPlanTests
{
    private const string Roaming = @"C:\Users\someone\AppData\Roaming";
    private const string Local = @"C:\Users\someone\AppData\Local";

    [Fact]
    public void S1552_route_follows_packaging()
    {
        var packaged = UninstallPlan.Create(packaged: true, Roaming, Local, "Themia", "1.2.0");
        Assert.Equal(UninstallRoute.RemovePackage, packaged.Route);
        Assert.Equal(UninstallPlan.OwnAppPage, packaged.Fallback);

        var loose = UninstallPlan.Create(packaged: false, Roaming, Local, "Themia", "1.2.0");
        Assert.Equal(UninstallRoute.OpenInstalledApps, loose.Route);
        Assert.Equal(UninstallPlan.InstalledApps, loose.Fallback);
    }

    [Fact]
    public void S20681_nothing_happens_without_an_answer_that_uninstalls()
    {
        foreach (var packaged in new[] { true, false })
        {
            var plan = UninstallPlan.Create(packaged, Roaming, Local, "Themia", "1.0.0");
            Assert.Empty(plan.Steps(UninstallAnswer.Cancel));

            // Cancel is Windows' own button and the default, so none of the plan's stands for it.
            Assert.DoesNotContain(plan.Dialog().Buttons, b => b.Answer == UninstallAnswer.Cancel);
        }
    }

    [Fact]
    public void S20681_a_loose_build_asks_whether_the_data_stays()
    {
        var dialog = UninstallPlan.Create(packaged: false, Roaming, Local, "Themia", "1.0.0").Dialog();

        Assert.Equal(("Uninstall Themia", "Uninstall Themia?"), (dialog.Title, dialog.Question));
        Assert.Equal(Str.Shell_Uninstall_InstalledApps.Text(), dialog.Detail);
        Assert.Equal(
            [new(UninstallAnswer.KeepData, "Uninstall and keep my data"), new(UninstallAnswer.DeleteData, "Uninstall and delete my data")],
            dialog.Buttons);
    }

    [Fact]
    public void S20681_a_package_says_its_data_goes_and_asks_only_whether()
    {
        var dialog = UninstallPlan.Create(packaged: true, Roaming, Local, "Themia", "1.0.0").Dialog();

        Assert.Contains("together with your widgets, settings and accounts", dialog.Detail, StringComparison.Ordinal);
        Assert.Equal([new UninstallButton(UninstallAnswer.DeleteData, "Uninstall")], dialog.Buttons);
    }

    [Fact]
    public void S20681_with_no_folder_to_delete_there_is_no_choice()
        => Assert.Equal([new UninstallButton(UninstallAnswer.KeepData, "Uninstall")], UninstallPlan.Create(packaged: false, null, null, "Themia", "1.0.0").Dialog().Buttons);

    [Fact]
    public void S1553_the_folders_are_the_two_of_the_app_and_what_a_move_may_have_left()
        => Assert.Equal([$@"{Roaming}\Themia 2", $@"{Local}\Themia 2", $@"{Roaming}\Themia", $@"{Local}\Themia\sync", $@"{Local}\Themia\logs"], UninstallPlan.Create(packaged: false, Roaming, Local, "Themia 2", "1.0.0").FoldersToDelete);

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("..")]
    [InlineData(".")]
    [InlineData(@"Themia\..")]
    [InlineData(@"..\Roaming")]
    [InlineData("Themia/x")]
    [InlineData(" Themia")]
    public void S1553_a_suspicious_folder_name_deletes_nothing(string name)
        => Assert.Empty(UninstallPlan.DataFolders(Roaming, Local, name));

    [Fact]
    public void S1553_a_missing_or_relative_root_is_skipped()
    {
        Assert.Equal([$@"{Local}\Themia"], UninstallPlan.DataFolders(null, Local, "Themia"));
        Assert.Equal([$@"{Local}\Themia"], UninstallPlan.DataFolders(@"relative\path", Local, "Themia"));
        Assert.Empty(UninstallPlan.DataFolders(string.Empty, "  ", "Themia"));

        // The same root twice is one folder.
        Assert.Single(UninstallPlan.DataFolders(Roaming, Roaming + @"\", "Themia"));
    }

    [Fact]
    public void S1554_the_survey_carries_the_version_escaped()
    {
        Assert.Equal("https://themia.app/goodbye?v=1.2.0", UninstallPlan.SurveyUrl("1.2.0").AbsoluteUri);
        Assert.Equal("https://themia.app/goodbye?v=1.0.0-beta%2B1", UninstallPlan.SurveyUrl("1.0.0-beta+1").AbsoluteUri);
        Assert.Equal("https://themia.app/goodbye?v=unknown", UninstallPlan.SurveyUrl(null).AbsoluteUri);
    }
}
