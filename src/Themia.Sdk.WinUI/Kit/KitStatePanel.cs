using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.App.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>
/// [S-7039] [S-588] Every kit widget's empty and problem states (and the calendar's agenda, the contacts', the tasks', the
/// folder's and the habits'): the list's own rows kept as placeholders (<see cref="EmptyRows"/>, at the list's pitch,
/// <see cref="RowPitch"/>), as many as the card reaches, the first carrying the state ([S-16959], WR-41: "Inside first item"):
/// the widget's glyph in its lead (in the caution role for a problem), "--" its name, one sentence its detail line (several
/// sources' problems in one, "World News and 2 more could not be loaded", every line in its tooltip) and at its end its one
/// way out as the button an item's action stands in: settings › Accounts when only the user can mend it there ("Account
/// gone", "sign in again", "access not granted"), else the page that widens what the account may read ([S-9919]), else the
/// widget's own (Try again, start a list on this PC); else "--". Loading, offline and "nothing on" need no action. No
/// account at all is the card's Set up row instead ([S-1862]).
/// <para>
/// [S-12835] [S-17940] One face at every size of the range (WR-10, WR-18): the first row says why at every height, a card of
/// one row's height shows that one row; nothing else appears, goes or re-words with the card's size, only how many rows show.
/// No row of its own for the reason (WR-30, WR-41). A view that draws its own face under its state (the calendar's month) is
/// no list: it says the state worked out here (<see cref="Stated(KitScreen)"/>) in a Status block row of its own.
/// </para>
/// </summary>
public sealed partial class KitStatePanel : Grid
{
    private const string Scope = "kit";

    private readonly IWidgetHost _widgetHost;
    private readonly string _glyph;
    private readonly EmptyRows _empty;

    public KitStatePanel(string glyph, IWidgetHost host)
    {
        ArgumentNullException.ThrowIfNull(glyph);
        ArgumentNullException.ThrowIfNull(host);

        _widgetHost = host;
        _glyph = glyph;

        // [S-12815] The rows stand from the card's top edge, as the list's own would.
        _empty = new EmptyRows(host) { Margin = ListEdge.Margin };
        Children.Add(_empty);
    }

    /// <summary>
    /// [S-12835] The pitch of the list's rows the face keeps (unset: a one-line row's whole cells). [S-14810] [S-17941] Every row
    /// at that one size, the first saying why among them.
    /// </summary>
    public double RowPitch
    {
        get => _empty.Pitch;
        set => _empty.Pitch = value;
    }

    /// <summary>
    /// [S-14811] The first row's own height where it stands in another row's place than the list's first (a check list's add
    /// row: a row of one line, the card being its rows and that row); unset (NaN): the list's pitch.
    /// </summary>
    public double LineHeight
    {
        get => _empty.FirstHeight;
        set => _empty.FirstHeight = value;
    }

    /// <summary>
    /// Show a sentence, as a problem or a plain state, in the first row, with its one action: the Accounts button when
    /// <paramref name="offerAccounts"/>, else the grant page's when there is one, else the widget's own
    /// (<paramref name="action"/>: its words and what it does). <paramref name="details"/> are the lines behind the sentence,
    /// for its tooltip.
    /// </summary>
    public void Show(string message, bool offerAccounts, Uri? grant = null, (string Label, Action Run)? action = null, bool problem = false, IReadOnlyList<string>? details = null)
    {
        _empty.Show(_glyph, Stated(message, offerAccounts, grant, action, problem, details));
        Visibility = Visibility.Visible;
    }

    /// <summary>
    /// [S-12835] Nothing for the panel to say (the card's compact Set up line says it over the face): the list's rows alone,
    /// placeholders, from the card's top edge as the list's own would stand.
    /// </summary>
    public void ShowFace()
    {
        _empty.Show(_glyph, null);
        Visibility = Visibility.Visible;
    }

    /// <summary>[S-7040] A kit screen's state: its sentence, as a problem where it is one, with its way out.</summary>
    public void Show(KitScreen screen) => Show(Stated(screen));

    /// <summary>[S-16959] A state worked out (its way out included) in the first row.</summary>
    private void Show(ItemListState state)
    {
        _empty.Show(_glyph, state);
        Visibility = Visibility.Visible;
    }

    /// <summary>
    /// [S-16959] A kit screen as the list's state, for a list that draws it in its own first item (a kit list on the item base,
    /// <see cref="KitBinding.Arranged"/>): the widget's glyph, the sentence, the problem role, its way out and its lines.
    /// </summary>
    public ItemListState Stated(KitScreen screen)
    {
        ArgumentNullException.ThrowIfNull(screen);
        var problem = screen.Kind is KitScreenKind.Problem or KitScreenKind.AccountsGone or KitScreenKind.SignInRequired or KitScreenKind.Forbidden;
        return Stated(screen.Sentence, screen.OffersAccounts, screen.Grant, screen.Fix is { } fix ? (fix.Label, fix.Run) : null, problem, screen.Details);
    }

    public void Hide() => Visibility = Visibility.Collapsed;

    public void Detach() => _empty.Show(_glyph, null);

    /// <summary>Open settings › Accounts, the one place accounts are added and mended.</summary>
    public void OpenAccounts()
    {
        if (!_widgetHost.ShowAccounts())
        {
            Log.Info(Scope, "nothing here opens settings › Accounts");
        }
    }

    /// <summary>
    /// The state with its one way out: Accounts where only the user mends it there ([S-17940]: one word at every width, nothing
    /// re-words with the card's size), else the grant page, else the widget's own. A face that is no list says it in its own
    /// Status block row (<see cref="StatusBlock.Show(ItemListState)"/>: the calendar's month, [S-12832]).
    /// </summary>
    public ItemListState Stated(string message, bool offerAccounts, Uri? grant = null, (string Label, Action Run)? action = null, bool problem = false, IReadOnlyList<string>? details = null)
    {
        ArgumentNullException.ThrowIfNull(message);
        ItemStateAction? way = offerAccounts ? new ItemStateAction(Str.WidgetUi_AccountsLabel.Text(), OpenAccounts)
            : grant is { } page ? new ItemStateAction(Str.Kit_GrantPage.Text(), () => OpenGrant(page))
            : action is { } own ? new ItemStateAction(own.Label, own.Run)
            : null;
        return new ItemListState(problem ? StatusKind.Problem : StatusKind.Empty, _glyph, message, way, details);
    }

    /// <summary>[S-9919] The grant page, through the host's one launcher; a preview opens nothing.</summary>
    private void OpenGrant(Uri page)
    {
        if (!_widgetHost.IsPreview)
        {
            _widgetHost.Launcher.Open(page.AbsoluteUri);
        }
    }
}
