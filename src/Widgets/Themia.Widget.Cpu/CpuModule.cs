using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.App.Widgets.Meters;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Readings;
using Themia.Widget.Cpu;

[assembly: ThemiaWidget("cpu", typeof(CpuModule))]

namespace Themia.Widget.Cpu;

/// <summary>[S-1140] Processor load across all cores, on the meters' card ([S-20950]). SPEC.md beside this file.</summary>
public sealed class CpuModule : IWidgetModule
{
    /// <summary>[S-2010] A click on the card opens Task Manager.</summary>
    internal static CardOpen? Opens => CardOpen.TaskManager;

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("cpu"),
        ConfigType = typeof(CpuConfig),
        CreateDefault = () => new CpuConfig(),
        Json = CpuJsonContext.Default,
        Keywords = ["processor", "load", "usage", "performance", "task manager", "system monitor"],
        Label = CpuStr.WidgetsA_Catalog_Cpu_Label.Local(),
        Description = CpuStr.WidgetsA_Catalog_Cpu_Description.Local(),
        Glyph = Glyphs.Cpu,
        Sizing = c => Sizing((CpuConfig)c),
        Traits = WidgetTraits.None,
        Colours = static c => CommonSlots.Meter(c, CommonSlots.Load),
        Links = LinkUse.Of([], [LinkTopicId.HoveredInstant]),
        Add = new(AddFolderId.System, 0, 0, Popular: 8),
        Merges = CpuMerges.All,
    };

    /// <summary>[S-20959] The meters' one design at every size, under its title bar.</summary>
    internal static WidgetSizing Sizing(CpuConfig config) => HeadLayout.Over(MeterLayout.NaturalIn(config), config.Head);

    /// <summary>[S-22610] Whether its graph is of the processors; else the span ([S-20965]) its graph, its peak and its average are of.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        var cpu = (CpuConfig)config;
        if (cpu.Style == MeterStyle.Bars)
        {
            menu.Lines.Add(menu.Toggle(Glyphs.Cpu, CpuStr.Cpu_Processors.Text(), cpu.Processors, on => cpu.Processors = on));
        }

        MeterMenuLines.Add(menu, cpu);
    }

    public FrameworkElement CreateView(IWidgetHost host) => new MeterCard(host, new CpuMeter());
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(CpuConfig))]
internal sealed partial class CpuJsonContext : JsonSerializerContext;
