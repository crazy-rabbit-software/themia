using Microsoft.UI;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Input;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Themia.App.Interop;
using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Windows.Graphics;
using Themia.Core.Storage;

namespace Themia.App.Shell;

/// <summary>
/// [S-1411]..[S-1414] The app-layout editor (original <c>LayoutEditor.tsx</c>): one window for the
/// whole app, opened on demand from a layout's item menu or its properties-menu line, styled like
/// a Windows 11 Settings page: Mica, the tall title bar, a page title, rows on cards. Themia's one
/// window: its own settings are the edit bar's menus ([S-3520]).
/// <para>
/// The page is a name row and a picture of the display: panes that split side by side or one
/// above the other and dividers that drag (5–95 %), <see cref="LayoutPicture"/>. Under it stands what
/// the pane chosen in the picture opens — an app from the Start menu, a web address, a file or a
/// folder (original S-60). [S-20485] All of it is one <see cref="PageView"/>, so every input is the
/// one the settings pages have.
/// </para>
/// <para>
/// <b>It never holds the layout.</b> It holds the item's id and finds the item in the host's state
/// for every edit, writing through <see cref="AppHost.Mutate"/> — the one write path — so an undo,
/// an import or the widget being deleted can never leave it editing a copy nobody sees. If the item
/// goes, the page says so.
/// </para>
/// </summary>
internal sealed class LayoutEditorWindow
{
    private const string Scope = "layout-editor";

    private readonly AppHost _host;
    private readonly Window _window = new();
    private readonly Grid _root = new();
    private readonly Grid _titleBar = new() { Height = ShellMetrics.Window.TitleBar };
    private readonly TextBlock _caption = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(FamilySpace.S4, 0, 0, 0) };
    private readonly TextBlock _title = new() { Margin = new Thickness(0, FamilySpace.S1, 0, FamilySpace.S1) };
    private readonly TextBlock _note;
    private readonly Button _done = new() { HorizontalAlignment = HorizontalAlignment.Right };
    private readonly StackPanel _page = new() { Spacing = FamilySpace.S1, MaxWidth = ShellMetrics.Window.PageMaxWidth };
    private readonly InfoBar _gone = new()
    {
        Severity = InfoBarSeverity.Warning,
        IsClosable = false,
    };

    /// <summary>The page of settings: the name, the picture, the chosen pane's rows ([S-20485]).</summary>
    private readonly PageView _view;

    /// <summary>The page's drawings after a change, each posted: never inside the event that asked ([S-2346]).</summary>
    private readonly FlyoutRedraws _redraws;

    private readonly LayoutPicture _picture;

    /// <summary>The source chosen for an empty pane (choosing another clears what it opened, S-60).</summary>
    private readonly Dictionary<string, LayoutSource> _paneSource = new(StringComparer.Ordinal);

    private string? _itemId;

    /// <summary>[S-20486] The pane chosen in the picture; one the layout no longer has is the first.</summary>
    private string? _pane;

    private bool _closed;
    private Task<IReadOnlyList<InstalledApp>>? _apps;

    public LayoutEditorWindow(AppHost host)
    {
        _host = host;
        _note = Fluent.Text(FamilyType.Caption, "TextFillColorSecondaryBrush");
        _note.TextWrapping = TextWrapping.Wrap;
        _picture = new LayoutPicture(DisplayShape(), () => Target()?.Item.Layout is { } layout ? (layout, AppLayoutPane.Chosen(layout, _pane).Id) : null, Choose, Edit);
        _view = new PageView(Model);
        _redraws = new FlyoutRedraws(_root.DispatcherQueue, Draw);
        BuildChrome();
        ConfigureWindow();
        _host.StateChanged += OnStateChanged;
        Strings.Changed += OnLanguage;
    }

    /// <summary>Raised once, when the window has closed.</summary>
    public event Action? Closed;

    /// <summary>Show the editor on an item, bringing the window forward (and retargeting it, S-58).</summary>
    public void Show(string itemId)
    {
        if (_closed)
        {
            return;
        }

        if (_itemId != itemId)
        {
            _paneSource.Clear();
            _pane = null;
        }

        _itemId = itemId;
        Draw();
        _window.Activate();
    }

    public void Close() => _window.Close();

#if DEBUG
    /// <summary>The window, for the debug render (<c>--render layout-editor</c>).</summary>
    internal Window DebugWindow => _window;

    /// <summary>The content root, for the debug render.</summary>
    internal FrameworkElement DebugRoot => _root;

    /// <summary>Retarget without activating, for the debug render.</summary>
    internal void DebugShow(string itemId)
    {
        _itemId = itemId;
        Draw();
    }

    /// <summary>[S-20486] The last pane chosen, as a click in the picture chooses it.</summary>
    internal void DebugChooseLast()
    {
        if (Target()?.Item.Layout is { } layout)
        {
            Choose(LayoutTree.Panes(layout)[^1].Id);
        }
    }

    /// <summary>[S-20485] The chosen pane's Opens standing open; false where its row is not on the page.</summary>
    internal bool DebugOpenKinds()
        => Target()?.Item.Layout is { } layout && _view.Open(["pane", AppLayoutPane.KindKey(AppLayoutPane.Chosen(layout, _pane))]);
#endif

    // ---- chrome -----------------------------------------------------------------------------------

    private void BuildChrome()
    {
        _root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var icon = new Image
        {
            Width = FamilyShape.Icon,
            Height = FamilyShape.Icon,
            Margin = new Thickness(FamilySpace.S4, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Source = new BitmapImage
            {
                DecodePixelType = DecodePixelType.Logical,
                DecodePixelWidth = (int)FamilyShape.Icon,
                UriSource = new Uri(Path.Combine(AppContext.BaseDirectory, "Assets", "themia-logo.png")),
            },
        };

        Fluent.ApplyStyle(_caption, "CaptionTextBlockStyle");

        _titleBar.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Children = { icon, _caption } });

        _gone.IsOpen = false;
        Fluent.ApplyStyle(_title, "TitleTextBlockStyle");
        Fluent.ApplyStyle(_done, "AccentButtonStyle");
        _done.Click += (_, _) => Close();

        // The page's own gutters stand outside the column, so its cards line up with the title.
        _view.Margin = new Thickness(-ShellMetrics.Flyout.Gutter, 0, -ShellMetrics.Flyout.Gutter, 0);
        _view.BringIntoView += element => element.StartBringIntoView(new BringIntoViewOptions { AnimationDesired = Motion.SystemMotion.AnimationsEnabled });

        Say();
        _page.Children.Add(_title);
        _page.Children.Add(_note);
        _page.Children.Add(_gone);
        _page.Children.Add(_view);
        _page.Children.Add(_done);

        var scroll = new ScrollViewer
        {
            Content = new Border { Child = _page, Padding = new Thickness(ShellMetrics.Window.PageInset, FamilySpace.S2, ShellMetrics.Window.PageInset, ShellMetrics.Window.PageInset) },
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        };

        Grid.SetRow(_titleBar, 0);
        Grid.SetRow(scroll, 1);
        _root.Children.Add(_titleBar);
        _root.Children.Add(scroll);

        // [S-1411] Escape closes: what is open on the page first ([S-2327]), then the window, as the original's did.
        _root.KeyDown += (_, e) =>
        {
            if (e.Key == Windows.System.VirtualKey.Escape)
            {
                if (!_view.Back())
                {
                    Close();
                }

                e.Handled = true;
            }
        };

        _window.Content = _root;
    }

    /// <summary>The window's own words, in the language in force.</summary>
    private void Say()
    {
        _caption.Text = Str.Shortcut_ChipLayout.Text();
        _window.Title = Str.Shortcut_ChipLayout.Text();
        _title.Text = Str.WidgetsC_Shortcuts_LayoutEditor_Title.Text();
        _note.Text = Str.WidgetsC_Shortcuts_LayoutEditor_Note.Text();
        _gone.Title = Str.WidgetsC_Shortcuts_LayoutEditor_Gone_Title.Text();
        _gone.Message = Str.WidgetsC_Shortcuts_LayoutEditor_Gone_Message.Text();
        _done.Content = Str.Common_Done.Text();
    }

    /// <summary>The language changed: the window's words, then the page's (its rows are built again).</summary>
    private void OnLanguage(Locale locale)
    {
        if (_closed)
        {
            return;
        }

        Say();
        _redraws.Ask();
    }

    private void ConfigureWindow()
    {
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(_window);
        var dpi = Win32.GetDpiForWindow(hwnd);
        var scale = dpi > 0 ? dpi / 96.0 : 1.0;

        // Tall enough for the picture and the chosen pane's rows under it, where the display is.
        var tall = (int)Math.Round(ShellMetrics.LayoutEditor.WindowHeight * scale);
        _window.AppWindow.Resize(new SizeInt32((int)Math.Round(ShellMetrics.LayoutEditor.WindowWidth * scale), Math.Min(tall, Work()?.Height ?? tall)));

        AppIcon.Apply(_window.AppWindow);

        // [S-24781] Windows 10 has no Mica: the window stands on the plain ground Mica is made to look like.
        if (MicaController.IsSupported())
        {
            _window.SystemBackdrop = new MicaBackdrop();
        }

        _window.ExtendsContentIntoTitleBar = true;
        _window.SetTitleBar(_titleBar);
        _window.AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;

        ApplyTheme();

        _window.Closed += (_, _) =>
        {
            _closed = true;
            _host.StateChanged -= OnStateChanged;
            Strings.Changed -= OnLanguage;
            _redraws.Reset();
            _view.Close();
            Closed?.Invoke();
        };
    }

    /// <summary>The primary display's work area; null when it cannot be read.</summary>
    private static RectInt32? Work()
    {
        try
        {
            return DisplayArea.Primary.WorkArea;
        }
        catch (Exception ex)
        {
            Log.Warn(Scope, "could not read the primary display's shape", ex);
            return null;
        }
    }

    /// <summary>[S-1412] The picture has the shape of the display a layout usually opens on; 16:9 when it cannot be read.</summary>
    private static double DisplayShape()
        => Work() is { Height: > 0 } work ? Math.Clamp((double)work.Width / work.Height, 1.2, 2.6) : 16.0 / 9;

    private void ApplyTheme()
    {
        _root.RequestedTheme = DesignApplier.Theme;
        _root.Background = _window.SystemBackdrop is null ? ShellBrush.Of(ShellRole.CardBase) : null;

        try
        {
            _window.AppWindow.TitleBar.PreferredTheme = DesignApplier.IsDark ? TitleBarTheme.Dark : TitleBarTheme.Light;
        }
        catch (Exception ex)
        {
            Log.Warn(Scope, "could not theme the caption buttons", ex);
        }
    }

    // ---- state ------------------------------------------------------------------------------------

    private void OnStateChanged(StateChange change)
    {
        if (_closed)
        {
            return;
        }

        ApplyTheme();
        _redraws.Ask();
    }

    private (ViewWidget Widget, IAppLayoutItem Item)? Target() => _itemId is null ? null : _host.FindAppLayout(_itemId);

    /// <summary>Draw the page for the item as it is now: every card that reads the same stays as it stands ([S-2361]).</summary>
    private void Draw()
    {
        _gone.IsOpen = Target()?.Item.Layout is null;
        _view.Show();
    }

    /// <summary>The page: the name, the picture of the panes, and what the chosen one opens ([S-20485]); empty when the item is gone.</summary>
    private PageModel Model()
    {
        if (Target() is not var (_, item) || item.Layout is not { } layout)
        {
            return new PageModel(Scope, []);
        }

        var pane = AppLayoutPane.Chosen(layout, _pane);
        var source = pane.Assignment?.Source ?? _paneSource.GetValueOrDefault(pane.Id, LayoutSource.App);
        var id = pane.Id;
        var edits = new AppLayoutPaneEdits(kind => Assign(id, kind, null), next => Assign(id, source, next), AppsAsync, (folder, chosen) => _ = PickAsync(folder, chosen));
        var name = new SettingsAsk("name", Str.Connect_Field_Name.Text(), Glyphs.Rename, Str.Shortcut_ChipLayout.Text(), item.Label, static _ => null, SetName) { AllowEmpty = true };
        var panes = Str.WidgetsC_Shortcuts_LayoutEditor_Panes.Format(("apps", LayoutPlan.Summary(layout)));
        return new PageModel(Scope,
        [
            new PageSection("general", Str.Common_General.Text(), [PageRows.Of(name) with { Caption = Str.WidgetsC_Shortcuts_LayoutEditor_Name_Desc.Text() }]),
            new PageSection("panes", panes, [new PageRow("panes/picture", SettingsRowKind.Preview) { Text = panes, Picker = Picture }]),
            new PageSection("pane", AppLayoutPane.Title(pane), [.. AppLayoutPane.Lines(pane, source, edits).Select(line => PageRows.Of(line))]),
        ]);
    }

    /// <summary>[S-20486] A pane clicked in the picture: its rows stand under it.</summary>
    private void Choose(string pane)
    {
        _pane = pane;
        _redraws.Ask();
    }

    /// <summary>The picture as the layout is now: one for the window, whatever the page draws again.</summary>
    private LayoutPicture Picture()
    {
        _picture.Refresh();
        return _picture;
    }

    /// <summary>[S-1413] What the pane opens now; another kind of thing, or nothing, clears it and keeps the kind.</summary>
    private void Assign(string pane, LayoutSource source, LayoutAssignment? next)
    {
        _paneSource[pane] = source;
        Edit(root => LayoutTree.Assign(root, pane, next) ? root : null);
    }

    /// <summary>Change the item's layout through the host's one write path, then redraw.</summary>
    private void Edit(Func<LayoutNode, LayoutNode?> change)
    {
        if (Target() is not var (_, item) || item.Layout is not { } layout)
        {
            _redraws.Ask();
            return;
        }

        _host.Mutate(_ =>
        {
            if (change(layout) is { } next)
            {
                item.Layout = next;
            }
        });

        _redraws.Ask();
    }

    private void SetName(string name)
    {
        if (Target() is var (_, item) && name != item.Label)
        {
            _host.Mutate(_ => item.Label = name);
        }
    }

    /// <summary>[S-20485] The shell's file or folder picker, owned by this window; nothing happens when it is cancelled.</summary>
    private async Task PickAsync(bool folder, Action<string> chosen)
    {
        try
        {
            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(_window);
            string? path;
            if (folder)
            {
                var picker = new Windows.Storage.Pickers.FolderPicker();
                picker.FileTypeFilter.Add("*");
                WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);
                path = (await picker.PickSingleFolderAsync())?.Path;
            }
            else
            {
                var picker = new Windows.Storage.Pickers.FileOpenPicker();
                picker.FileTypeFilter.Add("*");
                WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);
                path = (await picker.PickSingleFileAsync())?.Path;
            }

            if (path is not null && !_closed)
            {
                chosen(path);
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "the picker could not be shown", ex);
        }
    }

    /// <summary>The Start menu's apps, read once on the thread pool as the first search asks (a slow profile disk must not freeze the window).</summary>
    private Task<IReadOnlyList<InstalledApp>> AppsAsync(CancellationToken cancel)
        => (_apps ??= Task.Run<IReadOnlyList<InstalledApp>>(static () => InstalledApps.Read(2000, CancellationToken.None))).WaitAsync(cancel);
}
