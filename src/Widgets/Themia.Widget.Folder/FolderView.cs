using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml;
using Themia.App.Services.Files;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Folder;

namespace Themia.App.Widgets;

/// <summary>
/// [S-20250] The one view of every file list: a folder, the recent files, a query of files. Which files is its source's
/// (<see cref="FileListSource"/>), what may be done with them its config's (<see cref="FileListConfig.Use"/>).
/// [S-1320] A folder on this PC as a small Windows 11 file browser: list, details, grid or icons;
/// navigation inside the widget or out to Explorer; Explorer's selection, keys, menus and file
/// operations; the real Windows file clipboard; drag out to any app and drop in from Explorer.
/// <para>
/// Split by concern: this file is the lifecycle and navigation (the reading is the source's); <c>.Render</c> draws the
/// ladder ([S-1323]); <c>.Input</c> is pointer, keys, selection and drag and drop; <c>.Commands</c> is
/// the menus and file operations. Every rule with an edge case lives in Core (<see cref="FolderLayout"/>,
/// <see cref="FolderSelection"/>, <see cref="FolderGesture"/>, <see cref="FolderHistory"/>,
/// <see cref="FolderFilter"/>, <see cref="Themia.Core.Files.FileDrops"/>, …) and is tested there.
/// </para>
/// <para>
/// Nothing is ever deleted permanently: Delete asks first and sends to the Recycle Bin through the
/// shell ([S-1330]).
/// </para>
/// </summary>
internal partial class FolderView : Grid, IWidgetView, IWidgetOpens, IWidgetSurfaceAware,
    IWidgetSizeAware, IWidgetKeys, IWidgetContextActions, IWidgetGroundAware, IWidgetInset
{
    /// <inheritdoc />
    public CardOpen? Opens => _source.Opens;

    private const string Scope = "folder";

    /// <summary>[S-2056] A preview's folder as its breadcrumb names it (the sample folder in the temp folder as Robin's); null: the path itself.</summary>
    private (string Real, string Shown)? _crumbAlias = null; // set by a preview alone: the initialiser says so to a Release build

    /// <summary>
    /// The most items one view draws. A folder of fifty thousand files would be fifty thousand rows
    /// of XAML; past this the last row says how many more there are and opens Explorer.
    /// </summary>
    public const int RenderCap = 1000;

    private readonly ItemSelection _selection = new(StringComparer.OrdinalIgnoreCase);
    private readonly FolderGesture _gesture = new();

    /// <summary>[S-20250] Where the files come from.</summary>
    private readonly FileListSource _source;

    private Ticker? _ticker;
    private FileListConfig _config;
    private IWidgetSurface? _surface;
    private bool _detached;

    /// <summary>The scroll offset to restore once the place Back / Forward returned to has drawn ([S-1326]).</summary>
    private double? _restoreScroll;

    /// <summary>[S-6913] What the view asks of the host: the shell's files, menus, clipboard and operations.</summary>
    private readonly IWidgetHost _widgetHost;

    /// <summary>[S-4123] [S-20250] One view for every kind of list of every file list: the config's style picks the layout ([S-6005]), the source the files.</summary>
    /// <param name="config">The kind's defaults, until the widget's own arrives.</param>
    protected FolderView(IWidgetHost host, FileListSource source, FileListConfig config)
    {
        _widgetHost = host;
        _source = source;
        _place = source as FolderSource;
        _config = config;

        BuildChrome();

        // Event-driven: the clipboard changing (a copy here or in another folder widget) redraws the
        // cut dims and what Paste offers.
        _widgetHost.FileClipboard.Changed += OnClipboardChanged;

        _source.Changed += OnChanged;
        _source.Noted += OnNoted;
        _source.Aged += OnAged;
        _source.Busy += SetBusy;
        if (_place is not null)
        {
            _place.Arrived += OnArrived;
        }
    }

    /// <summary>[S-20250] The view of <paramref name="source"/>; one folder's takes drops too.</summary>
    public static FolderView Of(IWidgetHost host, FileListSource source, FileListConfig config)
        => source is FolderSource folder ? new OfPlace(host, folder, config) : new FolderView(host, source, config);

    // ---- lifecycle ------------------------------------------------------------------------------

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _ticker = ticker;
        _guard?.Dispose();
        _guard = ticker.Hold();
        _frame.Attach(_surface);

        _source.Preview = _widgetHost.IsPreview;
        _links.Join(_surface?.Links);
        if (_place is not null)
        {
            // Warm the New menu's template list on the pool, so the first right-click has it.
            _ = _widgetHost.Folders.NewFileTemplatesAsync();
            JoinDriveLinks();
        }

        ApplyConfig(config);
    }

    /// <inheritdoc />
    public void Bind(IWidgetSurface surface)
    {
        _surface = surface;
        PublishTitle();
    }

    /// <inheritdoc />
    public void ApplyGround(WidgetGround ground)
    {
        _frame.Ground = ground;
        if (_bare != (ground == WidgetGround.Transparent))
        {
            _bare = !_bare;
            ShowFace();
            Lay();
        }
    }

    /// <summary>[S-20851] Whether the card draws nothing under the list now (Transparent).</summary>
    private bool _bare;

    /// <summary>
    /// [S-20851] The view takes back no inset of a Transparent card itself: its rows do (<see cref="PlanNow"/>), its icon cells start on the
    /// card's edge and have none.
    /// </summary>
    public ContentInset Inset => ContentInset.None;

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as FileListConfig ?? _config;

        _frame.Show(_config.Head);

        if (_source.Apply(_config))
        {
            _selection.Clear();
            CloseSearch();
        }

        PublishTitle();
        Lay();

        if (!_source.Run(_ticker))
        {
            // Order, hidden items, sizes, columns, the style: all drawn from what is in hand.
            Render();
        }
    }

    /// <summary>[S-24305] The card's: what changed in the folder while nobody sees it is drawn once, when it is in sight again.</summary>
    private Ticker.Guard? _guard;

    private void OnChanged()
    {
        if (_guard is { } guard)
        {
            guard.Run(Render);
        }
        else
        {
            Render();
        }
    }

    public void Detach()
    {
        if (_detached)
        {
            return;
        }

        _detached = true;
        _widgetHost.FileClipboard.Changed -= OnClipboardChanged;
        _frame.Detach();
        _status.Detach();

        _source.Changed -= OnChanged;
        _guard?.Dispose();
        _guard = null;
        _source.Noted -= OnNoted;
        _source.Aged -= OnAged;
        _wait?.Stop();
        _source.Busy -= SetBusy;
        if (_place is not null)
        {
            _place.Arrived -= OnArrived;
        }

        _source.Detach();

        DetachInput();
        ClearItems();
        _driveCard?.Release();
        _links.Leave();
        _fade?.Dispose();
        _fade = null;
        _ticker = null;
    }

    // ---- where the widget is ---------------------------------------------------------------------

    /// <summary>The source as the one folder it is, or null for a list whose files come from several (<see cref="FileListUse.Place"/>).</summary>
    private readonly FolderSource? _place;

    /// <summary>The folder on screen; empty for a list that is no folder.</summary>
    private string CurrentPath => _place?.CurrentPath ?? string.Empty;

    private bool Navigates => _place?.Navigates == true;

    /// <summary>[S-1326] Go to <paramref name="path"/> inside the widget (navigate mode).</summary>
    private void NavigateTo(string path) => _place?.NavigateTo(path, _scroll.VerticalOffset);

    private void GoBack() => _place?.GoBack(_scroll.VerticalOffset);

    private void GoForward() => _place?.GoForward(_scroll.VerticalOffset);

    private void GoUp() => _place?.GoUp(_scroll.VerticalOffset);

    private void GoHome() => _place?.GoHome(_scroll.VerticalOffset);

    /// <summary>A new place: the selection and the search are the old one's.</summary>
    private void OnArrived(double? scroll)
    {
        _restoreScroll = scroll;
        _selection.Clear();
        _counts.Clear();
        CloseSearch();
        PublishTitle();
        Lay();
    }

    /// <summary>[S-1325] What the head says beside the title came or changed, and with it a folder's Git column.</summary>
    private void OnNoted()
    {
        PublishTitle();
        MeasureTable();
        Lay();
        ApplyHeader();
        ShowSearching(_source.Snapshot.Status);
        RefreshGitCells();
    }

    private void SetBusy(bool busy)
    {
        if (_detached)
        {
            return;
        }

        _busy.IsActive = busy;
        _parts.Want(_busy, busy);
    }

    private void OnClipboardChanged()
    {
        if (!_detached)
        {
            RefreshDims();
        }
    }

    /// <summary>[S-18820] The head's title: what is listed.</summary>
    private void PublishTitle() => Head.Title = _source.Title;

    /// <summary>Change the config from the widget itself (a menu, a line button) and save it.</summary>
    private void Edit(Action<FileListConfig> change)
    {
        change(_config);
        _surface?.RequestSave();
        Lay();
        Render();
    }

    /// <summary>The window this widget is drawn in, for shell UI that wants an owner.</summary>
    private nint Window()
    {
        if (XamlRoot?.ContentIslandEnvironment is { } environment)
        {
            return Microsoft.UI.Win32Interop.GetWindowFromWindowId(environment.AppWindowId);
        }

        return 0;
    }

    /// <summary>Whether Shift is held now (for Shift+arrows, which the lease delivers as plain arrows).</summary>
    private static bool ShiftDown() => SelectionInput.ShiftHeld();

    /// <summary>A view of nothing but chrome taps (no keys of its own) still clears its own handlers on Detach.</summary>
    private void DetachInput()
    {
        _scrollContent.PointerPressed -= OnPointerPressed;
        _scrollContent.Tapped -= OnAreaTapped;
        _scrollContent.PointerMoved -= OnPointerMoved;
        _scrollContent.PointerReleased -= OnPointerReleased;
        _scrollContent.PointerCanceled -= OnPointerCanceled;
        _scrollContent.PointerCaptureLost -= OnPointerCanceled;
        _scrollContent.RightTapped -= OnBackgroundRightTapped;
        _scrollContent.DoubleTapped -= OnDoubleTapped;
        _scrollContent.PointerEntered -= OnPointerEntered;
    }

    private void OnPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        // A cut made somewhere else may have ended since the dims were drawn (another app copied).
        RefreshDims();
    }
}
