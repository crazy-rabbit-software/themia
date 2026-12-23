namespace Themia.Sdk;

/// <summary>[S-2438] A size in DIPs of the card's box at widget scale 1.</summary>
public readonly record struct SizeDip(double Width, double Height);

/// <summary>
/// [S-2438] [S-20600] What sizes a widget kind takes, a pure function of its config (<see cref="WidgetDescriptor.Sizing"/>), in
/// DIPs of the card's box at widget scale 1: a kind states one size, the one a new card gets (<see cref="Natural"/>), and the
/// user makes it any other, on each axis on its own, a grid cell at a time (WR-156), from the one least every kind shares
/// (<see cref="Least"/>) to the ceiling (<see cref="Ceiling"/>: the work area is the bound). No kind has a least, a most, a kept
/// axis or a shape of its own: what its view draws in a box is its forms' (<see cref="Themia.Core.Widgets.FormFit"/>). Only a
/// desktop icon is one size, the desktop's cell (<see cref="Fixed"/>).
/// </summary>
public sealed record WidgetSizing
{
    /// <summary>
    /// [S-20601] The least any widget is on either axis, in DIPs: two cells of the widget grid ([S-06]), where a number of
    /// three figures is still read at the least type size (<see cref="Themia.Core.Widgets.ScaleFloor.Text"/>).
    /// </summary>
    public const double Least = 20;

    /// <summary>
    /// [S-20601] The most any widget is on either axis, in DIPs: a 4K display's width, larger than any work area a widget
    /// stands in at scale 1, so it bounds nothing the work area does not; finite, so a sizing stays one.
    /// </summary>
    public const double Ceiling = 3840;

    private WidgetSizing()
    {
    }

    /// <summary>[S-10] The size a new card gets.</summary>
    public required SizeDip Natural { get; init; }

    /// <summary>[S-20600] Whether the user resizes it, on both axes; only a desktop icon is not.</summary>
    public bool Resizes { get; private init; } = true;

    /// <summary>[S-20601] The smallest box it takes: the shared least, or its one size.</summary>
    public SizeDip Min => Resizes ? new(Least, Least) : Natural;

    /// <summary>[S-20601] The largest box it takes: the ceiling, or its one size.</summary>
    public SizeDip Max => Resizes ? new(Ceiling, Ceiling) : Natural;

    /// <summary>[S-20600] A widget whose new card is <paramref name="width"/> × <paramref name="height"/>, resized freely.</summary>
    public static WidgetSizing Of(double width, double height) => new() { Natural = new(width, height) };

    /// <summary>[S-20600] A desktop icon: one size, no handle at all.</summary>
    public static WidgetSizing Fixed(SizeDip size) => new() { Natural = size, Resizes = false };

    /// <summary>[S-2438] <paramref name="wanted"/> held to the sizing, each axis on its own; an axis that is no number takes its natural.</summary>
    public SizeDip Fit(SizeDip wanted) => new(Axis(wanted.Width, Min.Width, Natural.Width, Max.Width), Axis(wanted.Height, Min.Height, Natural.Height, Max.Height));

    private static double Axis(double size, double min, double natural, double max) => double.IsFinite(size) ? Math.Clamp(size, min, max) : natural;

    /// <summary>[S-2448] The large size a kind is checked at (renders, the showcase): twice its natural on each axis (4-DIP steps); a desktop icon's one size.</summary>
    public SizeDip Large => Fit(new(Math.Ceiling(Natural.Width * 2 / 4) * 4, Math.Ceiling(Natural.Height * 2 / 4) * 4));

    /// <summary>[S-2441] What is wrong with the sizing, in words; empty when it holds: a natural that is a size the widget takes.</summary>
    public IReadOnlyList<string> Problems()
        => double.IsFinite(Natural.Width) && double.IsFinite(Natural.Height) && Natural is { Width: > 0, Height: > 0 } && Fit(Natural) == Natural
            ? []
            : [$"Natural {Natural.Width} x {Natural.Height} is no size from {Min.Width} x {Min.Height} to {Max.Width} x {Max.Height}"];
}
