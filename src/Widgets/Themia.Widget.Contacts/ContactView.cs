using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Accounts;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Mail;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Message;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Contacts;

namespace Themia.App.Widgets;

/// <summary>
/// [S-16973] [S-21664] One person the config picks (owner, 2026-11-23: "contact should get a single too"): who they are and the ways to reach them,
/// each with its button, drawn as <see cref="ContactFace"/> says for the card's box and read through the contacts' one feed. What the calendar and mail
/// widgets hold about them stands under it ([S-21667]). A click on the card writes to them (else calls them), a right-click shows their menu; no one picked
/// is the card's Set up message ([S-20521]); the one picked no longer there is a message saying so, with the same way to pick another ([S-16973]), and a click on it opens nothing ([S-2045], WR-113).
/// </summary>
internal sealed partial class ContactView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetContextActions, IWidgetInset, IWidgetTopEdge, IWidgetGroundAware
{
    private static readonly TimeSpan Poll = TimeSpan.FromMinutes(15);

    /// <summary>[S-21667] How often what is held about them is looked at again: its words count in minutes.</summary>
    private static readonly TimeSpan Look = TimeSpan.FromMinutes(1);

    private readonly IWidgetHost _host;
    private readonly CardFaceView _face = new();
    private readonly ContactsFeed _feed;
    private readonly OpensLight _opensLight;
    private readonly WidgetLinks _links = new();
    private LinkCard<PersonLink>? _card;
    private IWidgetSurface? _surface;
    private IDisposable? _poll;
    private IDisposable? _look;
    private ContactConfig _config = new();
    private Contact? _shown;
    private ContactFacts _facts = ContactFacts.Nobody(string.Empty);
    private bool _attached;
    private bool _bare;

    /// <summary>[S-11850] A sample shows one of its people when none is picked, at the sample's moment, with what the sample day holds about them.</summary>
    private (DateTimeOffset Now, IReadOnlyList<CalendarEvent> Events, IReadOnlyList<MailMessage> Inbox)? _sample;

    public ContactView(IWidgetHost host)
    {
        _host = host;
        _feed = new ContactsFeed(() => _config);
        _feed.Changed += Render;
        _face.Pressed += Press;
        Children.Add(_face);
        Children.Add(_message);
        Tapped += OnTapped;
        RightTapped += OnRightTapped;
        // [S-2045] The card lights where a click on it acts (WR-92): with a person on it, whom the click writes to.
        _opensLight = new OpensLight(this, () => Opens && _surface?.EditMode != true);
    }

    private bool Opens => _shown is { } person && ContactRules.EnterLink(person) is not null;

    /// <summary>Whether a press does what it says: never while the desktop is arranged, nor in a render or the gallery.</summary>
    private bool Acts => _surface is not { EditMode: true } && !_host.IsPreview;

    private LinkCard<PersonLink> Card => _card ??= new LinkCard<PersonLink>(_links, LinkTopics.HoveredPerson, this);

    /// <summary>[S-20056] The face keeps the card's box and stands its words in from it itself.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <summary>The face pads all four sides itself.</summary>
    public bool OwnsTopEdge => true;

    public IReadOnlyList<WidgetAction> ContextActions => [new(Glyphs.Refresh, Str.Common_Refresh.Text(), Refresh)];

    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void ApplyGround(WidgetGround ground)
    {
        _bare = ground == WidgetGround.Transparent;
        Draw();
    }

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
        _look = ticker.Subscribe(Look, () => LookAgain());
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as ContactConfig ?? new ContactConfig();
        Render();
        _ = _feed.RefreshAsync(force: false);
    }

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
        _look?.Dispose();
        _look = null;
        _feed.Stop();
        Card.Release();
        _links.Leave();
        _opensLight.Detach();
    }

    private void Refresh() => _ = _feed.RefreshAsync(force: true);

    private void OnLanguage(Locale locale) => Render();

    /// <summary>[S-18673] The message in place of the face, and the kit's ways out for it (Accounts, Retry).</summary>
    private readonly MessageView _message = new() { Margin = default };
    private KitStatePanel? _ways;

    /// <summary>
    /// [S-18673] The one rule over the kit's screen for a card that is one item: an account to mend or a load that failed with
    /// nothing held is the message (its way out the kit's); loading and nothing to show keep the face with why (WR-53, WR-48);
    /// no account at all is the card's Set up ([S-1862]). True when the message shows.
    /// </summary>
    private bool Stated(KitScreen screen)
    {
        var @case = MessageRules.Of(screen);
        var shown = screen.Kind != KitScreenKind.NoAccounts && @case is MessageCase.Problem or MessageCase.Setup;
        if (shown)
        {
            _ways ??= new KitStatePanel(Glyphs.Contact, _host) { Retry = Refresh };
            _message.Subject = ContactsStr.Contacts_Single_Label.Text();
            _message.Show(_ways.Stated(screen));
        }
        else
        {
            _message.Hide();
        }

        Faced(!shown);
        return shown;
    }

    /// <summary>The face, or the message in its place.</summary>
    private void Faced(bool face) => _face.Visibility = !face ? Microsoft.UI.Xaml.Visibility.Collapsed : Microsoft.UI.Xaml.Visibility.Visible;

    /// <summary>[S-16973] The one picked is in no address book any more: that, and the way to pick another ([S-22211]), as the card with no one picked.</summary>
    private void Gone()
    {
        _message.Subject = null;
        _message.Show(new ItemListState(StatusKind.Setup, Glyphs.Contact, ContactsStr.Contacts_Gone.Text(), new ItemStateAction(Str.Shell_Setup_Button.Text(), () => _surface?.RequestSetup()) { Glyph = Glyphs.Add })
        {
            Shorter = [ContactsStr.Contacts_Gone_Short.Text(), ContactsStr.Contacts_Gone_Brief.Text(), ContactsStr.Contacts_Setup_Person.Text()],
        });
        Faced(false);
    }

    /// <summary>[S-16973] The person picked; not known yet: "--" with why; gone: the message that says so.</summary>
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
            _shown = null;
            return;
        }

        var ready = screen.Kind == KitScreenKind.Items;
        if (ready && _feed.Held is null)
        {
            ContactsSeen.Last = _feed.People;
        }

        _shown = !ready ? null
            : _config.Person.Length > 0 ? _feed.People.FirstOrDefault(c => c.Id == _config.Person)
            : _sample is not null ? _feed.People.FirstOrDefault(IsSampled) ?? _feed.People.FirstOrDefault() : null;
        if (ContactFacts.Gone(screen.Kind, _feed.Outcomes.Count > 0, _config.Person, _shown is not null))
        {
            Card.Key = null;
            ToolTipService.SetToolTip(this, null);
            Gone();
            return;
        }

        if (_shown is { } person)
        {
            _facts = ContactFacts.Of(person, Account(person)) with { Stale = _feed.Outcomes.Count > 0 };
            LookAgain(draw: false);
            Card.Key = LinkKeys.PersonLink(person.Email, person.Name);
            ToolTipService.SetToolTip(this, string.Join(Environment.NewLine,
                new[] { person.Name, _facts.Role }.Concat(_facts.Phones.Concat(_facts.Emails).Select(w => w.Value))
                    .Concat(KitFreshness.Lines(locale, _feed.Outcomes, DateTimeOffset.Now)).Where(t => t.Length > 0)));
        }
        else
        {
            // An address book that did not answer may be the one they are in: that is why, not that they are gone.
            _facts = ContactFacts.Nobody(!ready ? screen.Sentence : KitFreshness.Lines(locale, _feed.Outcomes, DateTimeOffset.Now).FirstOrDefault() ?? ContactsStr.Contacts_Pick.Text(locale));
            Card.Key = null;
            ToolTipService.SetToolTip(this, _facts.Why);
        }

        Draw();
    }

    /// <summary>[S-21666] Where they are from, said only while several accounts bring people.</summary>
    private string Account(Contact person)
        => _feed.Held is null && _feed.Source?.Accounts(HostFeatures.Contacts) is { Count: > 1 } accounts
            ? accounts.FirstOrDefault(a => a.Id == person.AccountId)?.Label ?? string.Empty
            : string.Empty;

    /// <summary>
    /// [S-21667] Their next meeting and last mail from what the calendar and mail widgets hold now: read, never asked for, so a desktop without those
    /// widgets has neither.
    /// </summary>
    private void LookAgain(bool draw = true)
    {
        if (!_attached || _shown is not { } person)
        {
            return;
        }

        var now = _sample?.Now ?? DateTimeOffset.Now;
        var live = _sample is null && _surface is not { IsPreview: true };
        var events = _sample?.Events ?? (live ? _host.Office?.HeldEvents(now, now + ContactAbout.Ahead) : null) ?? [];
        var inbox = _sample?.Inbox ?? (live ? _host.Mail?.HeldInbox : null) ?? [];
        var meeting = ContactAbout.NextMeeting(person, events, now) is { } next ? ContactAbout.Say(next, now, TimeZoneInfo.Local, Strings.Current) : null;
        var mail = ContactAbout.LastMail(person, inbox) is { } last ? ContactAbout.Say(last, now, Strings.Current) : null;
        if (meeting == _facts.Meeting && mail == _facts.Mail)
        {
            return;
        }

        _facts = _facts with { Meeting = meeting, Mail = mail };
        if (draw)
        {
            Draw();
        }
    }

    private void Draw() => _face.Show((width, height, wide) => ContactFace.Fit(_facts, width, height, _bare, wide));

    /// <summary>[S-21663] A button: the phone link or a new mail, through the host's launcher.</summary>
    private void Press(string key)
    {
        if (Acts && _facts.Link(key) is { } link)
        {
            _host.Launcher.OpenContactLink(link.Kind, link.Value);
        }
    }

    /// <summary>[S-1277] A click on the person: write to them, else call them.</summary>
    private void OnTapped(object sender, TappedRoutedEventArgs args)
    {
        if (Acts && _shown is { } person && ContactRules.EnterLink(person) is { } link)
        {
            args.Handled = true;
            _host.Launcher.OpenContactLink(link.Kind, link.Value);
        }
    }

    private void OnRightTapped(object sender, RightTappedRoutedEventArgs args)
    {
        if (_shown is { } person)
        {
            ItemMenu.Show(this, args, ContactMenu.Of(person, _host, Refresh));
        }
    }
}
