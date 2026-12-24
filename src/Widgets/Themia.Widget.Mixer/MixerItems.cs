using Themia.App.Services;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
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
/// the lead, its name as the title, its slider part in the subtitle's place on the row item, beside the name on the thin row
/// ([S-19740]), and its mute as the item's one control at its end (<see cref="ItemControls"/>, the timers' icon button); no
/// number. The widget maps its rows to items; <see cref="ItemList"/> lays them out.
/// </summary>
public static class MixerItems
{
    /// <summary>[S-19760] An app item's parts: the lead, the title, the slider and the mute; the word for its state as the end; no value ([S-2771]), no bar.</summary>
    public static ItemShape Shape { get; } = new(Lead: true, Subtitle: false, End: true, Bar: false, Note: false, Slider: true, Controls: 1) { ColumnLeast = ItemRows.StateFrom, Flow = ItemFlow.Down };

    /// <summary>
    /// [S-19760] How its items are drawn: every part, without a lead where no app shown has a picture (<paramref name="led"/>, [S-21021]: a column
    /// of one glyph tells nothing). They run down the columns while all of them stand in the card; where some are a scroll away they run
    /// across (<paramref name="flow"/>, <see cref="Flow"/>), so the first of the order are the ones in sight.
    /// </summary>
    public static ItemDraw Draw(bool led, ItemFlow flow) => new([], Shape with { Lead = led, Flow = flow });

    /// <summary>[S-21021] How <paramref name="apps"/> items run in a list this large: down its columns, or across where they do not all stand whole.</summary>
    public static ItemFlow Flow(ItemStyle style, int apps, double width, double height, WidgetGround ground)
        => ItemLayout.Lay(style, apps, width, height, ground, Shape, ItemCells.Base, ItemGrid.Default()).LastFirst == 0 ? ItemFlow.Down : ItemFlow.Across;

    /// <summary>
    /// [S-21021] The title of an app in a row <paramref name="width"/> wide: its name, without the publisher's leading word where the whole
    /// does not stand in the name's room (so "Microsoft Edge" and "Microsoft Teams" are never cut to the same letters): the column of names
    /// before the slider, on a narrow row the line over the bar ([S-21618]),
    /// on a <paramref name="regular"/> one the line over the slider, up to the word it <paramref name="says"/> (none: null).
    /// </summary>
    public static string Title(string name, double width, bool led, TextWidth wide, bool regular = false, string? says = null)
    {
        ArgumentNullException.ThrowIfNull(wide);
        var slides = !regular && width >= ItemRows.SliderFrom;
        var room = slides ? Math.Floor(width * ItemRows.NameShare)
            : width - (2 * FamilySpace.Inset) - (led ? (regular ? FamilyShape.IconLarge : FamilyShape.Icon) + FamilySpace.GlyphGap : 0) - FamilyShape.SmallButton - FamilySpace.ColumnGap
                - (regular && says is not null ? wide(says, FamilyType.Caption) + FamilySpace.ColumnGap : 0);
        return wide(name, regular || slides ? FamilyType.Body : FamilyType.Caption) <= room ? name : PlayingApps.Short(name);
    }

    /// <summary>
    /// [S-19761] An app's item: the app's own icon as the lead where <paramref name="led"/> (none in a list with no picture at all, [S-21021]; the glyph for an app, the bell for
    /// the system sounds, until it is read; [S-441]), never replaced and never a button; its name ("System sounds", "Unknown
    /// app"); its slider; its mute, an icon button whose glyph is the level's band, crossed out while muted ([S-2771]), the
    /// slider quiet at the level it goes back to ([S-21021]); one at 0 % plays and is drawn as muted. Quiet (<paramref name="dimmed"/>, [S-1228]) or not heard (muted, [S-21021]) its name in the secondary role. <paramref name="says"/> whether it says what it is doing, one word at its end. The tooltip says its name
    /// and what it is doing ([S-1624]).
    /// </summary>
    public static Item Item(MixerRow row, bool dimmed, bool led, bool says, Action mute, Action<double> set, Action<bool> held)
    {
        ArgumentNullException.ThrowIfNull(row);
        var name = Name(row);
        var silenced = row.Muted || MixerRules.DisplayPercent(row) <= 0;
        return new Item(
            row.Key,
            name,
            led ? new ItemLead(row.IsSystem ? Glyphs.Bell : Glyphs.Apps, Key: row.IsSystem ? null : row.Path) : null,
            End: says ? ItemEnd.Text(Word(row)) : null,
            Tooltip: dimmed ? MixerStr.WidgetsB_Mixer_NotPlaying.Format(("name", name)) : $"{name} · {MixerFill.Detail(row)}",
            Muted: dimmed || silenced || !(row.IsSystem || PlayingApps.IsHeard(row with { Name = name })))
        {
            Slider = new ItemSlider(MixerRules.DisplayPercent(row with { Muted = false }), set, Name: name) { Held = held, Role = silenced ? ColourRole.TextTertiary : ColourRole.Accent },
            Lines = new ItemLines { Lead = led ? ItemLeadKind.Picture : ItemLeadKind.None, KeepsLead = true },
            Controls = [new ItemControl(AudioLook.OutputGlyph(row.Level, row.Muted), (row.Muted ? Str.Mixer_Unmute : Str.Mixer_Mute).Text(), mute) { Quiet = true }],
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

    /// <summary>[S-21021] What an app is doing, one word: Playing, Silent or Muted.</summary>
    private static string Word(MixerRow row)
        => (row.Muted ? Str.WidgetsB_Mixer_Detail_Muted : row.Active ? Str.WidgetsB_Mixer_Detail_Playing : Str.WidgetsB_Mixer_Detail_Silent).Text();

    /// <summary>
    /// [S-21021] Whether an item <paramref name="width"/> wide says its word: a Regular one under 260 wide only where it is not simply playing, its
    /// name needs the room. On a Compact row the item itself leaves it out where it has no column for it ([S-21618]).
    /// </summary>
    public static bool Says(MixerRow row, bool regular, double width)
    {
        ArgumentNullException.ThrowIfNull(row);
        return !regular || width >= CardForms.Of(260) || row.Muted || !row.Active;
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
            new ItemMenuEntry(row.Muted ? Glyphs.Volume3 : Glyphs.Mute, (row.Muted ? Str.Mixer_Unmute : Str.Mixer_Mute).Text(), mute),
            new ItemMenuEntry(Glyphs.Reset, Str.Mixer_Reset.Format(("percent", LocaleFormat.Percent(Strings.Current, 100))), reset),
        ];
    }
}
