using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Accounts;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Bases.Message;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Contacts;

namespace Themia.App.Widgets;

/// <summary>
/// [S-16973] One person on the item base's face (<see cref="ItemFace"/>; owner, 2026-11-23: "contact should get a single too"):
/// the person the config picks, their monogram, name, role, address and number, read through the contacts' one feed. A
/// click writes to them (else calls them), a right-click shows their menu; no one picked, or the one picked no longer
/// there, keeps the face: "--" and why (WR-10), and a click on it opens nothing ([S-2045], WR-113). The card lights as
/// the person, for them pointed at on the view too.
/// </summary>
internal sealed partial class ContactView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetContextActions, IWidgetSizeAware
{
    private static readonly TimeSpan Poll = TimeSpan.FromMinutes(15);

    private readonly IWidgetHost _host;
    private readonly ItemFace _face;
    private readonly ContactsFeed _feed;
    private readonly OpensLight _opensLight;
    private readonly WidgetLinks _links = new();
    private LinkCard<PersonLink>? _card;
    private IWidgetSurface? _surface;
    private IDisposable? _poll;
    private ContactConfig _config = new();
    private Contact? _shown;
    private bool _attached;

    /// <summary>[S-11850] A sample shows the first of its people when none is picked.</summary>
    private bool _sample;

    public ContactView(IWidgetHost host)
    {
        _host = host;
        _feed = new ContactsFeed(() => _config, () => 500);
        _feed.Changed += Render;
        _face = new ItemFace(host);
        _face.List.Opened = _ => Write();
        _face.List.CanOpen = () => _shown is not null && _surface is not { EditMode: true } && !host.IsPreview;
        _face.List.Menu = item => _shown is { } person ? ContactMenu.Of(person, host, () => _ = _feed.RefreshAsync(force: true)) : [];
        Children.Add(_face);
        Children.Add(_message);
        // [S-2045] The card lights where a click on it acts (WR-92): with a person on it, whom the click writes to.
        _opensLight = new OpensLight(this, () => _shown is not null && _surface?.EditMode != true);
    }

    private LinkCard<PersonLink> Card => _card ??= new LinkCard<PersonLink>(_links, LinkTopics.HoveredPerson, this);

    public IReadOnlyList<WidgetAction> ContextActions => [new(Glyphs.Refresh, Str.Common_Refresh.Text(), () => _ = _feed.RefreshAsync(force: true))];

    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _config = config as ContactConfig ?? new ContactConfig();
        _attached = true;
        _feed.Start();
        if (_surface is not { IsPreview: true })
        {
            _feed.Source = _host.Office;
        }

        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        _links.Join(_surface?.Links);
        Card.Publishes(this);
        _opensLight.Attach();
        _poll = ticker.Subscribe(Poll, () => _ = _feed.RefreshAsync(force: false));
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as ContactConfig ?? new ContactConfig();
        Render();
        _ = _feed.RefreshAsync(force: false);
    }

    public void ApplySize(WidgetArea area) => _face.Size(area);

    public void Detach()
    {
        if (!_attached)
        {
            return;
        }

        _attached = false;
        Strings.Changed -= OnLanguage;
        _poll?.Dispose();
        _poll = null;
        _feed.Stop();
        Card.Release();
        _links.Leave();
        _opensLight.Detach();
    }

    private void OnLanguage(Locale locale) => Render();

    /// <summary>[S-18673] The message in place of the face, and the kit's ways out for it (Accounts, Retry).</summary>
    private readonly MessageView _message = new();
    private KitStatePanel? _ways;

    /// <summary>
    /// [S-18673] The one rule over the kit's screen for a face that is one item: an account to mend or a load that failed with
    /// nothing held is the message (its way out the kit's); loading and nothing to show keep the face with why (WR-53, WR-48);
    /// no account at all is the card's Set up ([S-1862]). True when the message shows.
    /// </summary>
    private bool Stated(KitScreen screen)
    {
        var @case = MessageRules.Of(screen);
        var shown = screen.Kind != KitScreenKind.NoAccounts && @case is MessageCase.Problem or MessageCase.Setup;
        if (shown)
        {
            _ways ??= new KitStatePanel(Glyphs.Contact, _host) { Retry = () => _ = _feed.RefreshAsync(force: true) };
            _message.Show(_ways.Stated(screen));
        }
        else
        {
            _message.Hide();
        }

        _face.Visibility = shown ? Microsoft.UI.Xaml.Visibility.Collapsed : Microsoft.UI.Xaml.Visibility.Visible;
        return shown;
    }

    /// <summary>[S-16973] The person picked on the face; none: the face with why.</summary>
    private void Render()
    {
        if (!_attached)
        {
            return;
        }

        var locale = Strings.Current;
        // [S-3567] The named accounts signed in with contacts switched off say so, not that they are signed out.
        var screen = KitScreens.SwitchedOff(locale, _feed.Screen(locale), _config.AccountIds, [.. _host.AccountsSwitchedOff(HostFeatures.Contacts).Select(a => a.Id)]);
        if (Stated(screen))
        {
            return;
        }

        var ready = screen.Kind == KitScreenKind.Items;
        if (ready && _feed.Held is null)
        {
            ContactsSeen.Last = _feed.People;
        }

        _shown = !ready ? null
            : _config.Person.Length > 0 ? _feed.People.FirstOrDefault(c => c.Id == _config.Person)
            : _sample ? _feed.People.FirstOrDefault() : null;
        var why = !ready ? screen.Sentence
            : _config.Person.Length == 0 ? ContactsStr.Contacts_Pick.Text(locale)
            : ContactsStr.WidgetsA_Contacts_None.Text(locale);
        var item = _shown is { } person ? ContactItems.Item(person) : ContactItems.Nobody(why);
        Card.Key = _shown is { } key ? LinkKeys.PersonLink(key.Email, key.Name) : null;
        _face.In(_config);
        _face.Show(item, new ItemDraw(_config.HiddenParts, ItemShape.Of(ContactItems.Parts, _config.HiddenParts)));
    }

    /// <summary>[S-1277] A click: write to them, else call them.</summary>
    private void Write()
    {
        if (_shown is { } person && ContactRules.EnterLink(person) is { } link)
        {
            _host.Launcher.OpenContactLink(link.Kind, link.Value);
        }
    }
}
