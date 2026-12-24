using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Sdk;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;
using Themia.Widget.Scratchpad;

namespace Themia.App.Widgets;

/// <summary>
/// [S-1499] Full screen: the same pad, the same drawing, over the whole display, for when the tile
/// is too small to draw in. The pad itself moves into a popup that covers the display and back
/// again, so the strokes, the undo history and a gesture's handlers are the one pad's; nothing is
/// copied. It is the paper the card shows ([S-21713]; a card that is not drawn on: a new pad's), enlarged as one to what the
/// display holds, under a toolbar of the inks, the nibs, the eraser, undo, clear and the way back.
/// <para>
/// A windowed popup rather than one inside the surface: a window of its own over the display,
/// whatever the surface under it shows ([S-851]: the surface itself stops at the work area).
/// </para>
/// </summary>
internal sealed partial class ScratchpadView
{
    private Popup? _full;
    private Grid? _fullLayer;
    private Border? _sheet;
    private readonly ToolSet _fullSet = new();

    /// <summary>[S-21713] While full screen: the paper it shows and where the drawing stands on it, in the drawing's own DIPs.</summary>
    private (SizeDip Size, PadBox At)? _paper;

    private bool IsFullScreen => _full is not null;

    private void EnterFullScreen()
    {
        if (_detached || IsFullScreen || XamlRoot is not { } root)
        {
            return;
        }

        // A gesture in flight was drawn on the tile; it ends there.
        CommitStroke();
        ReleaseCapture();

        _paper = PadFrame.Paper(
            _plan.Draws ? new SizeDip(_pad.ActualWidth, _pad.ActualHeight) : null,
            _shown,
            _config.Strokes,
            PadFrame.Made(_config));
        _padHost.Children.Remove(_pad);

        // Always all of them, whatever Show tools says: they hold the way back.
        Border clear = null!;
        var clears = GlyphMark(Glyphs.Delete, static () => ScratchpadStr.WidgetsC_Scratchpad_ClearDrawing.Text(), () => _ = AskToClearAsync(clear), () => _config.Strokes.Count > 0);
        clear = clears.Button;
        var exit = GlyphMark(Glyphs.BackToWindow, static () => ScratchpadStr.WidgetsC_Scratchpad_ExitFullScreen.Text(), ExitFullScreen, static () => true);
        var inks = new StackPanel { Orientation = Orientation.Horizontal, Spacing = FamilySpace.S1 };
        for (var i = 0; i < InkPalette.Inks.Count; i++)
        {
            inks.Children.Add(Make(_fullSet, PadTool.Ink, i));
        }

        var nibs = new StackPanel { Orientation = Orientation.Horizontal };
        for (var i = 0; i < InkPalette.Widths.Count; i++)
        {
            nibs.Children.Add(Make(_fullSet, PadTool.Nib, i));
        }

        var tools = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = FamilySpace.S3,
            Children =
            {
                inks,
                nibs,
                Make(_fullSet, PadTool.Eraser, 0),
                Divider(),
                new StackPanel { Orientation = Orientation.Horizontal, Children = { Make(_fullSet, PadTool.Undo, 0), clear, exit.Button } },
            },
        };
        _fullSet.Marks.Add(clears);
        _fullSet.Marks.Add(exit);

        var toolbar = new Border
        {
            Child = tools,
            Padding = new Thickness(FamilySpace.S2, FamilySpace.S1, FamilySpace.S2, FamilySpace.S1),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
        };
        ChromeFrame.Apply(toolbar);

        // The paper: a hairline in the track's role round it, the family's radius
        // (the card's own brushes are the card's, not a widget's to name).
        _sheet = new Border
        {
            Child = _pad,
            CornerRadius = Family.Radius,
            BorderThickness = new Thickness(FamilyShape.Hairline),
            BorderBrush = Family.Brush(ColourRole.Track),
            Background = Family.Brush(ColourRole.Clear),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };

        var room = new Grid { Children = { _sheet } };
        Grid.SetRow(room, 1);
        room.SizeChanged += (_, e) => FitSheet(e.NewSize);

        _fullLayer = new Grid
        {
            Width = root.Size.Width,
            Height = root.Size.Height,
            Padding = new Thickness(FamilySpace.S6),
            RowSpacing = FamilySpace.S4,

            // An opaque layer over the whole display: the solid role.
            Background = Family.Brush(ColourRole.Solid),
            RequestedTheme = ActualTheme,
            FlowDirection = FlowDirection,
            RowDefinitions =
            {
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = new GridLength(1, GridUnitType.Star) },
            },
            Children = { toolbar, room },
        };

        _full = new Popup
        {
            Child = _fullLayer,
            XamlRoot = root,
            ShouldConstrainToRootBounds = false,
            IsLightDismissEnabled = false,
        };

        root.Changed += OnRootChanged;
        _full.IsOpen = true;

        UpdateTools();
    }

    private void ExitFullScreen()
    {
        if (_full is not { } full)
        {
            return;
        }

        CommitStroke();
        ReleaseCapture();

        if (full.XamlRoot is { } root)
        {
            root.Changed -= OnRootChanged;
        }

        full.IsOpen = false;
        full.Child = null;
        _full = null;

        _fullSet.Marks.Clear();
        _paper = null;

        if (_sheet is not null)
        {
            _sheet.Child = null;
            _sheet = null;
        }

        _fullLayer = null;

        _padHost.Children.Add(_pad);
        Stand();
    }

    /// <summary>The paper, as large as the room under the toolbar holds.</summary>
    private void FitSheet(Size room)
    {
        if (_sheet is null || _paper?.Size is not { } paper || !(room.Width > 0) || !(room.Height > 0))
        {
            return;
        }

        var scale = Math.Min(room.Width / paper.Width, room.Height / paper.Height);
        _sheet.Width = Math.Floor(paper.Width * scale);
        _sheet.Height = Math.Floor(paper.Height * scale);
    }

    /// <summary>The display changed size or scale: the layer covers it again.</summary>
    private void OnRootChanged(XamlRoot sender, XamlRootChangedEventArgs args)
    {
        if (_fullLayer is not null)
        {
            _fullLayer.Width = sender.Size.Width;
            _fullLayer.Height = sender.Size.Height;
        }
    }

    private static Border Divider() => new()
    {
        Width = FamilyShape.Hairline,
        Margin = new Thickness(0, FamilySpace.S1, 0, FamilySpace.S1),
        Background = Family.Brush(ColourRole.Track),
    };
}
