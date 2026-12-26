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
using Themia.Sdk.WinUI;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Bases.Picture;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Gallery;

namespace Themia.App.Widgets;

/// <summary>
/// What a person can do to the gallery while looking at it: the slideshow's buttons, opening a
/// picture, the picture's own menu and the widget's menu entries.
/// <para>
/// Keyboard ([S-29] in the original, [S-811] here): Left / Right step the slideshow and Space pauses
/// it, while the widget holds the shell's keyboard lease — which a click on it gives, and Escape or a
/// click anywhere else takes back, so a photo frame never pulls focus off the user's work unasked.
/// </para>
/// </summary>
internal sealed partial class GalleryView
{
    // [S-22842] What stands at the title bar's end: which picture of how many, and in a slideshow its buttons, all three or none.
    private readonly LineParts _trail = new();
    private readonly TextBlock _count = Family.Text(FamilyType.Caption, ColourRole.TextSecondary);

    /// <summary>The three as the title bar's one button part: they mean one thing, and a bar has two parts of buttons at most ([S-6710]).</summary>
    private readonly Border _steps = new() { Child = new StackPanel { Orientation = Orientation.Horizontal } };
    private readonly TextRuler _ruler = new();

    /// <summary>[S-24240] The card lights under the pointer while a click on it opens the photo's page.</summary>
    private OpensLight _light = null!;

    /// <summary>
    /// [S-24240] The photo of the day opens its page on a click (the card's, [S-2000]; owner, 2026-12-26: "when clicking on photo of
    /// the day it should open its webpage"). A picture of this PC opens on a double-click instead ([S-771]).
    /// </summary>
    public CardOpen? Opens => _config.Source == GallerySource.Bing && _scan is { Status: GalleryStatus.Ok, Page: { } page }
        ? CardOpen.Web(page.AbsoluteUri) : null;

    private void OpenPage()
    {
        if (Opens is { } page && _widgetHost.Launcher.OpenCard(page) is not LaunchOutcome.Opened and var outcome)
        {
            Log.Warn(Scope, $"the photo of the day's page did not open ({outcome})");
        }
    }

    /// <summary>What the buttons were made for: they are made again only when the slideshow stops or goes on, or the language changes.</summary>
    private (bool Paused, Locale Locale)? _made;

    private const int Steps = 3;

    private void BuildCommands()
    {
        Family.Figures(_count);
        _count.VerticalAlignment = VerticalAlignment.Center;
        _count.TextAlignment = TextAlignment.Right;
        _trail.Add(LinePartKind.Label, _count);
        _trail.Add(LinePartKind.Button, _steps);

        _frame.Head.Trail = _trail;
        RightTapped += OnRightTapped;
        _light = new OpensLight(this, () => Opens is not null && _surface?.EditMode != true);
    }

    private void DetachCommands()
    {
        RightTapped -= OnRightTapped;
    }

    /// <summary>[S-22842] What the title bar is called while the user gave it no name: the folder's own, the photo of the day, else the widget's.</summary>
    private string Named()
    {
        var folder = _config.Source == GallerySource.Folder && _resolved is { IsValid: true, Path.Length: > 0 }
            ? System.IO.Path.GetFileName(_resolved.Path.TrimEnd('\\', '/')) : string.Empty;
        return folder.Length > 0 ? folder
            : _config.Source == GallerySource.Bing ? GalleryStr.WidgetsB_Gallery_PhotoOfTheDay.Text()
            : GalleryStr.Widget_Gallery_Label.Text();
    }

    /// <summary>[S-1110] The words again; the pictures are untouched.</summary>
    private void OnLanguage(Locale locale)
    {
        _frame.Relabel();
        Lay();
    }

    /// <summary>
    /// [S-769] [S-22842] The title bar as the pictures are now: "3 of 24" and Previous, Pause or Resume, Next for a slideshow, "24 pictures" for many,
    /// neither for one picture or a message. The words stand beside the whole name only, in the room of the widest they become.
    /// </summary>
    private void UpdateHead()
    {
        _frame.Retitle();
        var (slides, count) = (IsSlideshow, _pictures.Count);
        string Of(int n) => Str.Shell_View_Position.Format(("n", LocaleFormat.Number(n, 0)), ("total", LocaleFormat.Number(count, 0)));
        var words = slides ? Of(_index + 1) : count > 1 && !_config.IsSingleSource ? GalleryStr.Gallery_Count.Plural(count) : string.Empty;
        var held = Math.Max(_ruler.Wide(words, FamilyType.Caption), slides ? _ruler.Wide(Of(count), FamilyType.Caption) : 0);
        var name = HeadForms.IconRoom(_config.Head) + _ruler.Wide(_frame.Head.Title, FamilyType.BodyStrong);
        var beside = slides ? (Steps * FamilyShape.LineButton) + FamilySpace.S2 : 0;
        _count.Text = words;
        _count.MinWidth = held;
        _trail.Want(_count, words.Length > 0 && name + HeadLayout.PartGap + held + beside <= FamilySpace.Within(_area.Width));
        if (slides && _made != (_paused, Strings.Current))
        {
            _made = (_paused, Strings.Current);
            var next = ToolLine.Button(Glyphs.ChevronRight, GalleryStr.WidgetsB_Gallery_Next.Text(), Next);
            ToolLine.Flush(next, true);
            var steps = ((StackPanel)_steps.Child).Children;
            steps.Clear();
            steps.Add(ToolLine.Button(Glyphs.ChevronLeft, GalleryStr.WidgetsB_Gallery_Previous.Text(), Previous));
            steps.Add(_paused
                ? ToolLine.Button(Glyphs.Play, GalleryStr.WidgetsB_Gallery_Resume.Text(), TogglePause)
                : ToolLine.Button(Glyphs.Pause, GalleryStr.WidgetsB_Gallery_Pause.Text(), TogglePause));
            steps.Add(next);
        }

        _trail.Want(_steps, slides);
        IReadOnlyList<IReadOnlyList<MeterRun>> said = words.Length > 0 ? [[new MeterRun(words, MeterStep.Caption, ColourRole.TextSecondary)]] : [];
        _frame.Head.Overview(said);
        _trail.InvalidateMeasure();
        _frame.Head.InvalidateMeasure();
    }

    /// <summary>Give a new frame its pointer behaviour: open on double-tap.</summary>
    private void WireFrame(GalleryFrame frame)
    {
        // [S-771] Double, not single: a single click on the desktop layer is how a card is selected
        // and dragged, and opening a photo viewer on every stray click is the opposite of calm.
        frame.Host.DoubleTapped += (_, args) =>
        {
            if (frame.Path is { } path && Picture.IsLocal(path))
            {
                _widgetHost.Launcher.Open(path);
                args.Handled = true;
            }
        };
    }

    /// <summary>
    /// [S-811]/[S-1992] A key from the shell's keyboard lease (<see cref="ControlKeys.Slideshow"/>):
    /// Left / Right step, Space pauses the slideshow, Home / End go to the first and last picture,
    /// Enter opens the one shown. Many pictures at once have nothing to step.
    /// </summary>
    public bool WantsKeys => _config.Style == GalleryStyle.Slideshow && _pictures.Count > 0;

    /// <inheritdoc cref="WantsKeys"/>
    public bool HandleKey(WidgetKey key)
    {
        if (_detached || !WantsKeys)
        {
            return false;
        }

        switch (ControlKeys.Slideshow(key, _pictures.Count))
        {
            case ControlKey.Previous:
                Previous();
                return true;

            case ControlKey.Next:
                Next();
                return true;

            case ControlKey.First:
                JumpTo(0);
                return true;

            case ControlKey.Last:
                JumpTo(_pictures.Count - 1);
                return true;

            case ControlKey.Toggle:
                TogglePause();
                return true;

            case ControlKey.Open when _index >= 0 && _index < _pictures.Count && Picture.IsLocal(_pictures[_index]):
                _widgetHost.Launcher.Open(_pictures[_index]);
                return true;

            case ControlKey.Open when Opens is not null:
                OpenPage();
                return true;

            default:
                return false;
        }
    }

    /// <summary>[S-768] Step back one slide and restart the hold, so the picture chosen gets its full time.</summary>
    private void Previous() => JumpTo(_index - 1);

    private void Next() => JumpTo(_index + 1);

    private void JumpTo(int index)
    {
        var count = _pictures.Count;

        if (count == 0)
        {
            return;
        }

        _index = ((index % count) + count) % count;
        _slideTimer?.Stop();
        ApplySlideCadence();
        Lay();
    }

    /// <summary>[S-769] Pause or resume the slideshow. The picture stays where it is.</summary>
    private void TogglePause()
    {
        _paused = !_paused;
        ApplySlideCadence();
        UpdateHead();
    }

    /// <summary>[S-773] Read the source again now, and deal a shuffled folder again.</summary>
    private void RefreshNow() => _watch?.RefreshNow();

    /// <summary>
    /// [S-771] A right-click on a picture opens the card's own menu, with that picture's Open and Open file location first
    /// (<see cref="ContextActions"/>): a picture fills the card, so it has no menu of its own ([S-23693]).
    /// </summary>
    private void OnRightTapped(object sender, RightTappedRoutedEventArgs args)
        => _pointed = _plan is null ? null : FrameUnder(args.OriginalSource as DependencyObject)?.Path;

    private GalleryFrame? FrameUnder(DependencyObject? source)
    {
        for (var node = source; node is not null && !ReferenceEquals(node, this); node = VisualTreeHelper.GetParent(node))
        {
            if (node is PicturePart { Tag: GalleryFrame frame })
            {
                return frame;
            }
        }

        return null;
    }

    /// <summary>The picture the last right-click was on; null for one on the title bar or none yet.</summary>
    private string? _pointed;

    /// <summary>[S-773] The card's menu: the picture under the pointer opened and shown in its folder, the title bar's lines, the slideshow's steps, and Refresh. [S-1746] The layout is chosen in the settings only.</summary>
    public IReadOnlyList<WidgetAction> ContextActions
    {
        get
        {
            List<WidgetAction> actions = [.. _frame.Actions];
            if (_pointed is { } path && Picture.IsLocal(path))
            {
                actions.Add(new(Glyphs.Open, Str.Common_Open.Text(), () => _widgetHost.Launcher.Open(path), MenuSection.Open));
                actions.Add(new(Glyphs.Folder, Str.Shortcut_OpenFileLocation.Text(), () => _widgetHost.Launcher.OpenContainingFolder(path), MenuSection.Open));
            }

            if (Opens is not null)
            {
                actions.Add(new(Glyphs.Open, GalleryStr.Gallery_OpenOnBing.Text(), OpenPage, MenuSection.Open));
            }

            if (IsSlideshow)
            {
                actions.Add(new(Glyphs.ChevronLeft, GalleryStr.WidgetsB_Gallery_Previous.Text(), Previous));
                actions.Add(new(_paused ? Glyphs.Play : Glyphs.Pause, _paused ? GalleryStr.WidgetsB_Gallery_Resume.Text() : GalleryStr.WidgetsB_Gallery_Pause.Text(), TogglePause));
                actions.Add(new(Glyphs.ChevronRight, GalleryStr.WidgetsB_Gallery_Next.Text(), Next));
            }

            actions.Add(new(Glyphs.Refresh, Str.Common_Refresh.Text(), RefreshNow));
            return actions;
        }
    }
}
