using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Items;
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

    /// <summary>One for the app: every list shows the same processes, read on the same tick.</summary>
    private static readonly ProcessPathCache Paths = new(pid => ProcessPaths.ExePath((uint)pid));

    /// <summary>
    /// [S-2433] A system process Windows will not open (dwm, svchost, the antimalware service) by its image in System32, as
    /// Task Manager draws it; looked up once per name, null when there is none.
    /// </summary>
    private static readonly Dictionary<string, string?> SystemImages = new(StringComparer.OrdinalIgnoreCase);

    private readonly IWidgetHost _host;
    private readonly ItemList _list;

    /// <summary>[S-20413] The head and the items beside it; a list that ranks itself anew every read searches nothing.</summary>
    private readonly HeadFrame _frame = new();
    private readonly WatchSlot<IReadOnlyList<ProcessSample>?> _processes = new();

    /// <summary>[S-2437] The read the items on screen came from: what an item's End task ends.</summary>
    private IReadOnlyList<ProcessSample> _shown = [];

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
            PartTitle = ItemMenuLines.DevicePartName,
            Decorate = LinkItem,
            Redrawing = ForgetItems,
            CursorMoved = PointCursor,
        };
        _list.GroundsChanged += () => GroundsChanged?.Invoke();
        _frame.Head.Searchable = false;
        _frame.Titled(static () => TopProcessesStr.Details_Catalog_Processes_Label.Text());
        _frame.GroundsChanged += () => GroundsChanged?.Invoke();

        // [S-20793] The process that takes the most: a count of a list that always shows as many says nothing.
        _frame.Headline = () => _list.Items.Count > 0 ? HeadlineItem.Of(_list.Items[0]) : null;
        _frame.HeadlineLead = (lead, side) => _list.Lead?.Invoke(lead, side);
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
        Show();
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as TopProcessesConfig ?? new TopProcessesConfig();
        _frame.Show(_config.Head);
        Show();
    }

    public void ApplySize(WidgetArea area) => _list.Size(_frame.Size(area));

    public bool HandleKey(WidgetKey key) => !_frame.TakesNoKeys && _list.HandleKey(key);

    public void Detach()
    {
        _frame.Detach();
        Strings.Changed -= OnLanguage;
        _attached = false;
        _shown = [];
        _processes.Release();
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
            if (TopProcessesRules.Unavailable(locale, held: _shown.Count > 0) is { } state)
            {
                _list.ShowState(state);
            }

            return;
        }

        // Forget the processes that exited before asking about new ones: a pid is soon someone else's.
        Paths.Retain(samples.Select(s => s.Process));
        _shown = samples;
        var ranked = ProcessTable.Rank(samples, _config.SortBy, _config.GroupByName);
        var items = TopProcessesRules.Items(locale, ranked, _config.SortBy, _config.GroupByName, s => s.Image ?? Paths.PathOf(s.Process) ?? SystemImage(s.Name));
        _apps = items.ToDictionary(i => i.Item.Id, i => i.App, StringComparer.Ordinal);
        _list.Cells = _config.Cells();
        _list.Show([.. items.Select(i => i.Item)], _config, TopProcessesRules.Parts, TopProcessesRules.Shape(_config.HiddenParts), stock: _host.IsPreview);
        _frame.HeadlineChanged();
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
        return [new ItemMenuEntry(Glyphs.Stop, TopProcessesStr.Details_Processes_EndTask.Text(), () => End(name, members), Danger: true)];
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
        return holder;
    }

    private static string? SystemImage(string name)
    {
        if (SystemImages.TryGetValue(name, out var known))
        {
            return known;
        }

        string? path = null;

        // An image name is untrusted text from the kernel's list: only a bare file name is looked up.
        if (name.Length is > 0 and < 64 && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && !name.Contains('.', StringComparison.Ordinal))
        {
            var candidate = Path.Combine(Environment.SystemDirectory, name + ".exe");
            path = File.Exists(candidate) ? candidate : null;
        }

        if (SystemImages.Count > 512)
        {
            SystemImages.Clear();
        }

        SystemImages[name] = path;
        return path;
    }

    /// <summary>[S-9703] Hold <paramref name="samples"/> in place of the hub's read (null: Windows would not list them).</summary>
    internal void Hold(IReadOnlyList<ProcessSample>? samples)
    {
        _held = (true, samples);
        Show();
    }
}
