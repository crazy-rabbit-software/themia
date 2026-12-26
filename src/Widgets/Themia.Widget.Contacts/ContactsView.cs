using Themia.Core.Links;
using System.Text.Json;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Accounts;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Lists;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Lists;
using Themia.Widget.Contacts;
using Windows.ApplicationModel.DataTransfer;

namespace Themia.App.Widgets;

/// <summary>
/// [S-580] [S-16972] People from the user's Microsoft, Google and CardDAV address books, through Themia's own accounts, merged into
/// one list on the item base (<see cref="ItemList"/>; owner, 2026-11-23: "same should be done for email and contacts too"): the
/// head on the card's top edge, its search icon searching them ([S-18830], root [S-18800]), the people under it in the
/// config's arrangement, each with how to reach them on their lines (<see cref="ContactItems"/>); a click
/// writes to them (else calls them, [S-1277]), a right-click offers their menu ([S-587]); a click anywhere else on the
/// card opens nothing ([S-2045], WR-113).
/// <para>
/// The view asks the shared <see cref="IOfficeSource"/> ([S-588]) and keeps the merged list it was given; searching
/// redraws from that list without asking again. The kit's status and state row say what is not the list ([S-12481], [S-7077]).
/// </para>
/// </summary>
internal sealed partial class ContactsView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetContextActions, IWidgetSizeAware, IWidgetKeys, IWidgetGrounds
{
    private const string Scope = "contacts-widget";

    /// <summary>Contacts change rarely; the sync service keeps them fresher than this anyway.</summary>
    private static readonly TimeSpan Poll = TimeSpan.FromMinutes(15);

    /// <summary>[S-18830] The head on the card's top edge (root [S-18800]): the list's title, its search icon.</summary>
    private readonly HeadFrame _frame = new();
    private readonly ItemList _list;

    /// <summary>[S-16972] The first person in a card too small for the list.</summary>
    private readonly ListFaceView _small = new();
    private readonly KitStatePanel _state;
    private readonly KitStatus _status;
    private readonly ContactsFeed _feed;

    private IWidgetSurface? _surface;
    private IDisposable? _poll;
    private ContactsConfig _config = new();
    private WidgetArea _area;

    /// <summary>The whole card, by which its small face is worded.</summary>
    private WidgetArea _card;
    private string _query = string.Empty;
    private IReadOnlyList<Contact> _visible = [];
    private bool _detached;

    /// <summary>[S-1983] Type-ahead over the names on screen.</summary>
    private readonly TypeAhead _typeAhead = new();

    /// <summary>[S-6913] What the view asks of the host: the shared Office source, the launcher, settings › Accounts.</summary>
    private readonly IWidgetHost _widgetHost;

    public ContactsView(IWidgetHost host)
    {
        _widgetHost = host;
        _feed = new ContactsFeed(() => _config);
        _feed.Changed += () =>
        {
            if (!_detached)
            {
                Render();
            }
        };
        _state = new(host) { Visibility = Visibility.Collapsed, Retry = () => _ = _feed.RefreshAsync(force: true) };
        _status = new KitStatus(host);
        _list = new ItemList(host)
        {
            Opened = item => Write(ContactOf(item)),
            CanOpen = () => _surface is not { EditMode: true } && !host.IsPreview,
            Menu = item => ContactOf(item) is { } contact ? BuildMenu(contact) : [],
            Decorate = (item, view) =>
            {
                if (ContactOf(item) is { } contact)
                {
                    LinkRow(view, contact);
                }
            },
            Redrawing = () => People.Clear(),
            CursorMoved = item => People.Point(LinkTie.It(LinkTopics.HoveredPerson, item is not null && ContactOf(item) is { } contact ? PersonOf(contact) : null)),
            PartTitle = part => ContactItems.PartName(part, Strings.Current),
        };
        _list.GroundsChanged += () => GroundsChanged?.Invoke();

        // [S-18830] The head on the card's top edge, the people right under it (WR-1, WR-5); its search filters them as typed
        // ([S-585]), [S-13607] Enter and Down put the cursor on the first person shown, Escape closes it.
        _frame.Head.Searched += OnSearchChanged;
        _frame.Head.PickFirst = SelectFirst;
        _frame.Titled(static () => ContactsStr.Widget_Contacts_Label.Text(), () => _config.Title, title => _config.Title = title);
        _frame.GroundsChanged += () => GroundsChanged?.Invoke();
        _frame.BodySized = Sized;
        _frame.Over(_list);
        _frame.Message(_state);
        _frame.SmallList(_small, () => ((IItemListLayout)_config).Arrangement == ItemStyle.RowList);
        Children.Add(_frame);

        // [S-12481] The problem glyph and the ring, in the head before its search icon (root [S-18800]).
        _status.Place(this);
    }

    /// <inheritdoc />
    public event Action? GroundsChanged;

    /// <summary>[S-20054] Transparent, its items stand apart as cards of their own.</summary>
    public void ApplyGround(WidgetGround ground) => _frame.Ground = ground;

    /// <summary>[S-16640] While they stand apart, every person's box (under the head).</summary>
    public IReadOnlyList<Themia.Core.Geometry.DipRect>? Grounds => _frame.Grounds(_list.Grounds);

    private bool Ready => _feed.Screen(Strings.Current).Kind == KitScreenKind.Items;

    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _detached = false;
        _feed.Start();
        _config = config as ContactsConfig ?? new ContactsConfig();
        _frame.Attach(_surface);
        _frame.Show(_config.Head);
        _feed.Source = _widgetHost.Office;
        if (_feed.Source is not null)
        {
            _feed.Source.Changed += OnAccountsChanged;
        }

        Strings.Changed += OnLanguage;
        _links.Join(_surface?.Links);

        // The ticker runs once as it subscribes.
        _poll = ticker.Subscribe(Poll, () => _ = Refresh(force: false));
    }

    private void OnLanguage(Locale locale)
    {
        _frame.Relabel();
        Render();
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as ContactsConfig ?? new ContactsConfig();
        _frame.Show(_config.Head);
        if (_feed.Key() != _feed.RequestKey)
        {
            _ = Refresh(force: false);
        }

        Render();
    }

    public void ApplySize(WidgetArea area)
    {
        _card = area;
        Sized(_frame.Size(area));
    }

    /// <summary>The slot beside the head.</summary>
    private void Sized(WidgetArea body)
    {
        _area = body;
        _list.Size(_area);
        ShowSmall();
    }

    /// <summary>[S-12481] [S-18830] The head's own (Rename, Roll up) and Refresh.</summary>
    public IReadOnlyList<WidgetAction> ContextActions
        => [.. _frame.Actions, new(Glyphs.Refresh, Str.Common_Refresh.Text(), () => _ = Refresh(force: true))];

    public bool WantsKeys => _list.WantsKeys;

    public void Detach()
    {
        if (_detached)
        {
            return;
        }

        _detached = true;
        _feed.Stop();
        Strings.Changed -= OnLanguage;
        _poll?.Dispose();
        _poll = null;
        if (_feed.Source is not null)
        {
            _feed.Source.Changed -= OnAccountsChanged;
            _feed.Source = null;
        }

        _frame.Detach();
        _surface?.RequestTextInput(false);
        _state.Detach();
        _status.Detach();
        _links.Leave();
    }

    private void OnAccountsChanged() => _ = Refresh(force: false);

    private Task Refresh(bool force) => _detached ? Task.CompletedTask : _feed.RefreshAsync(force);

    private Contact? ContactOf(Item item) => _visible.FirstOrDefault(c => c.Id == item.Id);

    // ---- input -------------------------------------------------------------------------------------

    /// <summary>[S-585] [S-18830] The list follows the head's search as it is typed in.</summary>
    private void OnSearchChanged(string text)
    {
        if (_query != text)
        {
            _query = text;
            Render();
        }
    }

    /// <summary>[S-13607] Enter or Down in the box: the first person shown takes the cursor.</summary>
    private void SelectFirst()
    {
        if (_visible.Count > 0)
        {
            _list.Point(0);
        }
    }

    /// <summary>[S-1277] [S-807] The item base's keys over the people; Enter writes to the one under the cursor (else calls them).</summary>
    public bool HandleKey(WidgetKey key)
    {
        if (_detached || _frame.TakesNoKeys || !Ready || _visible.Count == 0)
        {
            return false;
        }

        if (key == WidgetKey.Escape)
        {
            _typeAhead.Reset();
        }

        return _list.HandleKey(key);
    }

    /// <summary>[S-1983] Type-ahead: the first letters of a name put the cursor on that person.</summary>
    public bool HandleText(char character)
    {
        if (_detached || _frame.TakesNoKeys || !Ready || _visible.Count == 0)
        {
            return false;
        }

        if (_typeAhead.Type(character, Environment.TickCount64, [.. _visible.Select(c => c.Name)], -1) is not { } index)
        {
            return _typeAhead.Prefix.Length > 0;
        }

        _list.Point(index);
        return true;
    }

    /// <summary>[S-1277] A person's click or Enter: write to them, else call them.</summary>
    private void Write(Contact? person)
    {
        if (person is not null && ContactRules.EnterLink(person) is { } link)
        {
            _widgetHost.Launcher.OpenContactLink(link.Kind, link.Value);
        }
    }

    // ---- drawing -------------------------------------------------------------------------------------

    private void Render()
    {
        if (_detached)
        {
            return;
        }

        var locale = Strings.Current;

        // [S-19912] [S-19913] A Grid's and a Horizontal list's people stand in desktop icon cells at its item size and item style.
        _list.Cells = _config.Cells();
        _list.Fields = ContactItems.Fields(locale);
        _list.TableLeads = false;

        // [S-3567] The named accounts signed in with contacts switched off say so, not that they are signed out.
        var screen = KitScreens.SwitchedOff(locale, _feed.Screen(locale), _config.AccountIds, [.. _widgetHost.AccountsSwitchedOff(HostFeatures.Contacts).Select(a => a.Id)]);
        var ready = screen.Kind == KitScreenKind.Items;
        if (ready && _feed.Held is null)
        {
            ContactsSeen.Last = _feed.People;
        }

        // [S-20166] Rolled up, the head says how many people the list holds.
        _frame.Head.Overview(Glyphs.Contact, ready ? _feed.People.Count : null, static n => ContactsStr.Contacts_Head_People.Plural(n));

        _visible = ready ? ContactRules.Filter(_feed.People, _query) : [];

        // [S-7042] [S-7077] The one stale rule: each account whose last sync could not improve on the people held.
        var problems = ready && _feed.Held is null ? KitFreshness.Lines(locale, _feed.Outcomes, DateTimeOffset.Now) : [];
        _status.Show(problems, _feed.Busy, ready && screen.OffersAccounts);

        if (screen.Kind == KitScreenKind.NoAccounts)
        {
            // [S-1862] [S-12835] [S-15785] Set up in place, as the calendar: the state's compact line says what it waits for,
            // with the way to Accounts, over the face kept empty (WR-10).
            Empty();
            _state.Show(((ISetupRule)_config).SetupSentence ?? ContactsStr.Contacts_Setup_Sentence.Text(), offerAccounts: true);
            return;
        }

        if (!ready)
        {
            Empty();
            _state.Show(screen);
            return;
        }

        if (_visible.Count == 0)
        {
            // The head stays, so a search that matched nothing can be changed; the row stands under it ("No contacts found.").
            Empty();
            _state.Show((_feed.People.Count == 0 ? ContactsStr.WidgetsA_Contacts_None : ContactsStr.Contacts_NoContacts).Text(), offerAccounts: false);
            return;
        }

        _state.Hide();
        _list.Visibility = Visibility.Visible;
        ShowSmall();

        // [S-22621] The same people as last time (a refresh every few minutes, its ring) are drawn already.
        var parts = JsonSerializer.Serialize(_config, ContactsJsonContext.Default.ContactsConfig);
        if (_drawn is { } drawn && drawn.Config == parts && drawn.Locale == locale && drawn.People.SequenceEqual(_visible))
        {
            return;
        }

        _drawn = (_visible, parts, locale);
        var common = ContactItems.Common.Of(_visible);
        _list.Show(
            [.. _visible.Select(person => ContactItems.Item(person, _config, common))],
            _config,
            ContactItems.Parts,
            ItemShape.Of(ContactItems.Parts, _config.HiddenParts) with { ColumnLeast = ContactItems.ColumnLeast(ItemDensities.Of(((IItemListLayout)_config).Arrangement)) });
    }

    /// <summary>[S-22621] What the list was last drawn from; null: nothing is drawn.</summary>
    private (IReadOnlyList<Contact> People, string Config, Locale Locale)? _drawn;

    /// <summary>The first person in a card too small for the list, worded by the card's width.</summary>
    private void ShowSmall()
    {
        if (_visible.Count > 0)
        {
            var first = _visible[0];
            _small.Show(ContactItems.Face(_visible, _config, _card.Width, ItemRuler.Measure), side => PersonLead(first, side), first.Id);
        }
    }

    /// <summary>The first person's initials for the small face, <paramref name="side"/> square.</summary>
    private ItemLeadSlot PersonLead(Contact person, double side)
    {
        var slot = new ItemLeadSlot(_widgetHost, side, FamilyShape.Icon, listed: true);
        slot.Show(ContactItems.Item(person).Lead!, stock: false);
        return slot;
    }

    private void Empty()
    {
        _drawn = null;
        _small.Show(new ListFace { Glyph = Glyphs.Contact });
        _list.Show([], _config, ContactItems.Parts);
        _list.Visibility = Visibility.Collapsed;
    }

    // ---- the person's menu ([S-587]) ------------------------------------------------------------------

    private List<ItemMenuEntry> BuildMenu(Contact contact) => [.. ContactMenu.Of(contact, _widgetHost).Select(a => new ItemMenuEntry(a.Glyph, a.Text, a.Invoke, Quick: a.Quick, Section: a.Section))];
}

/// <summary>
/// [S-587] What a person's menu offers, an item's of the list and the one-person card's alike: Copy (their name) in the bar; send
/// an email and call (each further address and number under it, [S-23673]), message, then copy the address and the number.
/// </summary>
internal static class ContactMenu
{
    private const string Scope = "contacts-widget";

    public static List<WidgetAction> Of(Contact contact, IWidgetHost host)
    {
        var menu = new List<WidgetAction> { new(Glyphs.Copy, ContactsStr.CtxMenu_CopyName.Text(), () => Copy(contact.Name)) };
        var mails = ContactLinks.Build(ContactLinkKind.Email, contact.Email) is not null;
        if (mails)
        {
            menu.Add(new(Glyphs.Mail, Str.CtxMenu_SendEmail.Text(), () => host.Launcher.OpenContactLink(ContactLinkKind.Email, contact.Email), MenuSection.Open));
            Others(ContactLinkKind.Email, Glyphs.Mail, contact.OtherEmails);
        }

        if (ContactLinks.Build(ContactLinkKind.Call, contact.Phone) is not null)
        {
            menu.Add(new(Glyphs.Call, Str.CtxMenu_Call.Text(), () => host.Launcher.OpenContactLink(ContactLinkKind.Call, contact.Phone), MenuSection.Open));
            Others(ContactLinkKind.Call, Glyphs.Call, contact.OtherPhones);
            menu.Add(new(Glyphs.Unread, ContactsStr.CtxMenu_Message.Text(), () => host.Launcher.OpenContactLink(ContactLinkKind.Message, contact.Phone), MenuSection.Open));
        }

        if (mails)
        {
            menu.Add(new(Glyphs.Copy, Str.CtxMenu_CopyEmail.Text(), () => Copy(contact.Email!), MenuSection.Copy));
        }

        if (!string.IsNullOrWhiteSpace(contact.Phone))
        {
            menu.Add(new(Glyphs.Copy, Str.CtxMenu_CopyPhone.Text(), () => Copy(contact.Phone!), MenuSection.Copy));
        }

        // [S-24165] Their icon on the desktop; someone whose account is not known (a sample) could not be found again.
        if (DeskThings.Contact(contact) is { Chosen: true, Which: not null } icon)
        {
            menu.Add(DeskThingLines.Action(host, icon));
        }

        return menu;

        // [S-23673] Every further address and number by itself, under the action it takes.
        void Others(ContactLinkKind kind, string glyph, IEnumerable<string> values)
            => menu.AddRange(values.Where(v => ContactLinks.Build(kind, v) is not null).Select(v => new WidgetAction(glyph, v, () => host.Launcher.OpenContactLink(kind, v), MenuSection.Open)));
    }

    private static void Copy(string text)
    {
        try
        {
            var package = new DataPackage { RequestedOperation = DataPackageOperation.Copy };
            package.SetText(text);
            Clipboard.SetContent(package);
        }
        catch (Exception ex)
        {
            // Another process can hold the clipboard open; Windows fails the call rather than wait.
            Log.Error(Scope, "could not copy to the clipboard", ex);
        }
    }
}
