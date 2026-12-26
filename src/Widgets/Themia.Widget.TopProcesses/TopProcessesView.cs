using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Lists;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Lists;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Widget.TopProcesses;

/// <summary>
/// [S-9701] [S-2410] The busiest processes as items on the item base (<see cref="ItemList"/>) in the config's style, over the
/// hub's one process snapshot ([S-2501]), ranked and grouped as the config says (<see cref="ProcessTable.Rank"/>) and mapped by
/// <see cref="TopProcessesRules.Items"/>. [S-2433] Each item leads with its program's icon: the executable's path asked once
/// per process (shared by every list), a system process Windows will not open by its image in System32, the icon once per path
/// and size (<see cref="AppIconLead"/>). A click opens Task Manager; an item's menu has End task ([S-2437]). Transparent,
/// every process stands as a card of its own (<see cref="IWidgetGrounds"/>).
/// </summary>
internal sealed partial class TopProcessesView : Grid, IWidgetView, IWidgetSizeAware, IWidgetSurfaceAware, IWidgetKeys, IWidgetContextActions, IWidgetGrounds, IWidgetOpens
{
    private const string LogScope = "top-processes";

    private readonly IWidgetHost _host;
    private readonly ItemList _list;

    /// <summary>[S-20413] The head and the items beside it; a list that ranks itself anew every read searches nothing.</summary>
    private readonly HeadFrame _frame = new();

    /// <summary>[S-22110] What the card says too small for its title bar and items.</summary>
    private readonly ListFaceView _small = new();
    private readonly WatchSlot<IReadOnlyList<ProcessSample>?> _processes = new();

    /// <summary>[S-22183] The whole the phrase says: the processor's load, or by memory the PC's memory; the other is not held.</summary>
    private readonly WatchSlot<MeterReading> _load = new();
    private readonly WatchSlot<MemorySnapshot?> _memory = new();

    /// <summary>[S-2437] The read the items on screen came from: what an item's End task ends.</summary>
    private IReadOnlyList<ProcessSample> _shown = [];

    /// <summary>The same as listed: ranked, grouped, heaviest first.</summary>
    private IReadOnlyList<ProcessSample> _ranked = [];

    private WidgetArea _area;

    /// <summary>[S-9703] A render's state in place of the hub's read: held, and the processes (null: Windows would not list them).</summary>
    private (bool Held, IReadOnlyList<ProcessSample>? Samples) _held;

    private IWidgetSurface? _surface;
    private TopProcessesConfig _config = new();
    private bool _attached;

    public TopProcessesView(IWidgetHost host)
    {
        _host = host;
        _list = new ItemList(host)
        {
            Opened = _ => Open(),
            CanOpen = () => _surface is not { EditMode: true } && !_host.IsPreview,
            Menu = Menu,
            Lead = (lead, side) => lead.Key is { Length: > 0 } path ? AppIcon(lead, path, side) : null,
            LeadAgain = AppIconAgain,
            PartTitle = ItemMenuLines.DevicePartName,
            Decorate = LinkItem,
            Redrawing = ForgetItems,
            CursorMoved = PointCursor,
        };
        _list.GroundsChanged += () => GroundsChanged?.Invoke();
        _frame.Head.Searchable = false;
        _frame.Titled(static () => TopProcessesStr.Details_Catalog_Processes_Label.Text());

        // [S-22185] A narrow bar says "Processes" whole rather than the title in small letters.
        _frame.Head.ShortTitle = static said => said == TopProcessesStr.Details_Catalog_Processes_Label.Text() ? TopProcessesStr.Details_Processes_ColCount.Text() : null;
        _frame.GroundsChanged += () => GroundsChanged?.Invoke();

        _frame.SmallList(_small);
        _small.Show(new ListFace { Glyph = Glyphs.Program });
        _frame.Over(_list);
        Children.Add(_frame);
    }

    /// <inheritdoc />
    public event Action? GroundsChanged;

    /// <summary>[S-20054] Transparent, its items stand apart as cards of their own.</summary>
    public void ApplyGround(WidgetGround ground) => _frame.Ground = ground;

    /// <summary>[S-16653] While they stand apart, every process's box.</summary>
    public IReadOnlyList<DipRect>? Grounds => _frame.Grounds(_list.Grounds);

    /// <summary>The head's own: Rename, and Roll up or Unroll.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => _frame.Actions;

    /// <summary>[S-2017] A click beside the items opens Task Manager too.</summary>
    public CardOpen? Opens => TopProcessesModule.Opens;

    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        // [S-1881] The feed is watched here, never in the constructor, so a parked view holds nothing.
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        _attached = true;
        _config = config as TopProcessesConfig ?? new TopProcessesConfig();
        _frame.Attach(_surface);
        _frame.Show(_config.Head);
        _links.Join(_surface?.Links);
        if (_host.System is not { } hub)
        {
            // Only before the host has started: there is nothing to read from yet.
            Log.Warn(LogScope, "no system hub for the process list");
            return;
        }

        // A new sort, grouping or style is the same snapshot ranked again: shown at once.
        _processes.Hold(hub, Sources.Processes, _ => Show());
        ReadWhole();
        Show();
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as TopProcessesConfig ?? new TopProcessesConfig();
        _frame.Show(_config.Head);
        ReadWhole();
        Show();
    }

    /// <summary>[S-22183] Hold the whole the config ranks by a share of, and let go of the other.</summary>
    private void ReadWhole()
    {
        if (!_attached || _host.System is not { } hub)
        {
            return;
        }

        if (_config.SortBy == ProcessSort.Memory)
        {
            _load.Release();
            _memory.Hold(hub, Sources.Memory, _ => Say());
        }
        else
        {
            _memory.Release();
            _load.Hold(hub, Sources.Cpu, _ => Say());
        }
    }

    /// <summary>[S-22183] [S-22185] The phrase as it is now, and what the bar says rolled up.</summary>
    private void Say()
    {
        var (locale, sort) = (Strings.Current, _config.SortBy);
        double? cpu = _shown.Count > 0 && _load.HasValue ? _load.Value.Fraction : null;
        var memory = _shown.Count > 0 && _memory.HasValue ? _memory.Value : null;
        _frame.Head.Phrase = TopProcessesRules.Phrase(locale, sort, cpu, memory);
        _frame.Head.PhraseFigure = TopProcessesRules.PhraseBrief(locale, sort, cpu, memory);
        var rolled = TopProcessesRules.Rolled(locale, sort, cpu, memory);
        _frame.Head.Overview(rolled.Words, held: rolled.Held);
    }

    public void ApplySize(WidgetArea area)
    {
        _area = area;
        _list.Size(_frame.Size(area));
        SayRead();
    }

    /// <summary>[S-22184] What the card says too small for its items, by its box: the area begins one inset under the card's top edge, which the frame takes back.</summary>
    private void SayRead()
        => _small.Show(_ranked.Count > 0
            ? ProcessFace.Of(Strings.Current, _ranked, _config.SortBy, ((IItemList)_config).Arrangement, _area.Width, _area.Height - _frame.Margin.Top, _area.Bare)
            : new ListFace { Glyph = Glyphs.Program });

    public bool HandleKey(WidgetKey key) => !_frame.TakesNoKeys && _list.HandleKey(key);

    public void Detach()
    {
        _frame.Detach();
        Strings.Changed -= OnLanguage;
        _attached = false;
        _shown = [];
        _ranked = [];
        _processes.Release();
        _load.Release();
        _memory.Release();
        _links.Leave();
    }

    private void OnLanguage(Locale locale)
    {
        _frame.Relabel();
        Show();
    }

    /// <summary>
    /// [S-9702] [S-9703] The read ranked as items, once the hub has read the processes (until then the list stands as the other
    /// system lists do before their first read); Windows not listing them is the problem message, or the face of the last read.
    /// </summary>
    private void Show()
    {
        if (!_attached || (!_held.Held && !_processes.HasValue))
        {
            return;
        }

        var locale = Strings.Current;
        var samples = _held.Held ? _held.Samples : _processes.Value;
        if (samples is null)
        {
            if (TopProcessesRules.Unavailable(locale, held: _shown.Count > 0, () => _processes.Current?.Refresh()) is { } state)
            {
                // No titles over a message: there is no table.
                _ranked = [];
                _list.Fields = [];
                _list.ShowState(state);
                Say();
            }

            return;
        }

        // Forget the processes that exited before asking about new ones: a pid is soon someone else's.
        ProcessApps.Retain(samples);
        _shown = samples;
        var ranked = TopProcessesRules.Listed(ProcessTable.Rank(samples, _config.SortBy, _config.GroupByName), _config.SortBy);
        _ranked = ranked;
        var items = TopProcessesRules.Items(locale, ranked, _config.SortBy, _config.GroupByName, ((IItemList)_config).Arrangement, _config.HiddenParts, ProcessApps.PathOf);
        _apps = items.ToDictionary(i => i.Item.Id, i => i.App, StringComparer.Ordinal);
        _list.Fields = TopProcessesRules.Fields(locale, _config.SortBy, _config.GroupByName);
        _list.Cells = _config.Cells();
        _list.Show([.. items.Select(i => i.Item)], _config, TopProcessesRules.Parts, TopProcessesRules.Shape(_config.HiddenParts, ((IItemList)_config).Arrangement), stock: _host.IsPreview);
        Say();
        SayRead();
    }

    /// <summary>[S-2017] Task Manager, through the host's launcher.</summary>
    private void Open()
    {
        if (TopProcessesModule.Opens is { } open)
        {
            _host.Launcher.OpenCard(open);
        }
    }

    /// <summary>
    /// [S-2437] An item's menu: End task, for what it stands for (every process of the program when grouped). Not on Themia's
    /// own item, and not on one whose processes are gone; a render ends nothing.
    /// </summary>
    private IReadOnlyList<ItemMenuEntry> Menu(Item item)
    {
        var members = ProcessTable.Members(_shown, item.Id, _config.GroupByName);
        if (_host.IsPreview || !TopProcessesRules.Ends(members, Environment.ProcessId))
        {
            return [];
        }

        var name = _shown.First(s => members.Contains(s.Process)).Name;
        return [new ItemMenuEntry(Glyphs.Stop, TopProcessesStr.Details_Processes_EndTask.Text(), () => End(name, members), Danger: true, Section: MenuSection.Remove)];
    }

    private void End(string name, IReadOnlyList<ProcessIdentity> members)
    {
        var denied = 0;
        foreach (var process in members)
        {
            if (ProcessControl.End(process) == ProcessEndResult.Denied)
            {
                denied++;
            }
        }

        if (denied > 0)
        {
            Notices.Warning(
                TopProcessesStr.Details_Processes_EndDenied.Format(("name", name)),
                TopProcessesStr.Details_Processes_EndDeniedWhy.Text());
        }

        // The list shows the ended processes gone at once rather than at the next tick.
        _processes.Current?.Refresh();
    }

    /// <summary>
    /// [S-2433] The program's icon at the slot's side over the program glyph, the glyph standing until the icon is extracted
    /// (<see cref="AppIconLead"/>, cached by path and size).
    /// </summary>
    private Grid AppIcon(ItemLead lead, string path, double side)
    {
        var fallback = Family.Glyph(lead.Glyph, Math.Min(side, FamilyShape.IconLarge), lead.Role);
        var holder = new Grid { Width = side, Height = side };
        var icon = new AppIconLead(fallback, () => holder, () => (int)Math.Ceiling(side * Math.Max(1, holder.XamlRoot?.RasterizationScale ?? 2)));
        icon.Image.Width = side;
        icon.Image.Height = side;
        holder.Children.Add(fallback);
        holder.Children.Add(icon.Image);
        icon.Show(path);
        holder.Tag = icon;
        return holder;
    }

    /// <summary>[S-24309] Programs change places with every read: the icon standing shows the new one's file, and nothing is built.</summary>
    private static bool AppIconAgain(ItemLead lead, FrameworkElement standing)
    {
        if (lead.Key is not { Length: > 0 } path || standing.Tag is not AppIconLead icon)
        {
            return false;
        }

        icon.Show(path);
        return true;
    }

    /// <summary>[S-9703] Hold <paramref name="samples"/> in place of the hub's read (null: Windows would not list them).</summary>
    internal void Hold(IReadOnlyList<ProcessSample>? samples)
    {
        _held = (true, samples);
        Show();
    }
}
