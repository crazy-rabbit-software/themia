using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Mail;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Items;
using Themia.Widget.Email;
using Themia.Sdk;

namespace Themia.App.Widgets;

/// <summary>
/// [S-540] Recent mail from the accounts signed in to Themia: Microsoft (Graph), Google (Gmail) and
/// IMAP, merged into one list.
/// <para>
/// A kit view ([S-6421]) on the item base ([S-16971], <see cref="ItemKit"/>): the host's one
/// <see cref="App.Services.Mail.IMailSource"/> read through <see cref="MailKitSource"/>, the kit's screens and state panel
/// ([S-7040]) and the one stale rule ([S-7042]), every message an item in the config's arrangement, under the head ([S-18840],
/// root [S-18800]: the list's title and its search icon, which searches the messages by sender and subject). Fetching, the cadence
/// and the back-off are the service's ([S-546]). A click opens a message, right-click offers what its account allows
/// ([S-544]), Delete deletes it where it may. A click anywhere else on the card opens nothing ([S-2043], WR-113).
/// </para>
/// </summary>
internal sealed partial class EmailView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetContextActions, IWidgetSizeAware, IWidgetKeys, IWidgetGrounds
{
    private const string Scope = "email-widget";

    /// <summary>Only the relative times ("4m") move between fetches; the feed itself is pushed.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromMinutes(1);

    private readonly IWidgetHost _widgetHost;
    private readonly KitBinding _binding;

    /// <summary>[S-18840] The head on the card's top edge.</summary>
    private readonly HeadView _head = new();

    private MailKitSource? _source;
    private Ticker? _ticker;
    private IWidgetSurface? _surface;
    private EmailConfig _config = new();

    public EmailView(IWidgetHost host)
    {
        _widgetHost = host;
        var kit = new ItemKit(host, (item, now) => MailSpec.Base(item, Themia.Sdk.Parts.PartRules.Shows(_config, EmailDetail.Preview), now, Strings.Current), MailSpec.Parts, () => _config)
        {
            CanOpen = () => _surface is not { EditMode: true } && !host.IsPreview,
        };
        kit.List.PartTitle = MailSpec.PartName;
        kit.List.GroundsChanged += () => GroundsChanged?.Invoke();
        _binding = new KitBinding(host, MailSpec.Spec(() => _config.Folder), Glyphs.Mail, ActionsOf, Handle)
        {
            Arranged = kit,
            Decorate = LinkRow,
            Redrawing = ForgetRows,
        };

        // [S-18840] The head on the card's top edge, the messages right under it; its search finds them by sender and subject
        // as typed (root [S-18805]); Enter or Down puts the cursor on the first found.
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        ListEdge.Apply(_head);
        _head.Searched += query => _binding.Query = query;
        _head.PickFirst = () => kit.List.Point(0);
        _head.Keys = on => _surface?.RequestTextInput(on);
        _head.Renames = Rename;
        _head.Over(kit.List);
        kit.List.Margin = default;
        kit.List.TakesStatus = false;
        HeadView.Under(_binding.State);
        SetRow(_binding.Face, 1);
        SetRow(_binding.State, 1);

        Children.Add(_head);
        Children.Add(_binding.Face);
        Children.Add(_binding.State);
        Strings.Changed += OnLanguage;
        Retitle();

        // [S-12481] The sources' state in the head before its search icon; compose is the card menu's ([S-558]).
        _binding.Status.Place(this);
    }

    /// <inheritdoc />
    public event Action? GroundsChanged;

    /// <summary>[S-20054] Transparent, its items stand apart as cards of their own.</summary>
    public void ApplyGround(WidgetGround ground) => _binding.Arranged!.List.Ground = ground;

    /// <summary>[S-16640] While they stand apart, every message's box (under the head).</summary>
    public IReadOnlyList<Themia.Core.Geometry.DipRect>? Grounds
        => _binding.Arranged!.List.ViewGrounds?.Select(r => r with { Y = r.Y + _head.Height + _head.Margin.Top }).ToList();

    /// <summary>[S-18840] The head's title: the user's, else the kind's word.</summary>
    private static string DefaultTitle => EmailStr.WidgetsA_Catalog_Mail_Label.Text();

    private void Retitle() => _head.Title = HeadLayout.Title(_config.Title, DefaultTitle);

    private void OnLanguage(Locale locale)
    {
        _head.Relabel();
        Retitle();
    }

    /// <summary>[S-18840] The title renamed in place (root [S-18802]): kept on Enter or a click elsewhere, Escape takes it back.</summary>
    private void Rename()
        => _head.Rename(HeadLayout.Title(_config.Title, DefaultTitle), kept =>
        {
            if (kept is not null && !_widgetHost.IsPreview)
            {
                Edit(c => c.Title = HeadLayout.CleanTitle(kept, DefaultTitle));
            }

            Retitle();
        }, takeKeys: !_widgetHost.IsPreview);

    public void Bind(IWidgetSurface surface)
    {
        _surface = surface;
    }

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _ticker = ticker;
        _config = config as EmailConfig ?? new EmailConfig();
        _binding.Arranged!.List.Cells = _config.Cells();
        Retitle();
        UseSource(new MailKitSource(_widgetHost.Mail, () => _config, () => [.. _widgetHost.AccountsSwitchedOff(HostFeatures.Mail).Select(a => a.Id)]));
        _links.Join(_surface?.Links);
        _binding.Attach(ticker, _source!, _config, Tick);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as EmailConfig ?? new EmailConfig();
        _binding.Arranged!.List.Cells = _config.Cells();
        Retitle();

        if (_source is not null)
        {
            _binding.Apply(_source, _config, Tick, show: true);
        }
    }

    /// <summary>The source the binding reads; the old one lets go of its feed.</summary>
    private void UseSource(MailKitSource source)
    {
        _source?.Dispose();
        _source = source;
    }

    /// <inheritdoc />
    public void ApplySize(WidgetArea area)
    {
        _head.Band = HeadLayout.Height(area.Grid(XamlRoot?.RasterizationScale ?? 1));
        _binding.Size(area);
    }

    /// <summary>[S-1288] [S-7020] A key from the shell's keyboard lease: the kit's list's one key map.</summary>
    public bool HandleKey(WidgetKey key) => _binding.HandleKey(key);

    // -----------------------------------------------------------------------------------------
    // Actions
    // -----------------------------------------------------------------------------------------

    /// <summary>[S-544] A row's actions, read fresh for every menu: what its account allows.</summary>
    private IReadOnlyList<KitAction> ActionsOf(KitItem item)
        => _source?.Message(item.Id) is { } message ? MailSpec.Actions(message, _source.CanChange(message)) : [];

    /// <summary>Carry out what only Mail knows: open, reply and the changes ([S-7013]); a refusal is a header note.</summary>
    private void Handle(KitItem item, KitAction action)
    {
        if (_source is not { } source || source.Message(item.Id) is not { } message)
        {
            return;
        }

        switch (action.Id)
        {
            case MailSpec.OpenId when !source.Open(message):
                source.Problem(message.Provider == Themia.Core.Accounts.HostProviders.Imap
                    ? EmailStr.WidgetsB_Email_ImapNoWebPage.Text()
                    : EmailStr.WidgetsB_Email_CouldNotOpen.Text());
                return;

            case MailSpec.ReplyId when !source.Reply(message):
                source.Problem(EmailStr.WidgetsB_Email_NoReplyAddress.Text());
                return;
        }

        if (MailSpec.Change(action.Id) is { } change)
        {
            Change(message, change);
        }
    }

    private async void Change(MailMessage message, MailChange change)
    {
        if (_source is not { } source)
        {
            return;
        }

        try
        {
            if (await source.ChangeAsync(message, change).ConfigureAwait(true) is { } problem)
            {
                source.Problem(problem);
            }
        }
        catch (Exception ex)
        {
            // async void from a menu click: nothing above this may see an exception.
            Log.Error(Scope, $"{change} failed", ex);
            source.Problem(Str.WidgetsB_Email_ChangeFailed.Text());
        }
    }

    /// <summary>[S-558] Start a new message from <paramref name="account"/>; a refusal is a header note.</summary>
    private void Compose(MailAccount account)
    {
        if (_source is { } source && !source.Compose(account))
        {
            source.Problem(EmailStr.WidgetsB_Email_CouldNotCompose.Text());
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<WidgetAction> ContextActions
    {
        get
        {
            // [S-542] Refresh (with the list's age, [S-559]) and the folder (which mail, not how it
            // looks), the current one checked; [S-558] a new email, from each account read.
            // [S-1746] The view and the order are how the widget looks: they are in its settings only.
            var actions = new List<WidgetAction>(_binding.CardActions) { new(Glyphs.Rename, Str.Common_Rename.Text(), Rename) };

            var writers = _source?.Targets ?? [];
            foreach (var account in writers)
            {
                actions.Add(new(Glyphs.MailCompose, writers.Count == 1
                    ? EmailStr.WidgetsB_Email_Compose.Text()
                    : EmailStr.WidgetsB_Email_ComposeFrom.Format(("account", account.Label)), () => Compose(account)));
            }

            foreach (var folder in EmailFolders.Listable)
            {
                actions.Add(new(_config.Folder == folder ? Glyphs.Done : FolderGlyph(folder), folder.Label(), () => Edit(c => c.Folder = folder)));
            }

            return actions;
        }
    }

    internal static string FolderGlyph(MailFolder folder) => folder switch
    {
        MailFolder.Sent => Glyphs.Send,
        MailFolder.Drafts => Glyphs.Edit,
        MailFolder.Deleted => Glyphs.Delete,
        MailFolder.Junk => Glyphs.Junk,
        _ => Glyphs.Mail,
    };

    /// <summary>Change this widget's own config from its menu or header, save it, and redraw.</summary>
    private void Edit(Action<EmailConfig> change)
    {
        change(_config);
        _surface?.RequestSave();
        ApplyConfig(_config);
    }

    public void Detach()
    {
        Strings.Changed -= OnLanguage;
        _head.EndRename(null);
        _head.CloseSearch();
        _binding.Dispose();
        _links.Leave();
        Messages.Clear();
        _source?.Dispose();
        _source = null;
        _ticker = null;
    }
}
