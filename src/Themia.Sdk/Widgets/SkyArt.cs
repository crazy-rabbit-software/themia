using Themia.Core.Settings;
using Themia.Core.Widgets;

namespace Themia.Sdk;

/// <summary>[S-24024] The sky of a place as a picture: its colour from the top to the horizon and what stands in it, on a square of 96.</summary>
/// <param name="Shapes">Each a fill and its path data, the farthest first; strokes are drawn as shapes.</param>
public sealed record SkyArt(string Top, string Foot, IReadOnlyList<LogoShape> Shapes)
{
    /// <summary>The square the shapes are drawn on.</summary>
    public const double Box = 96;

    /// <summary>How far down that square the shapes reach.</summary>
    public const double Reach = 72;

    private const string White = "#FFFFFF", Grey = "#D3DCE6", Dark = "#A9B6C4", SunLight = "#FFD257", MoonLight = "#F4EBC9", Water = "#BFE3FF";

    private const string Sun = "M68,12a16,16 0 1 0 0.01,0z";
    private const string Moon = "M74,13a17,17 0 1 0 12,24a14,14 0 0 1 -12,-24z";

    /// <summary>A cloud whose flat foot runs out at the tile's end.</summary>
    private const string Cloud = "M46,54a10,10 0 0 1 1.5,-19.9a15,15 0 0 1 28,-2.6a12,12 0 0 1 20.5,8.5v14z";
    private const string High = "M42,44a10,10 0 0 1 1.5,-19.9a15,15 0 0 1 28,-2.6a11.3,11.3 0 0 1 9,22.5z";
    private const string Far = "M12,34a7.5,7.5 0 0 1 1,-14.9a11,11 0 0 1 20.5,-2a8.5,8.5 0 0 1 7,16.9z";

    private static string Drop(double x, double y, double length) => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"M{x},{y}l2.6,0.9l{-length * 0.3:0.##},{length}l-2.6,-0.9z");

    private static string Flake(double x, double y) => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"M{x},{y}a2.6,2.6 0 1 0 0.01,0z");

    /// <summary>The picture of <paramref name="look"/>, the night's own where it is dark there. What is unknown is a bare sky.</summary>
    public static SkyArt Of(WeatherLook look, bool night)
    {
        var light = new LogoShape(night ? MoonLight : SunLight, night ? Moon : Sun);
        var (top, foot) = (look, night) switch
        {
            (WeatherLook.Clear or WeatherLook.PartlyCloudy or WeatherLook.Unknown, false) => ("#1F75CF", "#4FA3E8"),
            (WeatherLook.Clear or WeatherLook.PartlyCloudy or WeatherLook.Unknown, true) => ("#10204A", "#33477F"),
            (WeatherLook.Thunderstorm, _) => ("#2B3447", "#4A5670"),
            (_, true) => ("#26324A", "#465670"),
            _ => ("#4D6E8F", "#6F8DA9"),
        };
        IReadOnlyList<LogoShape> shapes = look switch
        {
            WeatherLook.Clear => [light],
            WeatherLook.PartlyCloudy => [light, new(night ? Grey : White, Cloud)],
            WeatherLook.Overcast => [new(Dark, Far), new(night ? Grey : White, Cloud)],
            WeatherLook.Fog => [new(Grey, "M22,20h52a3,3 0 0 1 0,6h-52a3,3 0 0 1 0,-6z"), new(White, "M36,32h48a3,3 0 0 1 0,6h-48a3,3 0 0 1 0,-6z"), new(Grey, "M18,44h54a3,3 0 0 1 0,6h-54a3,3 0 0 1 0,-6z")],
            WeatherLook.Drizzle => [new(Grey, High), new(Water, string.Concat(Drop(48, 49, 7), Drop(62, 49, 7), Drop(76, 49, 7)))],
            WeatherLook.Rain => [new(Grey, High), new(Water, string.Concat(Drop(46, 48, 13), Drop(57, 48, 18), Drop(68, 48, 13), Drop(79, 48, 18)))],
            WeatherLook.Snow => [new(White, High), new(White, string.Concat(Flake(48, 50), Flake(62, 54), Flake(76, 50), Flake(69, 63)))],
            WeatherLook.Thunderstorm => [new(Grey, High), new(SunLight, "M66,41h11l-6,11h8l-17,20l5,-15h-8z")],
            _ => [],
        };
        return new(top, foot, shapes);
    }
}
