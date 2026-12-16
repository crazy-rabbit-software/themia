using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Items;

namespace Themia.Widget.Mixer;

/// <summary>
/// [S-19760] The mixer's apps as items of the bases (the session lead's design, told the owner 2026-12-09: "the Mixer is a list
/// of those items", the Volume's item, [S-19750]): each app's icon as the lead (a press mutes), its name as the title, its
/// slider part in the subtitle's place on the row item, beside the name on the thin row ([S-19740]), its level as the value.
/// The widget maps its rows to items; <see cref="ItemList"/> lays them out.
/// </summary>
public static class MixerItems
{
    /// <summary>[S-19760] An app item's parts: the lead, the title, the value and the slider; no subtitle (the slider is in its place), no bar.</summary>
    public static ItemShape Shape { get; } = new(Lead: true, Subtitle: false, End: true, Bar: false, Note: false, Reading: true, BarAt: ItemBarAt.Value, Slider: true);

    /// <summary>[S-19760] How its items are drawn: every part, the value's room held to "100 %" (WR-15: every row's slider ends at one place).</summary>
    public static ItemDraw Draw(Locale locale) => new([], Shape) { Held = TileValues.Percent(locale) };

    /// <summary>
    /// [S-19761] An app's item: the app's own icon as the lead where <paramref name="icons"/> (the glyph for an app, the bell for
    /// the system sounds, until it is read; [S-441]), the crossed-out speaker when muted; its name ("System sounds", "Unknown
    /// app"), its level ("62 %") and its slider there. Muted, the slider at 0 and the level it returns to in the disabled role;
    /// quiet (<paramref name="dimmed"/>, [S-1228]) its name in the secondary role. The tooltip says its name and what it is
    /// doing ([S-6712]'s second line, now words).
    /// </summary>
    public static Item Item(MixerRow row, bool dimmed, bool icons, Action mute, Action<double> set, Action<bool> held)
    {
        ArgumentNullException.ThrowIfNull(row);
        var name = Name(row);
        var percent = MixerRules.DisplayPercent(row);
        var level = row.Muted ? MixerRules.DisplayPercent(row with { Muted = false }) : percent;
        var lead = row.Muted
            ? new ItemLead(Glyphs.Mute)
            : new ItemLead(row.IsSystem ? Glyphs.Bell : Glyphs.Apps, Key: icons && !row.IsSystem ? row.Path : null);
        return new Item(
            row.Key,
            name,
            lead with { Press = mute, PressName = (row.Muted ? Str.Mixer_Unmute : Str.Mixer_Mute).Text() },
            End: ItemEnd.Percent(Strings.Current, level / 100.0) with { Role = row.Muted ? ColourRole.TextDisabled : ColourRole.TextPrimary },
            Tooltip: dimmed ? MixerStr.WidgetsB_Mixer_NotPlaying.Format(("name", name)) : $"{name} · {MixerFill.Detail(row)}",
            Muted: dimmed)
        {
            Slider = new ItemSlider(percent, set, Name: name) { Held = held },
        };
    }

    /// <summary>[S-441] An app's name: the system sounds', its own, or "Unknown app" where Windows gave none.</summary>
    public static string Name(MixerRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return row.IsSystem ? MixerStr.Mixer_SystemSounds.Text() : row.Name.Length > 0 ? row.Name : MixerStr.Mixer_UnknownApp.Text();
    }

    /// <summary>
    /// [S-19762] What the mixer says in place of its items (the message base, WR-44, WR-46): no device to mix (none, the chosen
    /// one not connected, Core Audio silent: a problem, <paramref name="unavailable"/> its sentence), or nothing playing.
    /// </summary>
    public static ItemListState State(string? unavailable) => unavailable is { } why
        ? new ItemListState(StatusKind.Problem, Glyphs.Mixer, why)
        : new ItemListState(StatusKind.Empty, Glyphs.Mixer, MixerStr.Mixer_Empty.Text());

    /// <summary>[S-447] No menu: no device, or a render.</summary>
    public static IReadOnlyList<ItemMenuEntry> NoMenu { get; } = [];

    /// <summary>[S-447] An app's menu: Mute or Unmute, then Reset to 100 %.</summary>
    public static IReadOnlyList<ItemMenuEntry> Menu(MixerRow row, Action mute, Action reset)
    {
        ArgumentNullException.ThrowIfNull(row);
        return
        [
            new ItemMenuEntry(row.Muted ? Glyphs.Volume3 : Glyphs.Mute, (row.Muted ? Str.Mixer_Unmute : Str.Mixer_Mute).Text(), mute),
            new ItemMenuEntry(Glyphs.Reset, Str.Mixer_Reset.Format(("percent", LocaleFormat.Percent(Strings.Current, 100))), reset),
        ];
    }
}
