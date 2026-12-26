using Themia.Core.Links;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Lists;
using Themia.Sdk.Items;
using Themia.Widget.Notifications;

namespace Themia.App.Widgets;

/// <summary>
/// [S-4400] [S-16970] Windows' notification list on the item base (<see cref="ItemKit"/>, [S-16958]) over the host's one feed
/// (<see cref="IWidgetHost.Notifications"/>, which follows Windows' changes), shaped by <see cref="NotificationsSpec"/>: each
/// app's icon the lead, the title, the body under it, when it came at the end. A click opens the app; Delete dismisses.
/// Access Windows has not given is the kit's state row with the one button that fixes it ([S-4403], [S-7076]); Clear all
/// is the card menu's line.
/// </summary>
internal sealed partial class NotificationsView : Grid, IWidgetView, IWidgetSizeAware, IWidgetSurfaceAware, IWidgetKeys, IWidgetContextActions, IWidgetGrounds
{
    private const string Scope = "notifications";

    /// <summary>Where Windows keeps notification access: Settings › Privacy › Notifications.</summary>
    private static readonly Uri AccessPage = new("ms-settings:privacy-notifications");

    /// <summary>"4m" goes stale on its own: once a minute is the slowest cadence that keeps it true.</summary>
    private static readonly TimeSpan Minute = TimeSpan.FromMinutes(1);

    /// <summary>[S-6913] What the view asks of the host: the notification feed and the launcher.</summary>
    private readonly IWidgetHost _widgetHost;
    private readonly KitBinding _binding;
    private readonly NotificationSource _source;

    /// <summary>[S-20436] The head (its title, the search over the notifications) and the list beside it.</summary>
    private readonly HeadFrame _frame = new();

    /// <summary>[S-22066] What a card too small for the list says.</summary>
    private readonly ListFaceView _small = new();

    /// <summary>[S-22062] The senders Windows has no icon for, as found while this view stands.</summary>
    private readonly HashSet<string> _iconless = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>[S-22062] The sample's stand-in for an app's icon, which no preview may read; null: the bell.</summary>
    private Func<string, string?> _glyphOf = static _ => null;

    /// <summary>[S-22067] The apps whose notifications the user opened, by id; the rows of the last read, by id; the list's height.</summary>
    private readonly HashSet<string> _open = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, NotificationRow> _rows = [];
    private double _height;

    private NotificationsConfig _config = new();
    private IWidgetSurface? _surface;
    private bool _attached;
    private WidgetArea _card;

    public NotificationsView(IWidgetHost host)
    {
        _widgetHost = host;
        _source = new NotificationSource(this);
        var kit = new ItemKit(host, Map, NotificationsSpec.Parts, () => _config)
        {
            CanOpen = () => !Inert,
            Flow = ItemFlow.One,
        };
        kit.List.Lead = (lead, side) => lead.Key is { Length: > 0 } app ? AppIcon(app, side) : null;
        kit.List.PartTitle = part => NotificationsSpec.PartName(part, Strings.Current);
        kit.List.GroundsChanged += () => GroundsChanged?.Invoke();
        _binding = new KitBinding(host, NotificationsSpec.Spec, kit, item => NotificationsSpec.Actions(item, _source.Of(item.Id)), Run)
        {
            Decorate = (item, row) => _lights!.Mark(row, [AppOf(item)]),
            Redrawing = () => _lights!.Clear(),
            CursorMoved = item => _lights!.Point(item is null ? null : AppOf(item)),
        };
        _lights = new LinkLights(_links, LinkTopics.HoveredApp, LinkTopics.SelectedApp);

        _frame.Head.Searched += query => _binding.Query = query;
        _frame.Head.PickFirst = () => kit.List.Point(0);
        _frame.Titled(static () => NotificationsStr.Panels_Notifications_Label.Text());
        _frame.Head.ShortTitle = static title => title == NotificationsStr.Panels_Notifications_Label.Text() ? NotificationsSpec.Short(Strings.Current) : null;
        _frame.GroundsChanged += () => GroundsChanged?.Invoke();
        _frame.BodySized = SizeList;
        _frame.Over(kit.List);
        _frame.Message(_binding.State);
        _frame.SmallFace(_small, size => !Themia.Sdk.Bases.Head.HeadForms.IsSmallList(size.Width, size.Height, _frame.ListLeast));
        _binding.Drawn += ShowSmall;
        Children.Add(_frame);

        // [S-22065] The title bar's phrase: how many there are, whatever the search finds.
        _binding.Drawn += () => _frame.Head.CountPhrase(ItemFact.Of(NotificationsSpec.Phrase(_source.Count)));

        // [S-20436] Rolled up, the head says how many there are, whatever the search finds.
        _binding.Drawn += () => _frame.Head.Overview(NotificationsModule.Glyph, _source.Count, static n => NotificationsStr.Notifications_Head_Count.Plural(n));
        _binding.Status.Place(this);
    }

    /// <inheritdoc />
    public event Action? GroundsChanged;

    /// <summary>[S-20054] Transparent, its items stand apart as cards of their own.</summary>
    public void ApplyGround(WidgetGround ground)
    {
        (_ground, _frame.Ground) = (ground, ground);
        if (_card.IsMeasured)
        {
            SizeList(_frame.Size(_card));
        }
    }

    private WidgetGround _ground = WidgetGround.Card;

    /// <summary>[S-22723] The room over the first row where no bar stands on top: two lines fill a row of 40, one in 30 and three in 60 keep their own.</summary>
    private const double TopRoom = FamilySpace.S2;

    /// <summary>[S-22066] The small card's words from the notifications in the list's order; before Windows answers, or where it does not let them be read, the glyph alone.</summary>
    private void ShowSmall()
    {
        var snapshot = _source.Snapshot;
        if (snapshot.Access != NotificationAccess.Allowed)
        {
            _small.Show(new Themia.Sdk.Lists.ListFace { Glyph = NotificationsModule.Glyph });
            if (NotificationsSpec.AsksAccess(snapshot.Access))
            {
                // [S-22068] A permission to give is set up: quiet words and the main button, which the kit's own state has no tone for.
                _binding.State.Show(_binding.State.Stated(_binding.Screen) with { Kind = StatusKind.Setup });
            }

            return;
        }

        var now = _binding.Clock();
        IReadOnlyList<Item> items = [.. NotificationsSpec.Ordered(snapshot.Items, _config.ByApp).Select(n => NotificationsSpec.Item(n, _config, now, Strings.Current, _iconless.Contains(n.AppId)))];
        var app = items.Count > 0 ? items[0].Lead?.Key : null;
        _small.Show(NotificationsSpec.Face(items, _config, Strings.Current), app is null ? null : side => AppIcon(app, side), app);

        // [S-22066] In the least cards an empty list is the count's to say; the frame shows a message in place of the small card's words, so it goes.
        if (_binding.Screen.Kind == KitScreenKind.Empty && _card.IsMeasured && NotificationsSpec.CountsNone(_card.Width, _card.Height - _frame.Margin.Top))
        {
            _binding.State.Hide();
        }
    }

    /// <summary>[S-16640] While they stand apart, every notification's box (beside the head).</summary>
    public IReadOnlyList<Themia.Core.Geometry.DipRect>? Grounds => _frame.Grounds(_binding.List.Grounds);

    /// <summary>[S-16970] A notification as its item, at the draw's moment.</summary>
    private Item Map(KitItem item, DateTimeOffset now)
        => _rows.GetValueOrDefault(item.Id) switch
        {
            { Notification: { } notification } row => NotificationsSpec.Item(notification, _config, now, Strings.Current, _iconless.Contains(notification.AppId), row.Heading),
            { Opens: { } app } row => NotificationsSpec.Opener(row, _config, _iconless.Contains(app)),
            _ => new Item(item.Id, item.Title),
        };

    private readonly WidgetLinks _links = new();
    private readonly LinkLights _lights;

    /// <summary>[S-24531] A notification belongs to the app that sent it, and an app's own row is the app.</summary>
    private LinkTie? AppOf(KitItem item)
        => _rows.GetValueOrDefault(item.Id) switch
        {
            { Notification.AppId: { } sender } => LinkTie.Of(LinkTopics.HoveredApp, Link(sender)),
            { Opens: { } app } => LinkTie.It(LinkTopics.HoveredApp, Link(app)),
            _ => null,
        };

    private static AppLink? Link(string appId) => NotificationRules.AppKey(appId) is { } key ? new AppLink(key) : null;

    /// <summary>[S-22067] The list's rows, kept for their items.</summary>
    private IReadOnlyList<KitItem> Rows(IReadOnlyList<NotificationItem> items, Locale locale)
    {
        var rows = NotificationsSpec.Rows(items, _config.ByApp, _open, _height, _binding.Query, locale);
        _rows = rows.ToDictionary(r => r.Kit.Id);
        return [.. rows.Select(r => r.Kit)];
    }

    /// <summary>[S-4402] [S-12481] The head's own, and Clear all while Windows allows reading and there is something to clear.</summary>
    public IReadOnlyList<WidgetAction> ContextActions
        => _source.Snapshot is { Access: NotificationAccess.Allowed, Items.Count: > 0 }
            ? [.. _frame.Actions, new WidgetAction(Glyphs.Clear, NotificationsStr.Panels_Notifications_ClearAll.Text(), ClearAll, MenuSection.Remove)]
            : _frame.Actions;

    public void Bind(IWidgetSurface surface) => _surface = surface;

    /// <summary>A debug render attached: its notifications (Preview/; nothing in other builds).</summary>
    partial void PreviewAttached();

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _config = config as NotificationsConfig ?? new NotificationsConfig();
        _attached = true;
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        _frame.Attach(_surface);
        _links.Join(_surface?.Links);
        _frame.Show(_config.Head);

        // [S-1251] A debug render never reads the person's notifications.
        if (_surface is not { IsPreview: true })
        {
            _source.Start(_widgetHost.Notifications);
        }
        else
        {
            PreviewAttached();
        }

        PointerEntered += OnPointerEntered;
        _binding.Attach(ticker, _source, _config, Minute);
    }

    /// <summary>[S-16970] The config's arrangement, parts and order.
    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as NotificationsConfig ?? new NotificationsConfig();
        _frame.Show(_config.Head);
        if (_attached)
        {
            _binding.Apply(_source, _config, Minute, show: false);
        }
    }

    public void ApplySize(WidgetArea area)
    {
        _card = area;

        // [S-22722] A small card's bar says how many there are, not how to find one.
        _frame.Head.Searchable = !area.IsMeasured || Themia.Sdk.Bases.Head.HeadForms.HasSearch(area.Width);
        SizeList(_frame.Size(area));
    }

    /// <summary>The list's box: by app, its height says whether each app stands with its notifications ([S-22067]).</summary>
    private void SizeList(WidgetArea area)
    {
        // [S-22723] Without the bar its first row keeps to the card's top what a row keeps to the bar.
        var over = area.IsMeasured && _ground == WidgetGround.Card && _config.Head.Place != HeadPlace.Top && _config.Density == ItemDensity.Dense ? TopRoom : 0;
        _binding.List.Margin = new Thickness(0, over, 0, 0);
        _height = Math.Max(0, area.Height - over);
        _binding.Size(area.IsMeasured ? area with { Height = _height } : area);
    }

    private void OnLanguage(Locale locale) => _frame.Relabel();

    public bool HandleKey(WidgetKey key) => !Inert && !_frame.TakesNoKeys && _binding.HandleKey(key);

    /// <summary>[S-1564] Rows to move through, and not in edit mode.</summary>
    public bool WantsKeys => !Inert && _binding.WantsKeys;

    public void Detach()
    {
        if (!_attached)
        {
            return;
        }

        _attached = false;
        Strings.Changed -= OnLanguage;
        _frame.Detach();
        PointerEntered -= OnPointerEntered;
        _binding.Dispose();
        _lights.Clear();
        _links.Leave();
        _source.Stop();
    }

    /// <summary>In edit mode nothing is opened or cleared ([S-4409]).</summary>
    private bool Inert => !_attached || _surface?.EditMode == true;

    // ---- acting ------------------------------------------------------------------------------

    private void Run(KitItem item, KitAction action)
    {
        if (Inert)
        {
            return;
        }

        if (action.Id == NotificationsSpec.ShowId)
        {
            if (_rows.GetValueOrDefault(item.Id)?.Opens is { } app && _open.Add(app))
            {
                _source.Redraw();
            }

            return;
        }

        if (_source.Of(item.Id) is not { } notification)
        {
            return;
        }

        switch (action.Id)
        {
            case NotificationsSpec.OpenId when _source.Live && _widgetHost.Launcher.OpenApp(notification.AppId) != LaunchOutcome.Opened:
                Log.Info(Scope, "the sender of a notification could not be opened");
                break;

            case NotificationsSpec.DismissId:
                _source.Dismiss(notification);
                break;

            case NotificationsSpec.ClearAppId:
                _source.ClearApp(notification.AppId);
                break;
        }
    }

    private void ClearAll()
    {
        if (!Inert)
        {
            _source.ClearAll();
        }
    }

    private void OpenAccessPage()
    {
        if (!Inert && _source.Live)
        {
            _ = _widgetHost.Launcher.OpenWindowsSettings(AccessPage);
        }
    }

    private async void Ask()
    {
        if (Inert || !_source.Live)
        {
            return;
        }

        try
        {
            var answer = await _widgetHost.Notifications.RequestAccessAsync().ConfigureAwait(true);
            if (answer == NotificationAccess.Denied && _attached)
            {
                // Said no (or could not ask): the page where it can be turned on.
                _ = _widgetHost.Launcher.OpenWindowsSettings(AccessPage);
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "notification access could not be asked for", ex);
        }
    }

    /// <summary>[S-4403] Access has no change event: it is looked at again when the pointer comes onto the widget.</summary>
    private void OnPointerEntered(object sender, PointerRoutedEventArgs args)
    {
        if (_source.Live)
        {
            _widgetHost.Notifications.Refresh();
        }
    }

    /// <summary>[S-4405] The sender's icon at the lead's side: the bell until one comes, and where none does.</summary>
    private Grid AppIcon(string appId, double side)
    {
        var host = new Grid { Width = side, Height = side, VerticalAlignment = VerticalAlignment.Center };
        var fallback = Family.Glyph(_glyphOf(appId) ?? NotificationsModule.Glyph, Math.Min(side, FamilyShape.Icon));
        if (side > FamilyShape.Icon)
        {
            // [S-21591] A picture that does not exist: the glyph at its own size in a disc of the picture's.
            (host.Background, host.CornerRadius) = (Family.Brush(ColourRole.Subtle), Family.Round(side, side));
        }

        host.Children.Add(fallback);

        if (_source.Live && NotificationRules.AppTarget(appId) is { } target)
        {
            _ = LoadIconAsync(host, fallback, appId, target, side);
        }

        return host;
    }

    private async Task LoadIconAsync(Grid host, FontIcon fallback, string appId, string target, double side)
    {
        try
        {
            var image = await AppIconSource.GetAsync(target, (int)Math.Ceiling(side * Math.Max(2, XamlRoot?.RasterizationScale ?? 2)), AppIconSource.ThemeOf(this)).ConfigureAwait(true);
            if (!_attached)
            {
                return;
            }

            if (image is null)
            {
                // [S-22062] Its app has no picture: said to the list, whose column of pictures goes where no app has one.
                if (_iconless.Add(appId))
                {
                    _source.Redraw();
                }

                return;
            }

            host.Children.Remove(fallback);
            (host.Background, host.CornerRadius) = (null, default);
            host.Children.Add(new Image { Source = image, Width = side, Height = side, Stretch = Stretch.Uniform });
        }
        catch (Exception ex)
        {
            // The bell stays: an icon is a nicety, never a reason for the row to go.
            Log.Debug(Scope, $"no icon for a sender ({ex.GetType().Name})");
        }
    }

    /// <summary>
    /// [S-4400] The host's notification feed as a kit source: the list in the config's order, access Windows has not given
    /// as the state row with its way out ([S-4403]).
    /// </summary>
    private sealed class NotificationSource(NotificationsView owner) : IKitSource
    {
        private INotifications? _feed;
        private IDisposable? _lease;

        /// <summary>A render's or a sample's notifications in place of the person's.</summary>
        private NotificationSnapshot _preview = NotificationSnapshot.Pending;

        public event Action? Changed;

        public bool Busy => false;

        /// <summary>Whether it reads the person's notifications (not a render's).</summary>
        public bool Live => _lease is not null;

        public NotificationSnapshot Snapshot => _lease is not null && _feed is not null ? _feed.Snapshot : _preview;

        public void Start(INotifications feed)
        {
            _feed = feed;
            _lease ??= feed.Acquire(() => Changed?.Invoke());
        }

        public void Stop()
        {
            _lease?.Dispose();
            _lease = null;
        }

        public void Show(bool refresh)
        {
            if (refresh && Live)
            {
                _feed?.Refresh();
            }
        }

        public KitRead Read()
        {
            var snapshot = Snapshot;
            var locale = Strings.Current;
            return snapshot.Access switch
            {
                // Not answered yet: the loading row, never a wrong "nothing" (§11).
                NotificationAccess.Pending => new KitRead([], []),
                NotificationAccess.Allowed => new KitRead(owner.Rows(snapshot.Items, locale), [new KitOutcome(null, FetchStatus.Ok)]) { EmptyShorter = NotificationsSpec.EmptyShorter(locale) },
                var access => new KitRead([], [], Stated: NotificationsSpec.Stated(access, locale)! with
                {
                    Fix = access switch
                    {
                        NotificationAccess.Denied => new KitFix(NotificationsStr.Panels_Notifications_OpenSettings.Text(locale), owner.OpenAccessPage),
                        NotificationAccess.Unspecified => new KitFix(NotificationsStr.Panels_Notifications_Allow.Text(locale), owner.Ask),
                        _ => null,
                    },
                }),
            };
        }

        /// <summary>How many there are, whatever a search or an app's fold leaves out.</summary>
        public int Count => Snapshot is { Access: NotificationAccess.Allowed } all ? all.Items.Count : 0;

        public NotificationItem? Of(string id) => Snapshot.Items.FirstOrDefault(n => NotificationsSpec.Id(n) == id);

        public void Dismiss(NotificationItem item)
        {
            if (Live)
            {
                _feed!.Dismiss(item.Id);
                return;
            }

            Hold(_preview with { Items = [.. _preview.Items.Where(each => each.Id != item.Id)] });
        }

        public void ClearApp(string appId)
        {
            if (Live)
            {
                _feed!.DismissApp(appId);
                return;
            }

            Hold(_preview with { Items = [.. _preview.Items.Where(each => !string.Equals(each.AppId, appId, StringComparison.OrdinalIgnoreCase))] });
        }

        public void ClearAll()
        {
            if (Live)
            {
                _feed!.ClearAll();
                return;
            }

            Hold(_preview with { Items = [] });
        }

        /// <summary>The same notifications, drawn again.</summary>
        public void Redraw() => Changed?.Invoke();

        /// <summary>[S-11850] A sample's or a render's notifications.</summary>
        public void Hold(NotificationSnapshot snapshot)
        {
            _preview = snapshot;
            Changed?.Invoke();
        }

        /// <summary>[S-11850] What a render shows before a state is asked for.</summary>
        public bool Pending => _preview.Access == NotificationAccess.Pending;
    }
}
