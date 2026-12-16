#if DEBUG
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Themia.Core.Shell;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Picture;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Samples;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Picture;
using Themia.Sdk.WinUI.Kit;
using Windows.Graphics;
using Windows.Storage.Streams;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-18717] Debug only: <c>Themia.exe --render picture-base &lt;out.png&gt; [--theme light|dark]</c>. The picture base alone
/// ([S-18710]), before any widget is on it: a sample picture in each combination of its parts (the picture alone; the chip; the
/// item over the foot as a thin row and as a row; the item under the picture; a hover item shown and hidden) at its least, a
/// middle and a large card, each on the card's own ground and corners, one row a combination, a caption over each card.
/// </summary>
internal static class PictureBaseRender
{
    private const string Scope = "picture-base";

    private const double Corner = 8;

    public static RenderCommand Command { get; } = new(
        RenderVerb.Render,
        "picture-base",
        "<out.png> [--theme light|dark]",
        """
        the picture base alone, a sample picture in each combination of its parts (picture, chip, item over as a thin row and
        a row, item under, a hover item shown and hidden) at its least, a middle and a large card [S-18717]
        """,
        run => RunAsync(run, run.PathArg(0)));

    private static readonly ItemShape Lines = new(Lead: true, Subtitle: true, End: false, Bar: false, Note: false);

    private static IEnumerable<(string Name, PictureSpec Spec, bool Chip, bool Reveal)> Combinations() =>
    [
        ("Picture only", PictureSpec.Bare, false, false),
        ("Chip", new PictureSpec(Chip: true), true, false),
        ("Item over, thin row", new PictureSpec(Chip: true, Item: ItemBase.Thin, Shape: Lines, Controls: 3), true, false),
        ("Item over, row", new PictureSpec(Chip: true, Item: ItemBase.Row, Shape: Lines, Controls: 3), true, false),
        ("Item under, row", new PictureSpec(Item: ItemBase.Row, At: PictureItemAt.Under, Shape: Lines, Controls: 3), false, false),
        ("Hover item, shown", new PictureSpec(Item: ItemBase.Thin, Shown: PictureItemShown.Pointer, Shape: Lines, Controls: 3), false, true),
        ("Hover item, hidden", new PictureSpec(Item: ItemBase.Thin, Shown: PictureItemShown.Pointer, Shape: Lines, Controls: 3), false, false),
    ];

    private static async Task<int> RunAsync(RenderRun run, string outPath)
    {
        using var harness = RenderHarness.Open(run);
        harness.PutDesignInForce();
        var host = new CardWidgetHost(harness.CardHost());
        var picture = await SampleAsync().ConfigureAwait(true);

        var sheet = new StackPanel
        {
            Spacing = FamilySpace.S3 * 2,
            Padding = new Thickness(FamilySpace.S3 * 2),
            Background = ThemeBrush.Of("SolidBackgroundFillColorSecondaryBrush", default),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        var root = new Grid { Children = { sheet } };
        harness.MakeWindow("Themia picture base", root).Show(1400, 2600);

        foreach (var (name, spec, chip, reveal) in Combinations())
        {
            var least = PictureLayout.Least(spec);
            var small = new SizeDip(Math.Max(least.Width, 160), Math.Max(least.Height, 90));
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = FamilySpace.S3 * 2 };
            foreach (var (label, size) in new[] { ("least", small), ("middle", new SizeDip(320, 200)), ("large", new SizeDip(520, 320)) })
            {
                var view = new PictureView(host);
                view.Corners(new CornerRadius(Corner));
                view.Picture.Source = picture;
                view.Picture.Fit = PictureFill.Cover;
                view.Use(spec);
                view.Chip(chip ? new PictureChip("LIVE · MJPEG", ColourRole.Accent) : null);
                view.ShowItem(Sample());
                view.Reveal(reveal);
                var card = new Border
                {
                    Width = size.Width,
                    Height = size.Height,
                    CornerRadius = new CornerRadius(Corner),
                    Background = ThemeBrush.Of(ColourRoles.CardBase, default),
                    Child = view,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top,
                };

                var caption = Family.Text(FamilyType.Caption, ColourRole.TextSecondary, $"{name} · {label} {size.Width:0} × {size.Height:0}");
                row.Children.Add(new StackPanel { Spacing = FamilySpace.S1, Children = { caption, card } });
            }

            sheet.Children.Add(row);
        }

        await RenderHarness.SettleAsync(root, "the picture base").ConfigureAwait(true);
        await RenderHarness.SaveAsync(sheet, outPath, Scope).ConfigureAwait(true);
        return 0;
    }

    /// <summary>A sample item: a lead, a title over its subtitle, three controls (play first, the primary).</summary>
    private static Item Sample() => new("sample", "Sunset over the bay", new ItemLead(Glyphs.Photo), "Pictures · 4 of 20")
    {
        Controls =
        [
            new ItemControl(Glyphs.Pause, "Pause", static () => { }),
            new ItemControl(Glyphs.Previous, "Previous", static () => { }, Keep: 1),
            new ItemControl(Glyphs.Next, "Next", static () => { }, Keep: 1),
        ],
    };

    /// <summary>The sample day's first picture, decoded: no file of this PC.</summary>
    private static async Task<BitmapImage> SampleAsync()
    {
        var bytes = await SamplePictureFiles.PngAsync(0, 1040, 640).ConfigureAwait(true);
        using var stream = new InMemoryRandomAccessStream();
        await stream.WriteAsync(System.Runtime.InteropServices.WindowsRuntime.WindowsRuntimeBufferExtensions.AsBuffer(bytes));
        stream.Seek(0);
        var bitmap = new BitmapImage();
        await bitmap.SetSourceAsync(stream);
        return bitmap;
    }
}
#endif
