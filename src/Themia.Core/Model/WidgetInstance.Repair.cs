using Themia.Core.Geometry;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Model;

public sealed partial class WidgetInstance
{
    /// <summary>
    /// Geometry is validated against a unit screen: the stored model is fractional, so the invariants (on-screen,
    /// non-inverted, finite) hold independently of any real monitor.
    /// </summary>
    private static readonly ScreenMetrics UnitScreen = new(1920, 1080);

    /// <summary>
    /// [S-44] Bring a read widget back inside its invariants, each line naming it: its config's own ranges, its style,
    /// its fills, its background image, its item text colour, its scale, its alignment and its rect. Its config and its
    /// id, unique in its view, are the view's (<see cref="ViewState.Repair"/>).
    /// </summary>
    public IReadOnlyList<string> Repair() => [.. RepairLook(), .. RepairBox()];

    /// <summary>
    /// [S-44] The part of <see cref="Repair"/> that is the widget's shared part (<see cref="ViewWidget"/>): its config's
    /// own ranges, its style, fills, background image, item text colour, scale and alignment. Once a widget, whichever
    /// layout places it.
    /// </summary>
    public IReadOnlyList<string> RepairLook()
    {
        var repairs = new List<string>();

        // The config's own invariants: ranges and values a hand edit made unusable.
        foreach (var repair in Config.Repair())
        {
            repairs.Add($"widget '{Id}': {repair}");
        }

        // [S-6004] A style the kind does not have: its first style. One rule for every styled kind.
        if (WidgetStyles.Repair(Config) is { } style)
        {
            repairs.Add($"widget '{Id}': {style}");
        }

        // [S-6561] A widget's own fill choices: repaired like the app-wide ones; absent follows them.
        Background ??= new FillChoice();
        ItemBackground ??= new FillChoice();
        IconTint ??= new FillChoice();
        foreach (var repair in Background.Repair("background").Concat(ItemBackground.Repair("item background")).Concat(IconTint.Repair("icon tint")))
        {
            repairs.Add($"widget '{Id}': {repair}");
        }

        // [S-6591] A widget's background image: a picture file's full path, or none. A file that is
        // not there now is kept: the card draws no image until it is back ([S-6590]).
        var (image, imageRepair) = Themia.Core.Widgets.BackgroundImage.Repair(BackgroundImage);
        BackgroundImage = image.Length == 0 ? null : image;
        if (imageRepair is not null)
        {
            repairs.Add($"widget '{Id}': {imageRepair}");
        }

        // [S-24839] How much of it shows: inside its range, on its steps.
        var shows = Themia.Core.Widgets.BackgroundImage.Opacity(BackgroundImageOpacity);
        if (!shows.Equals(BackgroundImageOpacity))
        {
            repairs.Add($"widget '{Id}': background image opacity {BackgroundImageOpacity} is outside its range; it is {shows}");
            BackgroundImageOpacity = shows;
        }

        // [S-6543] A widget's own item text colours: a colour a side, or none to follow the app-wide one.
        var (ownText, ownTextRepair) = ColourPair.Repaired(ItemTextColours, "item text colour");
        ItemTextColours = ownText;
        if (ownTextRepair is not null)
        {
            repairs.Add($"widget '{Id}': {ownTextRepair}");
        }

        // [S-25025] [S-25026] The title's font and colour: a font's name and a colour, or the card's.
        if (TitleFont.Length > 0 && !Themia.Core.Widgets.DesignLook.IsFamilyName(TitleFont))
        {
            repairs.Add($"widget '{Id}': title font '{TitleFont}' is no font's name; using the card's");
            TitleFont = string.Empty;
        }

        var (title, titleRepair) = ColourPair.Repaired(TitleColours, "title colour");
        TitleColours = title;
        if (titleRepair is not null)
        {
            repairs.Add($"widget '{Id}': {titleRepair}");
        }

        // [S-24916] The colours of its own parts: each a colour, or the theme's.
        var (colours, colourRepairs) = WidgetColours.Repaired(Colours);
        Colours = colours;
        repairs.AddRange(colourRepairs.Select(repair => $"widget '{Id}': {repair}"));

        // [S-6533] A scale outside 50–200 % or off the 5 % grain: the nearest one it may hold.
        if (WidgetScale.Repair(this) is { } scale)
        {
            repairs.Add($"widget '{Id}': {scale}");
        }

        // [S-6585] An alignment outside the set, or on a kind with nothing to align: the kind's default.
        if (ContentAlignment.Repair(this) is { } align)
        {
            repairs.Add($"widget '{Id}': {align}");
        }

        return repairs;
    }

    /// <summary>
    /// [S-44] The part of <see cref="Repair"/> that is this layout's: the box, in reach of the screen and over the size floor;
    /// [S-19620] in <paramref name="layout"/> on its grid's screen and back on its lines.
    /// </summary>
    public IReadOnlyList<string> RepairBox(Arrangement? layout = null)
    {
        var repairs = new List<string>();
        var screen = layout is null ? UnitScreen : ArrangementScreens.Own(layout);
        var settled = GridGeometry.Clamp(Rect, screen);
        if (layout is not null && settled != Rect)
        {
            // Brought into reach: back on the layout's lines, as every box of it stands.
            settled = GridBoxes.OnLines(settled, layout.Grid);
        }

        if (settled != Rect)
        {
            Rect = settled;
            repairs.Add($"widget '{Id}' was off-screen or below the size floor");
        }

        return repairs;
    }

    /// <summary>
    /// [S-19600] Where a widget a read layout had no box for goes: its natural size ([S-2444], whole cells,
    /// on the grid) at the free spot nearest the top left of <paramref name="layout"/> on its grid's screen, the
    /// other placements counted; that corner when none is free.
    /// </summary>
    internal FracRect Natural(Arrangement layout)
    {
        ArgumentNullException.ThrowIfNull(layout);

        var screen = ArrangementScreens.Own(layout);
        var sizing = SizeFit.Of(this);
        var size = SizeFit.Limits(sizing, screen, Scale) is { } limits
            ? (limits.Width.Range(sizing.Natural.Width * Scale / screen.Width), limits.Height.Range(sizing.Natural.Height * Scale / screen.Height))
            : GridGeometry.MinFraction(screen);

        var area = screen.GridArea;
        var others = layout.Widgets.Where(w => !ReferenceEquals(w, this)).Select(w => w.Rect).ToList();
        var at = Desktop.DesktopGrid.NearestFree(size, area.X, area.Y, others, screen)
            ?? GridGeometry.Clamp(new FracRect(area.X, area.Y, size.Item1, size.Item2), screen);
        return GridBoxes.OnLines(at, layout.Grid);
    }
}
