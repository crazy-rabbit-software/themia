using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Accounts;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Bases.Message;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Contacts;

namespace Themia.App.Widgets;

/// <summary>
/// [S-16973] [S-23670] One person the config picks (owner, 2026-11-23: "contact should get a single too"): the lists' title bar
/// (<see cref="HeadFrame"/>) says who they are and what they do, the body is the ways to reach them as tiles, each pressed anywhere on it, where
/// <see cref="ContactLayout"/> says; no picture and no initials (owner, 2026-12-25). Read through the contacts' one feed. On a card without a tile a
/// click writes to them (else calls them); a right-click shows their menu; no one picked is the card's Set up message ([S-20521]); the one picked no
/// longer there is a message saying so, with the same way to pick another ([S-16973]).
/// </summary>
internal sealed partial class ContactView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetContextActions, IWidgetSizeAware, IWidgetInset, IWidgetGroundAware
{
    private static readonly TimeSpan Poll = TimeSpan.FromMinutes(15);

    private readonly IWidgetHost _host;
    private readonly HeadFrame _frame = new();
    private readonly Body _body;

    /// <summary>[S-20827] The mark of a failed sync, in the title bar or the card's corner.</summary>
    private readonly KitStatus _status;
    private readonly TextRuler _ruler = new();
    private readonly ContactsFeed _feed;
    private readonly OpensLight _opensLight;
    private readonly WidgetLinks _links = new();
    private LinkCard<PersonLink>? _card;
    private IWidgetSurface? _surface;
    private IDisposable? _poll;
    private ContactConfig _config = new();
    private Contact? _shown;
    private ContactFacts _facts = ContactFacts.Waiting(string.Empty);
    private IReadOnlyList<string> _problems = [];
    private bool _offers;
    private WidgetArea _area;

    /// <summary>The title bar's height, 0 where it gave way or is hidden.</summary>
    private double _bar;
    private bool _attached;
    private bool _bare;

    /// <summary>Whether a tile stands: a press is then the tile's, else the card's.</summary>
    private bool _tiled;

    /// <summary>[S-11850] A sample shows one of its people when none is picked.</summary>
    private bool _sample;

    public ContactView(IWidgetHost host)
    {
        _host = host;
        _feed = new ContactsFeed(() => _config);
        _feed.Changed += Render;
        _body = new Body(this);
        _frame.Head.Searchable = false;
        _frame.Head.PhraseFigure = HeadPhrase.NoFigure;
        _frame.Head.ShortTitle = title => title == _facts.Name ? _facts.First : null;
        _frame.Least(() => ContactLayout.Least(_area.Width, _area.Height + FamilySpace.ContentTop), host);
        _frame.BodySized = Stand;
        _frame.Add(_body);
        _frame.Message(_message);
        _status = new KitStatus(host);
        Children.Add(_frame);
        _status.Place(this);
        Tapped += OnTapped;
        RightTapped += OnRightTapped;
        // [S-2045] The card lights where a click on it acts (WR-92): with a person and no tile on it.
        _opensLight = new OpensLight(this, () => Opens && _surface?.EditMode != true);
    }

    private bool Opens => !_tiled && _message.Visibility != Visibility.Visible && _shown is { } person && ContactRules.EnterLink(person) is not null;

    /// <summary>Whether a press does what it says: never while the desktop is arranged, nor in a render or the gallery.</summary>
    private bool Acts => _surface is not { EditMode: true } && !_host.IsPreview;

    private LinkCard<PersonLink> Card => _card ??= new LinkCard<PersonLink>(_links, LinkTopics.HoveredPerson, this);

    /// <summary>[S-20055] What it keeps at its sides it leaves out itself on a transparent card: nothing for the card to take back.</summary>
    public ContentInset Inset => ContentInset.None;

    public IReadOnlyList<WidgetAction> ContextActions => [.. _frame.Actions, new(Glyphs.Refresh, Str.Common_Refresh.Text(), Refresh)];

    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void ApplyGround(WidgetGround ground)
    {
        _bare = ground == WidgetGround.Transparent;
        _frame.Ground = ground;
        _frame.Apart = _bare;
        _body.Again();
    }

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _config = config as ContactConfig ?? new ContactConfig();
        _attached = true;
        _frame.Attach(_surface);
        _frame.Show(_config.Head);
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
        _frame.Show(_config.Head);
        if (_area.IsMeasured)
        {
            Stand(_frame.Size(_area));
        }

        Render();
        _ = _feed.RefreshAsync(force: false);
    }

    public void ApplySize(WidgetArea area)
    {
        _area = area;
        Stand(_frame.Size(area));
    }

    private void Stand(WidgetArea slot)
    {
        _bar = _area.IsMeasured ? Math.Max(0, _area.Height - slot.Height) : 0;
        StandMark();
        _body.Again();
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
        _feed.Stop();
        Card.Release();
        _links.Leave();
        _frame.Detach();
        _opensLight.Detach();
    }

    private void Refresh() => _ = _feed.RefreshAsync(force: true);

    private void OnLanguage(Locale locale)
    {
        _frame.Relabel();
        Render();
    }

    /// <summary>[S-18673] The message in place of the face, and the kit's ways out for it (Accounts, Retry).</summary>
    private readonly MessageView _message = new();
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
            _ways ??= new KitStatePanel(_host) { Retry = Refresh };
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

    /// <summary>The body, or the message in its place.</summary>
    private void Faced(bool face) => _body.Visibility = face ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>[S-16973] The one picked is in no address book any more: that, and the way to pick another ([S-22211]), as the card with no one picked.</summary>
    private void Gone()
    {
        _message.Subject = null;
        _message.Show(new ItemListState(StatusKind.Setup, ContactsStr.Contacts_Gone.Text(), new ItemStateAction(Str.Shell_Setup_Button.Text(), () => _surface?.RequestSetup()) { Glyph = Glyphs.Add })
        {
            Shorter = [ContactsStr.Contacts_Gone_Short.Text(), ContactsStr.Contacts_Gone_Brief.Text(), ContactsStr.Contacts_Setup_Person.Text()],
        });
        Faced(false);
    }

    /// <summary>[S-16973] The person picked; not known yet: why; gone: the message that says so.</summary>
    private void Render()
    {
        if (!_attached)
        {
            return;
        }

        var locale = Strings.Current;
        // [S-3567] The named accounts signed in with contacts switched off say so, not that they are signed out.
        var screen = KitScreens.SwitchedOff(locale, _feed.Screen(locale), _config.AccountIds, [.. _host.AccountsSwitchedOff(HostFeatures.Contacts).Select(a => a.Id)]);
        (_problems, _offers) = ([], screen.OffersAccounts);
        if (Stated(screen))
        {
            _shown = null;
            Show(ContactFacts.Waiting(string.Empty));
            return;
        }

        var ready = screen.Kind == KitScreenKind.Items;
        if (ready && _feed.Held is null)
        {
            ContactsSeen.Last = _feed.People;
        }

        _shown = !ready ? null
            : _config.Person.Length > 0 ? _feed.People.FirstOrDefault(c => c.Id == _config.Person)
            : _sample ? _feed.People.FirstOrDefault(IsSampled) ?? _feed.People.FirstOrDefault() : null;
        if (ContactFacts.Gone(screen.Kind, _feed.Outcomes.Count > 0, _config.Person, _shown is not null))
        {
            Card.Key = null;
            ToolTipService.SetToolTip(this, null);
            Show(ContactFacts.Waiting(string.Empty));
            Gone();
            return;
        }

        if (_shown is { } person)
        {
            _problems = KitFreshness.Lines(locale, _feed.Outcomes, DateTimeOffset.Now);
            Card.Key = LinkKeys.PersonLink(person.Email, person.Name);
            Show(ContactFacts.Of(person));
            ToolTipService.SetToolTip(this, string.Join(Environment.NewLine,
                new[] { person.Name, _facts.Roles.FirstOrDefault(), person.Phone }.Concat(person.OtherPhones).Append(person.Email).Concat(person.OtherEmails)
                    .Concat(_problems).Where(t => !string.IsNullOrWhiteSpace(t))));
        }
        else
        {
            // An address book that did not answer may be the one they are in: that is why, not that they are gone.
            Card.Key = null;
            Show(ContactFacts.Waiting(!ready ? screen.Sentence : KitFreshness.Lines(locale, _feed.Outcomes, DateTimeOffset.Now).FirstOrDefault() ?? ContactsStr.Contacts_Pick.Text(locale)));
            ToolTipService.SetToolTip(this, _facts.Why);
        }
    }

    /// <summary>[S-23670] The title bar and the body for <paramref name="facts"/>: who they are, else what the widget is.</summary>
    private void Show(ContactFacts facts)
    {
        _facts = facts;
        _frame.Head.Title = facts.Name.Length > 0 ? facts.Name : ContactsStr.Contacts_Single_Label.Text();
        _frame.Head.Phrase = facts.Roles.Count > 0 ? new ItemFact(facts.Roles[0]) : null;
        _frame.Head.Overview([.. facts.Roles.Select(r => (IReadOnlyList<MeterRun>)[new MeterRun(r, MeterStep.Caption, ColourRole.TextSecondary)])]);
        StandMark();
        _body.Again();
    }

    /// <summary>[S-20827] Without a title bar the mark of a failed sync stands in the card's corner, the texts beside it.</summary>
    private void StandMark()
    {
        var own = _problems.Count > 0 && _bar <= 0;
        var room = !own || !_area.IsMeasured || ContactLayout.MarkRoom(_area.Width) > 0;
        _status.Show(room ? _problems : [], busy: false, offersAccounts: _problems.Count > 0 && _offers);
        if (own)
        {
            KitStatus.Holds(_frame, true);
        }

        _status.StandAt(own ? FamilySpace.S1 - FamilySpace.ContentTop : null, own ? 1 : null);
    }

    /// <summary>[S-23671] The body: the parts put where the layout says; a part it leaves out is not drawn.</summary>
    private sealed partial class Body(ContactView owner) : PlacedPanel
    {
        private readonly Dictionary<ContactSlot, TextBlock> _texts = [];
        private readonly Dictionary<ContactLinkKind, ContactTile> _tiles = [];
        private readonly FontIcon _glyph = Family.Glyph(string.Empty);

        public new void Again() => base.Again();

        protected override void Lay(double width, double height)
        {
            var mark = owner._problems.Count > 0 && owner._bar <= 0 ? ContactLayout.MarkRoom(width) : 0;
            var spots = ContactLayout.Fit(owner._facts, new MeterRoom(width, height + owner._bar, owner._bar, Edgeless: owner._bare), owner._ruler.Wide, mark);
            owner._tiled = spots.Any(s => s.Slot == ContactSlot.Tile);
            foreach (var spot in spots)
            {
                Put(spot.Slot switch { ContactSlot.Tile => Tile(spot), ContactSlot.Glyph => Glyph(spot), _ => Words(spot) }, spot.Box);
            }
        }

        private Button Tile(ContactSpot spot)
        {
            if (!_tiles.TryGetValue(spot.Way!.Kind, out var tile))
            {
                _tiles[spot.Way.Kind] = tile = new ContactTile(owner.Press);
            }

            tile.Show(spot);
            return tile.Root;
        }

        private FontIcon Glyph(ContactSpot spot)
        {
            (_glyph.Glyph, _glyph.FontSize, _glyph.Width, _glyph.Height) = (spot.Glyph, spot.Box.Width, spot.Box.Width, spot.Box.Width);
            _glyph.IsHitTestVisible = false;
            return _glyph;
        }

        private TextBlock Words(ContactSpot spot)
        {
            if (!_texts.TryGetValue(spot.Slot, out var text))
            {
                _texts[spot.Slot] = text = Family.Text(spot.Step);
                text.IsHitTestVisible = false;
                text.TextWrapping = TextWrapping.NoWrap;
                text.TextTrimming = TextTrimming.CharacterEllipsis;
            }

            Family.Step(text, spot.Step);
            text.Text = spot.Text;
            text.Foreground = Family.Brush(spot.Role);
            text.TextAlignment = spot.Middle ? TextAlignment.Center : spot.AtEnd ? TextAlignment.Right : TextAlignment.Left;
            return text;
        }
    }

    /// <summary>[S-23672] A tile: the phone link or a new mail, through the host's launcher.</summary>
    private void Press(ContactWay way)
    {
        if (Acts && way.Works)
        {
            _host.Launcher.OpenContactLink(way.Kind, way.Value);
        }
    }

    /// <summary>[S-1277] A click on a card without a tile: write to them, else call them.</summary>
    private void OnTapped(object sender, TappedRoutedEventArgs args)
    {
        if (Acts && Opens && _shown is { } person && ContactRules.EnterLink(person) is { } link)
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
