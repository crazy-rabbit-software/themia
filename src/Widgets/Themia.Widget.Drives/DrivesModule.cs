using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Widgets;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Devices;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Widget.Drives;

[assembly: ThemiaWidget("drives", typeof(DrivesModule))]

namespace Themia.Widget.Drives;

/// <summary>
/// [S-16650] [S-17423] A drive list, whatever it shows (the PC's drives, the USB sticks, the network drives: its config's
/// <see cref="DrivesConfig.Shows"/>): every drive of that kind as a device item ([S-16630]), the drives shown and their
/// order the user's. Offered as a widget per choice. SPEC.md beside this file.
/// </summary>
public sealed class DrivesModule : IWidgetModule
{
    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("drives"),
        ConfigType = typeof(DrivesConfig),
        CreateDefault = () => new DrivesConfig(),
        Json = DrivesJsonContext.Default,
        Keywords = DriveListKinds.Drives.Keywords,
        Label = DriveListKinds.Drives.Label,
        Description = DriveListKinds.Drives.Description,
        Glyph = DriveListKinds.Drives.Glyph,
        Sizing = c => Sizing((DrivesConfig)c),
        TransparentSizing = c => Sizing((DrivesConfig)c, WidgetGround.Transparent),
        Traits = WidgetTraits.HasItems,
        // A row of icons, a grid and a compact list have no bar.
        Colours = static c => c is DrivesConfig { Style: ItemStyle.RowList or ItemStyle.Grid } or DrivesConfig { Style: ItemStyle.List, Density: ItemDensity.Compact } ? [new(ColourRole.Critical, Str.Facts_Level_NearlyFull.Local())] : [CommonSlots.Graph, new(ColourRole.Critical, Str.Facts_Level_NearlyFull.Local())],
        Links = LinkUse.Of([LinkTopicId.HoveredDrive], [LinkTopicId.HoveredDrive]),
        Add = new(AddFolderId.Devices, 2, DriveListKinds.Drives.Rank),
        Presets = DriveListKinds.Presets,
        Merges = DriveListKinds.Merges,
    };

    /// <summary>[S-20411] The drives under the head.</summary>
    private static WidgetSizing Sizing(DrivesConfig config, WidgetGround ground = WidgetGround.Card)
        => HeadForms.Listed(HeadLayout.Over(DeviceItems.Sizing(config, config.Cells(), ground), config.Head));

    /// <summary>
    /// [S-16655] [S-17423] Its options, all on its page ([S-3719]): what it lists (another choice starts with none hidden,
    /// in letter order), the drives shown and their order; on the Layout tab the kind of list and every list's lines
    /// under it ([S-19927]).
    /// </summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config) => Lines(menu, (DrivesConfig)config, DriveList.Now());

    /// <param name="drives">Every drive Windows has (the host's walk, <c>DriveList.Now()</c>).</param>
    internal static void Lines(WidgetMenuLines menu, DrivesConfig list, IReadOnlyList<DriveEntry> drives)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(list);
        var locale = Strings.Current;
        var kind = DriveListKinds.Of(list.Shows);
        (DrivesShows, string)[] shows = [.. DriveListKinds.All.Select(k => (k.Shows, k.Label.Text()))];
        menu.Lines.Add(menu.Choice(kind.Glyph, DrivesStr.Drives_Shows.Text(), shows, list.Shows, value =>
        {
            list.Shows = value;
            list.Hidden = [];
            list.Order = [];
        }, glyphs: shown => DriveListKinds.Of(shown).Glyph));
        menu.Lines.Add(ItemMenuLines.Checklist(menu, list, [.. DriveRows.FullestFirst(DrivesRules.OfKind(drives, kind)).Select(d => new ItemChoice(d.Root, DriveRules.Title(locale, d), DriveRules.Glyph(d)))]));

        // [S-19927] The Layout tab: every list's.
        ListLayoutLines.Add(menu, list, DriveRows.Parts, ItemMenuLines.DevicePartName);
    }

    public FrameworkElement CreateView(IWidgetHost host) => new DrivesView(host);
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(DrivesConfig))]
internal sealed partial class DrivesJsonContext : JsonSerializerContext;
