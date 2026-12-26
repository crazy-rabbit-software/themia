using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Bases.Picture;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Bases.Picture;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Gallery;

namespace Themia.App.Widgets;

/// <summary>
/// The gallery's drawing. [S-767]
/// <para>
/// Every picture sits on one <see cref="Canvas"/> in the cell the plan worked out, so one layout pass places everything. The frames are reused
/// by position: a resize, or a slide moving on, re-points the frames it has rather than throwing away decoded bitmaps and asking for them again.
/// </para>
/// </summary>
internal sealed partial class GalleryView
{
    private readonly Canvas _canvas = new();
    private readonly List<GalleryFrame> _frames = [];

    /// <summary>
    /// [S-18710] The picture base the gallery stands on: its picture holds the canvas,
    /// its message ([S-18714]) says a scan with nothing to draw in place of the pictures.
    /// </summary>
    private readonly PictureView _view;

    private WidgetArea _area;

    /// <summary>What the title bar leaves, and of it what the pictures' margins do.</summary>
    private WidgetArea _slot, _room;
    private CornerRadius _corners;
    private bool _bare;

    /// <summary>A message stands in the pictures' place: it has the body whole.</summary>
    private bool _message;
    private GalleryPlan? _plan;

    private void BuildParts()
    {
        // [S-301] Every outcome with no picture in it names itself. A photo frame showing a blank
        // card is indistinguishable from a broken one, and "that folder is gone" and "Windows will
        // not let me read it" each need a different thing from the reader (the base's message, [S-18714]).
        _view.Picture.Hold(_canvas);

        // [S-22842] From 100 by 100 the title bar stands over the pictures; a smaller card is the picture alone.
        _frame.Add(_view);
        _frame.Least(static () => new HeadItem(GalleryPlan.BarWide, GalleryPlan.BarFrom - HeadLayout.NaturalBand, Own: true));
        _frame.BodySized = Stand;
        _frame.Head.Searchable = false;
        _frame.Titled(Named);
        Children.Add(_frame);

        BuildCommands();
    }

    /// <inheritdoc />
    public void ApplySize(WidgetArea area)
    {
        _area = area;
        Stand(_frame.Size(area));
    }

    /// <summary>The body has another slot: the pictures' frame follows whether a title bar stands over it.</summary>
    private void Stand(WidgetArea slot)
    {
        _slot = slot;
        Frame();
        Lay();
    }

    /// <summary>[S-22843] The pictures framed under the title bar, or to the card's edges and in its corners.</summary>
    private void Frame()
    {
        var frame = PictureFrame.In(_area.Width, _area.Height, _area.IsMeasured ? _area.Height - _slot.Height : 0, _bare);
        var side = _message ? 0 : frame.Side;
        var end = _message ? 0 : frame.End;
        _view.Margin = new Thickness(side, end, side, end);
        _room = _slot.Deflate(frame.Side, frame.End);
        _view.Corners(frame.Radius is { } radius ? new CornerRadius(radius) : _corners);
    }

    /// <summary>
    /// Work out the plan for the current size and draw what is in hand. Called on a resize, a
    /// config change, a new scan and each slide.
    /// </summary>
    private void Lay()
    {
        if (_detached)
        {
            return;
        }

        if (_scan.Status != GalleryStatus.Ok || _pictures.Count == 0)
        {
            _message = true;
            Frame();
            ShowMessage(_scan.Status, GalleryFormatting.StatusMessage(_scan.Status, _resolved.Problem, _config.Source, _resolved.Path));
            return;
        }

        if (_message)
        {
            _message = false;
            Frame();
        }

        _view.Unsay();
        _canvas.Visibility = Visibility.Visible;
        _index = Math.Clamp(_index, 0, _pictures.Count - 1);
        UpdateHead();

        if (!_room.IsMeasured)
        {
            return; // Not arranged yet; ApplySize brings us straight back.
        }

        var plan = GalleryPlan.For(_room, _config, _pictures.Count);
        _plan = plan;

        var frames = Frames(_frames, plan.Cells.Count);
        if (plan.Cells.Count == 1)
        {
            DrawMain(frames[0], plan.Cells[0]);
        }
        else
        {
            // The slideshow's cells go on from the picture on show; many pictures always start at the first.
            var from = plan.Turns ? _index : 0;
            for (var i = 0; i < frames.Count; i++)
            {
                Place(frames[i], plan.Cells[i], FamilyShape.Radius, PictureFit, backed: true);
                Point(frames[i], _pictures[(from + i) % _pictures.Count]);
            }
        }
    }

    private PictureFill PictureFit => _config.Fit == GalleryFit.Fill ? PictureFill.Cover : PictureFill.Fit;

    /// <summary>
    /// One picture filling the room: the slide, the file, the photo of the day. [S-776] With no
    /// backing fill, so a letterboxed picture shows the card (or the desktop on a transparent
    /// surface) beside it, and a PNG's transparent pixels show through.
    /// </summary>
    private void DrawMain(GalleryFrame frame, GalleryRect cell)
    {
        var path = _pictures[_config.Style == GalleryStyle.Slideshow ? _index : 0];
        var sticker = _config.IsSticker;

        // [S-774] A sticker is always whole: turned or outlined, a cropped edge would be cut, not shaped.
        Place(frame, cell, radius: 0, sticker ? PictureFill.Fit : PictureFit, backed: false);
        frame.UseSticker(sticker);
        Point(frame, path);

        if (sticker)
        {
            ApplySticker(frame);
        }
    }

    /// <summary>
    /// [S-774] [S-775] Turn the sticker and give it the shape it is fitted by: the outline's padded
    /// picture once that is worked out, else the picture's own, else (not decoded yet) the frame's.
    /// The outline is asked for again only when what it was worked out for changed.
    /// </summary>
    private void ApplySticker(GalleryFrame frame)
    {
        if (_detached || !frame.IsSticker || frame.Path is not { } path)
        {
            return;
        }

        frame.Box.Angle = _config.EffectiveRotation;

        if (!_config.Outline)
        {
            frame.CancelOutline();
            frame.ShowOutline(null);
            return;
        }

        var scale = XamlRoot?.RasterizationScale ?? 1;
        var width = frame.Host.Width;
        var height = frame.Host.Height;
        var stroke = GalleryPlan.OutlineAt(_config.EffectiveOutlineWidth, width, height);
        var key = string.Create(
            CultureInfo.InvariantCulture,
            $"{path}|{_config.EffectiveOutlineColor}|{Math.Round(stroke)}|{_config.EffectiveRotation}|{scale}|{Math.Ceiling(width / 32)}|{Math.Ceiling(height / 32)}");

        if (string.Equals(frame.OutlineKey, key, StringComparison.Ordinal))
        {
            // Asked for already; until it arrives the picture is fitted by its own shape.
            if (frame.OutlinePending is not null)
            {
                frame.ShowOutline(null);
            }

            return;
        }

        frame.CancelOutline();
        frame.OutlineKey = key;
        var cts = new CancellationTokenSource();
        frame.OutlinePending = cts;
        _ = OutlineAsync(frame, path, width, height, scale, stroke, cts);
    }

    private async Task OutlineAsync(GalleryFrame frame, string path, double width, double height, double scale, double stroke, CancellationTokenSource cts)
    {
        try
        {
            var outline = await StickerOutline.BuildAsync(path, width, height, scale, _config.EffectiveRotation,
                stroke, _config.EffectiveOutlineColor, cts.Token).ConfigureAwait(true);

            if (_detached || cts.IsCancellationRequested || !ReferenceEquals(frame.OutlinePending, cts))
            {
                return;
            }

            frame.OutlinePending = null;
            frame.ShowOutline(outline);
        }
        catch (OperationCanceledException)
        {
            // ignore: the picture, colour, width or size changed; the outline that replaced this one draws instead.
        }
        catch (Exception ex)
        {
            // Fired and forgotten from a layout pass: nothing above may see it. The picture still shows.
            Log.Error(Scope, "could not outline the picture", ex);
        }
    }

    private void ShowMessage(GalleryStatus status, string text)
    {
        _plan = null;

        foreach (var frame in _frames)
        {
            frame.Release();
            _canvas.Children.Remove(frame.Host);
        }

        _frames.Clear();

        _canvas.Visibility = Visibility.Collapsed;
        UpdateHead();

        // Nothing chosen yet says nothing: the card's Set up row is there ([S-1862]).
        if (text.Length == 0)
        {
            _view.Unsay();
            _canvas.Visibility = Visibility.Collapsed;
            return;
        }

        // [S-6714] [S-18670] The message: the reason and its advice in one sentence, all of it in the tooltip.
        var sentence = text.Replace('\n', ' ');
        var action = GalleryFormatting.Retries(status) ? ItemStateAction.Retry(RefreshNow)
            : GalleryFormatting.Chooses(status)
            ? new ItemStateAction((_config.Source == GallerySource.File ? GalleryStr.Gallery_ChoosePicture : GalleryStr.Gallery_ChooseFolder).Text(), () => _surface?.RequestSetup()) { Glyph = Glyphs.Folder }
            : null;
        _view.Say(new ItemListState(GalleryFormatting.Look(status), sentence, action) { Shorter = GalleryFormatting.Shorter(Strings.Current, status) });
    }

    /// <summary>
    /// Grow or shrink a frame list to <paramref name="count"/>, reusing the frames already there.
    /// </summary>
    private List<GalleryFrame> Frames(List<GalleryFrame> frames, int count)
    {
        while (frames.Count > count)
        {
            var last = frames[^1];
            last.Release();
            _canvas.Children.Remove(last.Host);
            frames.RemoveAt(frames.Count - 1);
        }

        while (frames.Count < count)
        {
            var frame = new GalleryFrame();
            WireFrame(frame);
            _canvas.Children.Insert(0, frame.Host);
            frames.Add(frame);
        }

        return frames;
    }

    /// <param name="backed">A tile's placeholder fill while it decodes; never under the one main picture ([S-776]).</param>
    private static void Place(GalleryFrame frame, GalleryRect rect, double radius, PictureFill fit, bool backed)
    {
        if (backed)
        {
            // A tile is never a sticker; the main picture says for itself ([S-774]).
            frame.UseSticker(false);
        }

        // [S-18711] Each picture is a picture part: its box, corners, fit and placeholder; the arrangement is the gallery's.
        frame.Host.Backed(backed);
        frame.Host.Width = Math.Max(0, rect.Width);
        frame.Host.Height = Math.Max(0, rect.Height);
        frame.Host.Corners = new CornerRadius(radius);
        frame.Host.Fit = fit;
        frame.Crop.Whole = fit != PictureFill.Cover;
        Canvas.SetLeft(frame.Host, rect.X);
        Canvas.SetTop(frame.Host, rect.Y);
    }

    /// <summary>
    /// Show <paramref name="path"/> in a frame, decoding only when the picture changed or the frame
    /// grew past what was decoded. A cropped picture needs more pixels than its frame is wide (a
    /// landscape photo filling a square shows only its middle), so a filled frame asks for its
    /// longer side and a half.
    /// </summary>
    private void Point(GalleryFrame frame, string path)
    {
        var fill = frame.Host.Fit == PictureFill.Cover;
        var wanted = fill ? Math.Max(frame.Host.Width, frame.Host.Height) * 1.5 : frame.Host.Width;

        // [S-2760] The name is for a screen reader only: no caption and no hover tooltip shows it.
        AutomationProperties.SetName(frame.Host, Picture.Name(path));

        // [S-3112] [S-24240] The photo of the day's tooltip is its credit and what a click does; a local picture has none.
        // Frames are reused across sources, so a frame that showed Bing's photo is cleared here.
        var tip = _config.Source == GallerySource.Bing && !Picture.IsLocal(path)
            ? string.Join('\n', new[] { _scan.Credit?.Text, Opens is null ? null : GalleryStr.Gallery_OpenOnBing.Text() }.Where(static line => line is not null))
            : null;
        ToolTipService.SetToolTip(frame.Host, tip is { Length: > 0 } ? tip : null);

        if (string.Equals(frame.Path, path, StringComparison.Ordinal) && wanted <= frame.Decoded + 1)
        {
            return;
        }

        if (!string.Equals(frame.Path, path, StringComparison.Ordinal))
        {
            // A different picture: the old one must not linger while the new one decodes, or a
            // slide that moved on shows the previous picture under the new counter. A picture the
            // shared cache holds ([S-3411]) is put in below in this same pass, so nothing blanks.
            frame.Show(null);
        }

        frame.Cancel();
        var cts = new CancellationTokenSource();
        frame.Pending = cts;
        frame.Path = path;
        frame.Decoded = wanted;

        _ = ShowAsync(frame, path, wanted, cts);
    }

    /// <summary>
    /// Decode one picture and put it in its frame, unless the frame has been re-pointed or the widget
    /// torn down in the meantime.
    /// </summary>
    private async Task ShowAsync(GalleryFrame frame, string path, double logicalWidth, CancellationTokenSource cts)
    {
        try
        {
            // The decode is in physical pixels, so the frame's logical width is multiplied by the
            // monitor's scale. Getting this wrong is a picture that is crisp on one display and
            // soft on the one beside it.
            if (Service is not { } service)
            {
                return;
            }

            var scale = XamlRoot?.RasterizationScale ?? 1;
            var handle = await service.LoadPictureAsync(path, logicalWidth * scale, cts.Token).ConfigureAwait(true);

            if (handle is null)
            {
                return;
            }

            if (_detached || cts.IsCancellationRequested || !ReferenceEquals(frame.Pending, cts))
            {
                // The frame moved on: the picture stays cached for the next ask, but not pinned.
                handle.Dispose();
                return;
            }

            frame.Show(handle);

            // [S-774] The picture's own shape is known now: a sticker is fitted by it.
            ApplySticker(frame);
        }
        catch (OperationCanceledException)
        {
            // ignore: the frame was re-pointed; the decode that replaced this one draws instead.
        }
    }

    private void DetachParts()
    {
        DetachCommands();

        foreach (var frame in _frames)
        {
            frame.Release();
        }

        _frames.Clear();
        _canvas.Children.Clear();
    }

    /// <summary>One picture on the canvas: its frame, what it shows, and the decode in flight for it.</summary>
    private sealed class GalleryFrame
    {
        /// <summary>[S-775] The outline under a sticker, in a 3x3 grid whose star weights are the pad and the picture.</summary>
        private readonly Image _outline = new() { Stretch = Stretch.Fill };
        private readonly Grid _cut = new();

        public GalleryFrame()
        {
            Host = new PicturePart { Tag = this };
            Host.Backed(true);
            Image = Host.Image;
            Image.HorizontalAlignment = HorizontalAlignment.Stretch;
            Image.VerticalAlignment = VerticalAlignment.Stretch;
            Host.Hold(Crop);
            Crop.Children.Add(Image);

            for (var i = 0; i < 3; i++)
            {
                _cut.RowDefinitions.Add(new RowDefinition());
                _cut.ColumnDefinitions.Add(new ColumnDefinition());
            }

            Grid.SetRowSpan(_outline, 3);
            Grid.SetColumnSpan(_outline, 3);
        }

        /// <summary>[S-18711] The picture part the picture stands in.</summary>
        public PicturePart Host { get; }

        /// <summary>[S-21340] The picture cropped to its cell; holds it unless it is a sticker.</summary>
        public CropBox Crop { get; } = new();

        /// <summary>[S-774] The turn and the fit of a sticker; holds the picture only while <see cref="IsSticker"/>.</summary>
        public RotatedBox Box { get; } = new();

        public bool IsSticker { get; private set; }

        /// <summary>[S-775] What the outline on show (or in the works) was asked for; null for none.</summary>
        public string? OutlineKey { get; set; }

        public CancellationTokenSource? OutlinePending { get; set; }

        /// <summary>The picture's width over its height once decoded, else null.</summary>
        public double? PictureAspect => Image.Source is BitmapImage { PixelWidth: > 0, PixelHeight: > 0 } bitmap
            ? bitmap.PixelWidth / (double)bitmap.PixelHeight
            : null;

        /// <summary>[S-774] Hold the picture in the turning box (a sticker) or cropped to its cell.</summary>
        public void UseSticker(bool on)
        {
            if (on == IsSticker)
            {
                return;
            }

            IsSticker = on;

            if (on)
            {
                // The crop lets go of the image first, so the turning box may hold it.
                Crop.Children.Clear();
                Host.Hold(Box);
                Grid.SetRow(Image, 1);
                Grid.SetColumn(Image, 1);
                _cut.Children.Add(_outline);
                _cut.Children.Add(Image);
                Box.Children.Add(_cut);
                ShowOutline(null);
                return;
            }

            _cut.Children.Clear();
            Box.Children.Clear();
            CancelOutline();
            ShowOutline(null);
            Grid.SetRow(Image, 0);
            Grid.SetColumn(Image, 0);
            Crop.Children.Add(Image);
            Host.Hold(Crop);
        }

        /// <summary>[S-775] Draw an outline (or none) and fit the sticker by the shape it gives.</summary>
        public void ShowOutline(StickerOutlineImage? outline)
        {
            _outline.Source = outline?.Bitmap;

            var pad = outline?.Pad ?? 0;
            var (columns, rows) = outline is { } o ? ((double)o.PictureWidth, (double)o.PictureHeight) : (1.0, 1.0);
            _cut.ColumnDefinitions[0].Width = new GridLength(pad, GridUnitType.Star);
            _cut.ColumnDefinitions[2].Width = new GridLength(pad, GridUnitType.Star);
            _cut.RowDefinitions[0].Height = new GridLength(pad, GridUnitType.Star);
            _cut.RowDefinitions[2].Height = new GridLength(pad, GridUnitType.Star);
            _cut.ColumnDefinitions[1].Width = new GridLength(columns, GridUnitType.Star);
            _cut.RowDefinitions[1].Height = new GridLength(rows, GridUnitType.Star);

            Box.ChildAspect = outline is { } shape
                ? (shape.PictureWidth + (2.0 * shape.Pad)) / (shape.PictureHeight + (2.0 * shape.Pad))
                : PictureAspect;
        }

        /// <summary>[S-775] Drop the outline in the works, so the next ask works one out again.</summary>
        public void CancelOutline()
        {
            var pending = OutlinePending;
            OutlinePending = null;
            OutlineKey = null;
            pending?.Cancel();
        }

        public Image Image { get; }

        public string? Path { get; set; }

        /// <summary>The logical width last asked of the decoder.</summary>
        public double Decoded { get; set; }

        /// <summary>
        /// The decode in flight. Cancelled but not disposed when replaced: a disposed source's token
        /// throws the moment a waiter queued behind the loader's gate touches it, and this holds no
        /// timer or handle, so letting it go is the correct end of its life.
        /// </summary>
        public CancellationTokenSource? Pending { get; set; }

        public void Cancel()
        {
            var pending = Pending;
            Pending = null;
            pending?.Cancel();
        }

        /// <summary>[S-3411] The picture on show, pinned in the shared cache while this frame holds it.</summary>
        private IGalleryPicture? Handle { get; set; }

        /// <summary>Show a picture (or none), letting go of the one before.</summary>
        public void Show(IGalleryPicture? handle)
        {
            var previous = Handle;
            Handle = handle;
            Image.Source = handle?.Image;
            Crop.Aspect = PictureAspect;
            previous?.Dispose();
        }

        public void Release()
        {
            Cancel();
            UseSticker(false);
            Show(null);
            Path = null;
            Decoded = 0;
        }
    }

    /// <summary>What a picture entry is: a local file, or the photo of the day's address.</summary>
    private static class Picture
    {
        public static bool IsLocal(string path)
            => !(Uri.TryCreate(path, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps);

        public static string Name(string path)
        {
            if (!IsLocal(path))
            {
                return GalleryStr.WidgetsB_Gallery_PhotoOfTheDay.Text();
            }

            try
            {
                return System.IO.Path.GetFileName(path);
            }
            catch (ArgumentException)
            {
                return path; // ignore: a path the scan accepted always has a name; this is belt and braces.
            }
        }
    }
}
