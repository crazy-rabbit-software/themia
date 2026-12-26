using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Scratchpad;
using Windows.Foundation;

namespace Themia.App.Widgets;

/// <summary>
/// [S-1499] Full screen (<see cref="FullScreen"/>): the same pad, the same drawing, over the whole display, for when the tile
/// is too small to draw in. The pad itself moves there and back, so the strokes, the undo history and a gesture's handlers are the
/// one pad's; nothing is copied. It is the paper the card shows ([S-21713]; a card that is not drawn on: a new pad's), enlarged as one to
/// what the display holds, under the inks, the nibs, the eraser, undo and clear.
/// </summary>
internal sealed partial class ScratchpadView
{
    private FullScreen? _full;
    private Border? _sheet;
    private Grid? _fullRoom;
    private TextBlock? _fullName;
    private readonly ToolSet _fullSet = new();

    /// <summary>[S-21713] While full screen: the paper it shows and where the drawing stands on it, in the drawing's own DIPs.</summary>
    private (SizeDip Size, PadBox At)? _paper;

    private bool IsFullScreen => _full is not null;

    private void EnterFullScreen()
    {
        if (_detached || IsFullScreen || !_page.Drawable || XamlRoot is null || _surface is not { } surface)
        {
            return;
        }

        // A gesture in flight was drawn on the tile; it ends there.
        CommitStroke();
        ReleaseCapture();

        _paper = PadFrame.Paper(
            _plan.Draws ? new SizeDip(_pad.ActualWidth, _pad.ActualHeight) : null,
            _shown,
            Drawing.Strokes,
            PadFrame.Made(Drawing));
        _padHost.Children.Remove(_pad);

        // Always all of them, whatever Show tools says.
        Border clear = null!;
        var clears = GlyphMark(Glyphs.Delete, static () => ScratchpadStr.WidgetsC_Scratchpad_ClearDrawing.Text(), () => _ = AskToClearAsync(clear), () => Drawing.Strokes.Count > 0);
        clear = clears.Button;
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

        // [S-24568] Whose pad it is, and the way to another.
        _fullName = Family.Text(FamilyType.BodyStrong);
        _fullName.MaxWidth = ScratchpadLayout.Natural.Width;
        _fullName.VerticalAlignment = VerticalAlignment.Center;
        var named = new StackPanel { Orientation = Orientation.Horizontal, Spacing = FamilySpace.S1, Padding = new Thickness(FamilySpace.S2, 0, 0, 0), Children = { _fullName } };
        if (_page.Pool is not null)
        {
            named.Children.Add(_picker.Full());
        }

        var tools = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = FamilySpace.S3,
            Children =
            {
                named,
                inks,
                nibs,
                new StackPanel { Orientation = Orientation.Horizontal, Children = { Make(_fullSet, PadTool.Eraser, 0), Make(_fullSet, PadTool.Undo, 0), clear } },
            },
        };
        _fullSet.Marks.Add(clears);

        // The paper: a hairline in the track's role round it, the family's radius; the ground under it is the card's.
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

        var room = new Grid { Children = { _sheet }, Margin = new Thickness(FamilySpace.S6, 0, FamilySpace.S6, FamilySpace.S6) };
        room.SizeChanged += (_, e) => FitSheet(e.NewSize);
        _fullRoom = room;
        _full = FullScreen.Open(this, surface, tools, room, OnLeavingFullScreen, OnLeftFullScreen);
        Say();
        UpdateTools();
    }

    /// <summary>[S-24568] Another drawing is shown while full screen: its own paper; none to show: the card says why.</summary>
    private void Repaper()
    {
        if (!_page.Drawable)
        {
            _full?.Close();
            return;
        }

        _paper = PadFrame.Paper(null, default, Drawing.Strokes, PadFrame.Made(Drawing));
        if (_fullRoom is { } room)
        {
            FitSheet(new Size(room.ActualWidth, room.ActualHeight));
        }
    }

    /// <summary>What is under way was drawn on the paper; it ends there.</summary>
    private void OnLeavingFullScreen()
    {
        CommitStroke();
        ReleaseCapture();
    }

    private void OnLeftFullScreen(bool keepsKeys)
    {
        _full = null;
        _fullSet.Marks.Clear();
        _paper = null;
        _sheet?.Child = null;
        (_sheet, _fullRoom, _fullName) = (null, null, null);
        _picker.LeaveFull();
        _padHost.Children.Add(_pad);
        Stand();
        _surface?.RequestTextInput(false);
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
}
