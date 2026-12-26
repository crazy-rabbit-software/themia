#if DEBUG
using Microsoft.UI.Xaml.Controls;
using Themia.Core.Model;
using Themia.Core.Motion;
using Themia.Core.Settings;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-20350] [S-20353] The Appearance page where one setting decides others (<c>page-&lt;theme&gt;-appearance-decides-*.png</c>):
/// glass and solid, no border, the blur off, an opaque background, vibrant items on a colour, no intro style, Windows' animations off.
/// </summary>
internal static partial class EditBarRender
{
    private static async Task DecidingShots(Grid screen, string outDir, string theme)
    {
        const string a = SettingsMenu.Keys.Appearance;
        static void Glass(DesignState d) => DesignPresets.Apply(d, DesignPresetId.LiquidGlass);
        static void Vibrant(DesignState d)
        {
            d.Tokens.InnerSurface = InnerSurface.Vibrant;
            d.ItemBackground = FillChoice.Of("#2D6A4F", 1);
        }

        (string Name, string Key, bool Animations, Action<DesignState> Shape)[] cases =
        [
            ("glass", a + "/cards/glass/dividerOpacity", true, Glass),
            ("glass-blur-off", a + "/cards/edge/shadowStrength", true, d => { Glass(d); d.BlurBehind = false; }),
            ("no-border", a + "/cards/border", true, d => (d.Material, d.BorderStyle) = (CardMaterial.Solid, WidgetBorderStyle.None)),
            ("opaque", a + "/theme/blur", true, d => d.Background = FillChoice.Of("#204060", 1)),
            ("blur-off", a + "/theme/blur", true, d => d.BlurBehind = false),
            ("vibrant-items", a + "/surfaces/innerSurface", true, Vibrant),
            ("motion-none", SettingsMenu.Keys.Motion + "/unlock/style", true, d => d.IntroAnimation = IntroAnimation.None),
            ("animations-off", SettingsMenu.Keys.Motion + "/smoothGraphs", true, d => d.Animations = false),
            ("motion-off", SettingsMenu.Keys.Motion + "/smoothGraphs", false, _ => { }),
        ];
        foreach (var (name, key, animations, shape) in cases)
        {
            var host = new RenderSettingsHost { AnimationsEnabled = animations };
            shape(host.State.Design);
            await SettingsShot(screen, outDir, theme, "appearance-decides-" + name, host, key).ConfigureAwait(true);
        }
    }
}
#endif
