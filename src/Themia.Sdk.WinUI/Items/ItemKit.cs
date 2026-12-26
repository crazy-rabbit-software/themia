using Microsoft.UI.Xaml;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Items;

/// <summary>
/// [S-16958] A kit widget drawn on the item base (owner, 2026-11-23: "notifications and upcoming meetings should get the same
/// base widget as the bluetooth and drive devices"): the kit's binding keeps its source, its screens, its state, its
/// status and its actions ([S-7061]), a state drawn inside the list's first item ([S-16959]); its items are mapped onto the base's (<see cref="Map"/>) and drawn by one
/// <see cref="ItemList"/> in the config's arrangement in place of the kit's rows. A click or Enter runs an item's primary
/// action, a right click or the Menu key shows the kit's menu of it, Delete its delete action; the end's button is the
/// widget's (<see cref="Acted"/>: Join).
/// </summary>
public sealed class ItemKit
{
    private readonly Dictionary<string, KitItem> _byId = new(StringComparer.Ordinal);
    private readonly Func<IItemList>? _config;
    private readonly Func<ItemDensity>? _density;
    private Func<KitItem, IReadOnlyList<KitAction>> _actions = static _ => [];
    private Action<KitItem, KitAction> _run = static (_, _) => { };
    private bool _detached;

    /// <param name="map">A kit item as the base's, at the draw's moment.</param>
    /// <param name="offered">The parts the kind's items have, in its own order.</param>
    /// <param name="config">The config's arrangement, parts and rows, read on every draw.</param>
    /// <param name="action">Its items end with an action's button (Join).</param>
    public ItemKit(IWidgetHost host, Func<KitItem, DateTimeOffset, Item> map, IReadOnlyList<ItemPart> offered, Func<IItemList> config, bool action = false)
    {
        Map = map ?? throw new ArgumentNullException(nameof(map));
        Offered = offered ?? throw new ArgumentNullException(nameof(offered));
        _config = config ?? throw new ArgumentNullException(nameof(config));
        Action = action;
        List = new ItemList(host);
    }

    /// <summary>A list of rows alone: its config states an item size and nothing else of the arrangement, and <paramref name="map"/> leaves out the parts it hides.</summary>
    public ItemKit(IWidgetHost host, Func<KitItem, DateTimeOffset, Item> map, Func<ItemDensity> density)
    {
        Map = map ?? throw new ArgumentNullException(nameof(map));
        Offered = [ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle, ItemPart.Note, ItemPart.End];
        _density = density ?? throw new ArgumentNullException(nameof(density));
        List = new ItemList(host);
    }

    /// <summary>The list on screen.</summary>
    public ItemList List { get; }

    /// <summary>A kit item as the base's.</summary>
    public Func<KitItem, DateTimeOffset, Item> Map { get; }

    /// <summary>The parts the kind's items have.</summary>
    public IReadOnlyList<ItemPart> Offered { get; }

    /// <summary>Its items end with an action's button.</summary>
    public bool Action { get; }

    /// <summary>[S-21600] How its items stand in a wide card: a sentence (a mail, a notification) keeps one column, so its wide form is drawn ([S-21601]).</summary>
    public ItemFlow Flow { get; init; }

    /// <summary>[S-21600] The least width of a column of its items (<see cref="ItemShape.ColumnLeast"/>).</summary>
    public double ColumnLeast { get; init; } = ItemLayout.ColumnLeast;

    /// <summary>[S-22106] A lead only where an item has one (<see cref="ItemShape.OwnLeads"/>).</summary>
    public bool OwnLeads { get; init; }

    /// <summary>[S-16948] The end's button of an item was pressed (Join); not in edit mode.</summary>
    public Action<KitItem>? Acted { get; set; }

    /// <summary>Whether an item opens or acts now (false in edit mode, in a preview).</summary>
    public Func<bool>? CanOpen
    {
        get => List.CanOpen;
        set => List.CanOpen = value;
    }

    /// <summary>The kit item an item of the list is.</summary>
    public KitItem? Of(Item item) => item is not null && _byId.TryGetValue(item.Id, out var kit) ? kit : null;

    /// <summary>[S-7061] The binding's side: its actions and their carrying out, and what only the widget knows of a row.</summary>
    internal void Wire(Func<KitItem, IReadOnlyList<KitAction>> actions, Action<KitItem, KitAction> run, Action<KitItem, FrameworkElement>? decorate, Action? redrawing, Action<KitItem?>? cursor)
    {
        _actions = actions;
        _run = run;
        List.Opened = item => RunKind(item, null);
        List.Menu = Entries;
        List.Deleted = item => RunKind(item, KitActionKind.Delete);
        List.Copied = item => Run(item, a => a.Kind is KitActionKind.CopyLink or KitActionKind.CopyText);
        List.Acted = item =>
        {
            if (Of(item) is { } kit)
            {
                Acted?.Invoke(kit);
            }
        };
        List.Redrawing = redrawing;
        if (decorate is not null)
        {
            List.Decorate = (item, view) =>
            {
                if (Of(item) is { } kit)
                {
                    decorate(kit, view);
                }
            };
        }

        if (cursor is not null)
        {
            List.CursorMoved = item => cursor(item is null ? null : Of(item));
        }
    }

    /// <summary>[S-16958] Draw <paramref name="items"/> at <paramref name="now"/> in the config's arrangement.</summary>
    internal void Show(IReadOnlyList<KitItem> items, DateTimeOffset now)
    {
        _byId.Clear();
        var mapped = new List<Item>(items.Count);
        foreach (var kit in items)
        {
            _byId[kit.Id] = kit;
            mapped.Add(Map(kit, now));
        }

        Draw(mapped);
    }

    private void Draw(IReadOnlyList<Item> items)
    {
        if (_density is { } density)
        {
            List.Arrangement = ItemDensities.Style(density());
            List.Show(items, new ItemDraw([], ItemShape.Of(Offered, []) with { Flow = Flow, ColumnLeast = ColumnLeast, OwnLeads = OwnLeads }));
            return;
        }

        var config = _config!();
        List.Show(items, config, Offered, ItemShape.Of(Offered, config.HiddenParts, action: Action) with { Flow = Flow, ColumnLeast = ColumnLeast, OwnLeads = OwnLeads });
    }

    /// <summary>Nothing drawn (the message stands in place of the list).</summary>
    internal void Clear()
    {
        _byId.Clear();
        Draw([]);
    }

    internal void Detach() => _detached = true;

    /// <summary>Run the item's action of <paramref name="kind"/> (null: its primary one) where it has one that can run.</summary>
    private void RunKind(Item item, KitActionKind? kind)
        => Run(item, kind is { } k ? a => a.Kind == k : null);

    /// <summary>Run the first of the item's actions that <paramref name="picks"/> and can run (null: its primary one).</summary>
    private void Run(Item item, Func<KitAction, bool>? picks)
    {
        if (_detached || Of(item) is not { } kit)
        {
            return;
        }

        var actions = _actions(kit);
        var action = picks is not null ? actions.FirstOrDefault(a => a.Runnable && picks(a)) : KitMenu.Primary(actions);
        if (action is { Runnable: true })
        {
            _run(kit, action);
        }
    }

    /// <summary>[S-7011] An item's menu: the kit's lines as the one menu builder's entries.</summary>
    private IReadOnlyList<ItemMenuEntry> Entries(Item item)
    {
        if (_detached || Of(item) is not { } kit)
        {
            return [];
        }

        return [.. KitMenu.Lines(_actions(kit)).Select(line => ItemMenu.Entry(line, () =>
        {
            if (!_detached && line.Action.Runnable)
            {
                _run(kit, line.Action);
            }
        }))];
    }
}
