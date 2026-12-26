using Themia.App.Services;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Items;

namespace Themia.Widget.Mixer;

/// <summary>
/// [S-19760] The mixer's apps as items of the bases (the session lead's design, told the owner 2026-12-09: "the Mixer is a list
/// of those items", the Volume's item, [S-19750]), drawn as the mixer always was ([S-2771], a user decision): each app's icon as
/// the lead, its slider ([S-21618]) and its mute as the item's one control at its end (<see cref="ItemControls"/>, the timers' icon button); no
/// number. The widget maps its rows to items; <see cref="ItemList"/> lays them out.
/// </summary>
public static class MixerItems
{
    /// <summary>[S-19760] An app item's parts: the lead, the slider and the mute; no name ([S-24420]), no value ([S-2771]), no word for its state ([S-22841]).</summary>
    public static ItemShape Shape { get; } = new(Lead: true, Subtitle: false, End: false, Bar: false, Note: false, Slider: true, Controls: 1) { Flow = ItemFlow.Down, OwnLeads = true };

    /// <summary>
    /// [S-19760] How its items are drawn: they run down the columns while all of them stand in the card; where some are a scroll away they run
    /// across (<paramref name="flow"/>, <see cref="Flow"/>), so the first of the order are the ones in sight.
    /// </summary>
    public static ItemDraw Draw(ItemFlow flow) => new([], Shape with { Flow = flow });

    /// <summary>[S-21021] How <paramref name="apps"/> items run in a list this large: down its columns, or across where they do not all stand whole.</summary>
    public static ItemFlow Flow(ItemStyle style, int apps, double width, double height, WidgetGround ground)
        => ItemLayout.Lay(style, apps, width, height, ground, Shape, ItemCells.Base, ItemGrid.Default()).LastFirst == 0 ? ItemFlow.Down : ItemFlow.Across;

    /// <summary>
    /// [S-19761] [S-24420] An app's item: the app's own icon as the lead (the glyph for an app, the bell for the system sounds, until it is read or
    /// where there is none; [S-441]), never replaced and never a button; its slider; its mute, an icon button whose glyph is the level's band, crossed
    /// out while muted ([S-2771]). The slider is in the accent while the app is heard, quiet while it is not ([S-21021]: silent, at 0 %, or muted, then at
    /// the level it goes back to). Its name ("System sounds", "Unknown app") is not drawn: the tooltip says it with what the app is doing ([S-1624]),
    /// and the slider and the mute carry it for a screen reader.
    /// </summary>
    public static Item Item(MixerRow row, Action mute, Action<double> set, Action<bool> held)
    {
        ArgumentNullException.ThrowIfNull(row);
        var name = Name(row);
        var silent = !row.Active && !row.IsSystem;
        var quiet = silent || row.Muted || MixerRules.DisplayPercent(row) <= 0;
        return new Item(
            row.Key,
            name,
            new ItemLead(row.IsSystem ? Glyphs.Bell : Glyphs.Apps, Key: row.IsSystem ? null : row.Path),
            Tooltip: silent ? MixerStr.WidgetsB_Mixer_NotPlaying.Format(("name", name)) : $"{name} · {MixerFill.Detail(row)}")
        {
            Slider = new ItemSlider(MixerRules.DisplayPercent(row with { Muted = false }), set, Name: name) { Held = held, Role = quiet ? ColourRole.TextTertiary : ColourRole.Accent },
            Lines = new ItemLines { Lead = ItemLeadKind.Picture },
            Controls = [new ItemControl(AudioLook.OutputGlyph(row.Level, row.Muted), $"{name}: {(row.Muted ? Str.Mixer_Unmute : Str.Mixer_Mute).Text()}", mute) { Quiet = true }],
        };
    }

    /// <summary>[S-19762] What the mixer says while a device has no app to list: the message base's, as with no device.</summary>
    public static ItemListState Empty()
        => new(StatusKind.Empty, MixerStr.Mixer_Empty.Text()) { Shorter = [MixerStr.Mixer_NoneShort.Text(), MixerStr.Mixer_NoSound.Text()], Nameless = true };

    /// <summary>
    /// [S-19762] What the mixer says where there is no device to list the apps of (null: there is one): the message base's, its reason a ladder of
    /// wordings; <paramref name="missing"/> the name of the chosen device, for one that is not connected.
    /// </summary>
    public static ItemListState? State(AudioStatus status, string missing)
    {
        static ItemListState Says(StatusKind kind, string sentence, MixerStr shorter)
            => new(kind, sentence) { Shorter = [shorter.Text()], Nameless = true };

        return status switch
        {
            AudioStatus.Ready => null,
            AudioStatus.NoDevice => Says(StatusKind.Empty, MixerStr.WidgetsB_Mixer_NoDevice.Text(), MixerStr.Mixer_NoOutput),
            AudioStatus.DeviceMissing => Says(StatusKind.Empty, MixerStr.WidgetsB_Mixer_DeviceMissing.Format(("device", missing)), MixerStr.Mixer_NotConnected),
            _ => Says(StatusKind.Problem, MixerStr.WidgetsB_Mixer_Unavailable.Text(), MixerStr.Mixer_NotAvailable),
        };
    }

    /// <summary>[S-20415] How many apps are heard (playing and not muted), whatever the list shows of them: an app's sessions are one, the system sounds none.</summary>
    public static int Playing(IEnumerable<AudioSessionInfo> sessions) => MixerRules.Group(sessions, grouped: true).Count(row => row is { Active: true, Muted: false, IsSystem: false });

    /// <summary>[S-441] An app's name: the system sounds', its own, or "Unknown app" where Windows gave none.</summary>
    public static string Name(MixerRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return row.IsSystem ? MixerStr.Mixer_SystemSounds.Text() : row.Name.Length > 0 ? row.Name : MixerStr.Mixer_UnknownApp.Text();
    }

    /// <summary>[S-447] No menu: no device, or a render.</summary>
    public static IReadOnlyList<ItemMenuEntry> NoMenu { get; } = [];

    /// <summary>[S-447] An app's menu: Mute or Unmute, then Reset to 100 %.</summary>
    public static IReadOnlyList<ItemMenuEntry> Menu(MixerRow row, Action mute, Action reset)
    {
        ArgumentNullException.ThrowIfNull(row);
        return
        [
            new ItemMenuEntry(row.Muted ? Glyphs.Volume3 : Glyphs.Mute, (row.Muted ? Str.Mixer_Unmute : Str.Mixer_Mute).Text(), mute, Section: MenuSection.Act),
            new ItemMenuEntry(Glyphs.Reset, Str.Mixer_Reset.Format(("percent", LocaleFormat.Percent(Strings.Current, 100))), reset, Section: MenuSection.Act),
        ];
    }
}
