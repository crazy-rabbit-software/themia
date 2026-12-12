using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Parts;
using Themia.Widget.Music;

namespace Themia.App.Shell.Config;

/// <summary>
/// [S-1479] [S-16501] Now playing's options, all on its page ([S-3719]): under the Style picker what its face shows, every
/// part on its own (owner, 2026-11-22: "hide almost every element separately, e. g. the pause play, next previous, artist,
/// cover, etc."), through the parts' one builder ([S-19003]): the content (the cover, where the style draws one, the title, the
/// artist, the album), the progress (the elapsed time, the bar, the length) and the controls (previous, play or pause, next); then when it hides
/// ([S-1464]). Nothing about players or accounts: it reads Windows' own media session. It has no settings page.
/// </summary>
internal static class MusicMenu
{
    public static void Lines(WidgetMenuLines menu, MusicConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);

        // [S-19003] Its parts, a card per group: the track (the cover where the style draws one), the progress, the controls.
        PartLines.Add<MusicPart, MusicParts>(menu, config);

        // [S-1464] When it shows at all. Edit mode always shows a hidden widget, so it can still be found and changed.
        menu.Lines.Add(WidgetMenuLines.Shared(SharedSettings.HideWhenIdle, menu.Choice(Glyphs.Hide, MusicStr.Music_HideWhenIdle_Label.Text(),
            [
                (MusicHideWhenIdle.Never, MusicStr.Music_HideWhenIdle_Never.Text()),
                (MusicHideWhenIdle.NoSession, MusicStr.WidgetsB_Settings_Music_HideWhenIdle_NoSession.Text()),
                (MusicHideWhenIdle.NotPlaying, MusicStr.WidgetsB_Settings_Music_HideWhenIdle_NotPlaying.Text()),
            ],
            config.HideWhenIdle, value => config.HideWhenIdle = value)));
    }
}
