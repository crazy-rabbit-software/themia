using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Sdk.Bases.Message;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Message;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>
/// [S-7039] [S-588] Every kit widget's empty and problem states (and the contacts', the tasks', the folder's and the habits'):
/// WR-44, WR-46 (owner, 2026-12-10: "it should not show the individual items anymore. there it should show a separate base
/// design of the error message or of the setup prompt"; a list with nothing to show "New base design too") the message base
/// (<see cref="MessageView"/>) in place of the list, no item drawn: a trouble's glyph, one sentence (several sources' problems
/// in one, "World News and 2 more could not be loaded", the lines its detail and its tooltip), and its one way out: settings ›
/// Accounts when only the user can mend it there ("Account gone", "sign in again", "access not granted"), else the page that
/// widens what the account may read ([S-9919]), else the widget's own (Try again, start a list on this PC). Loading, offline
/// and "nothing on" are quiet and need no action. No account at all is the card's Set up message instead ([S-1862]).
/// </summary>
public sealed partial class KitStatePanel : Grid
{
    private const string Scope = "kit";

    private readonly IWidgetHost _widgetHost;
    private readonly MessageView _message = new();

    public KitStatePanel(IWidgetHost host)
    {
        ArgumentNullException.ThrowIfNull(host);

        _widgetHost = host;
        Children.Add(_message);
    }

    /// <summary>
    /// Show a sentence, as a problem or a plain state, with its one action: the Accounts button when
    /// <paramref name="offerAccounts"/>, else the grant page's when there is one, else the widget's own
    /// (<paramref name="action"/>: its words and what it does). <paramref name="details"/> are the lines behind the sentence.
    /// [S-22533] <paramref name="setup"/>: a step for the user to take, no trouble, its action the accent one; <paramref name="shorter"/>: the
    /// sentence said shorter, longest first ([S-22523]).
    /// </summary>
    public void Show(string message, bool offerAccounts, Uri? grant = null, (string Label, Action Run)? action = null, bool problem = false, IReadOnlyList<string>? details = null, bool setup = false, IReadOnlyList<string>? shorter = null)
        => Show(Stated(message, offerAccounts, grant, action, problem, details, setup, shorter));

    /// <summary>Nothing for the panel to say (the card's Set up message stands in place of the face): nothing drawn.</summary>
    public void ShowFace()
    {
        _message.Hide();
        Visibility = Visibility.Collapsed;
    }

    /// <summary>[S-7040] A kit screen's state: its sentence, as a problem where it is one, with its way out.</summary>
    public void Show(KitScreen screen) => Show(Stated(screen));

    /// <summary>WR-44: a state worked out (its way out included) as the message.</summary>
    public void Show(ItemListState state)
    {
        _message.Show(state);
        Visibility = Visibility.Visible;
    }

    /// <summary>[S-18672] What Try again runs on a load that failed with nothing held (the source's Refresh); null: none offered.</summary>
    public Action? Retry { get; set; }

    /// <summary>
    /// [S-18672] A kit screen as the message's record, its tone by the one rule (<see cref="MessageRules.Of(KitScreen)"/>): no
    /// account, an account gone, a sign-in again or access refused the set-up tone with Accounts; a failed load with nothing held
    /// the problem tone with its way out (the source's own fix, the grant page, else Retry); loading, empty and no match quiet.
    /// </summary>
    public ItemListState Stated(KitScreen screen)
    {
        ArgumentNullException.ThrowIfNull(screen);
        var @case = MessageRules.Of(screen);
        ItemStateAction? fix = screen.Fix is { } own ? new ItemStateAction(own.Label, own.Run) { Glyph = own.Glyph }
            : @case == MessageCase.Problem && Retry is { } retry ? ItemStateAction.Retry(retry)
            : null;
        return Stated(screen.Sentence, screen.OffersAccounts, screen.Grant, fix, MessageRules.Tone(@case), screen.Details) with
        {
            Picture = MessageRules.Picture(screen.Offline),
            Nameless = screen.Nameless,
            Shorter = screen.ShorterIn(Strings.Current),
        };
    }

    public void Hide()
    {
        _message.Hide();
        Visibility = Visibility.Collapsed;
    }

    public void Detach() => _message.Hide();

    /// <summary>Open settings › Accounts, the one place accounts are added and mended.</summary>
    public void OpenAccounts()
    {
        if (!_widgetHost.ShowAccounts())
        {
            Log.Info(Scope, "nothing here opens settings › Accounts");
        }
    }

    /// <summary>
    /// The state with its one way out: Accounts where only the user mends it there ([S-17940]: one word at every width), else
    /// the grant page, else the widget's own.
    /// </summary>
    public ItemListState Stated(string message, bool offerAccounts, Uri? grant = null, (string Label, Action Run)? action = null, bool problem = false, IReadOnlyList<string>? details = null, bool setup = false, IReadOnlyList<string>? shorter = null)
        => Stated(message, offerAccounts, grant, action is { } own ? new ItemStateAction(own.Label, own.Run) : null, setup ? StatusKind.Setup : problem ? StatusKind.Problem : offerAccounts ? StatusKind.Setup : StatusKind.Empty, details) with
        {
            // [S-22523] A sentence of the kind's own: the shared words of its tone under it, never a second instruction; a quiet one may be anything.
            Shorter = shorter ?? (offerAccounts ? [Str.Message_NoAccount.Text()] : problem && !setup ? [Str.Message_Failed.Text()] : []),
        };

    private ItemListState Stated(string message, bool offerAccounts, Uri? grant, ItemStateAction? own, StatusKind tone, IReadOnlyList<string>? details)
    {
        ArgumentNullException.ThrowIfNull(message);
        ItemStateAction? way = offerAccounts ? new ItemStateAction(Str.WidgetUi_AccountsLabel.Text(), OpenAccounts) { Glyph = Glyphs.Contact }
            : grant is { } page ? new ItemStateAction(Str.Kit_GrantPage.Text(), () => OpenGrant(page)) { Shorter = Str.Message_Allow.Text(), Glyph = Glyphs.Shield }
            : own;
        return new ItemListState(tone, message, way, details);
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
