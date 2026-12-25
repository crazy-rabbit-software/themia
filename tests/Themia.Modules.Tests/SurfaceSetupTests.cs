using Themia.App.Widgets;
using Themia.Tests;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-22211] A view's way to its widget's own settings. The card is a WinUI control of the app, which no test builds: its side is read from its source.</summary>
public sealed class SurfaceSetupTests
{
    private sealed class Bare : IWidgetSurface
    {
        public int Calls { get; private set; }

        public void RequestSave() => Calls++;

        public void RequestTextInput(bool wanted) => Calls++;

        public void RequestRefresh() => Calls++;

        public void SetHidden(bool hidden) => Calls++;
    }

    [Fact]
    public void S22211_a_surface_without_a_desktop_does_nothing()
    {
        var surface = new Bare();
        ((IWidgetSurface)surface).RequestSetup();
        Assert.Equal(0, surface.Calls);
    }

    [Fact]
    public void S22211_the_card_hands_it_to_its_host_as_its_set_up_button_does_and_a_previews_host_does_nothing()
    {
        var shell = RepoFiles.At("src", "Themia.App", "Shell");
        Assert.Contains("void IWidgetSurface.RequestSetup() => _host.RequestSetup(this);", File.ReadAllText(Path.Combine(shell, "WidgetCard.cs")), StringComparison.Ordinal);
        Assert.Contains("() => _host.RequestSetup(this)", File.ReadAllText(Path.Combine(shell, "WidgetCard.Setup.cs")), StringComparison.Ordinal);

        var preview = File.ReadAllText(Path.Combine(shell, "PreviewCardHost.cs"));
        var from = preview.IndexOf("public void RequestSetup(WidgetCard card)", StringComparison.Ordinal);
        Assert.True(from >= 0);
        Assert.Contains("// ignore:", preview[from..preview.IndexOf('}', from)], StringComparison.Ordinal);
    }
}
