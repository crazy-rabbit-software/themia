namespace Themia.Sdk.Samples;

/// <summary>A part of a picture as fractions of its width and height (0..1), its left, top, width and height.</summary>
public readonly record struct PictureCrop(double X, double Y, double Width, double Height)
{
    /// <summary>The whole picture.</summary>
    public static PictureCrop Whole { get; } = new(0, 0, 1, 1);
}

/// <summary>
/// How a picture fills a box: scaled to <see cref="ScaledWidth"/> × <see cref="ScaledHeight"/>, then the box's
/// pixels taken from (<see cref="X"/>, <see cref="Y"/>) of the scaled picture.
/// </summary>
public readonly record struct PictureFit(int ScaledWidth, int ScaledHeight, int X, int Y)
{
    /// <summary>
    /// [S-2056] A <paramref name="width"/> × <paramref name="height"/> picture filling a <paramref name="boxWidth"/> ×
    /// <paramref name="boxHeight"/> box from its part <paramref name="crop"/> ("cover"): scaled so that part fills the box
    /// at least on both axes, the box centred on the part and kept inside the scaled picture.
    /// </summary>
    public static PictureFit Cover(int width, int height, PictureCrop crop, int boxWidth, int boxHeight)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(boxWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(boxHeight);
        var partWidth = crop.Width * width;
        var partHeight = crop.Height * height;
        var scale = Math.Max(boxWidth / partWidth, boxHeight / partHeight);
        var scaledWidth = Math.Max(boxWidth, (int)Math.Ceiling((width * scale) - 1e-9));
        var scaledHeight = Math.Max(boxHeight, (int)Math.Ceiling((height * scale) - 1e-9));
        var x = (int)Math.Round((((crop.X * width) + (partWidth / 2)) * scale) - (boxWidth / 2.0));
        var y = (int)Math.Round((((crop.Y * height) + (partHeight / 2)) * scale) - (boxHeight / 2.0));
        return new(scaledWidth, scaledHeight, Math.Clamp(x, 0, scaledWidth - boxWidth), Math.Clamp(y, 0, scaledHeight - boxHeight));
    }
}

/// <summary>
/// [S-2056] One picture of the sample day: an illustration by a real illustrator (one of the Store wallpapers),
/// shipped scaled to 16:9 as a JPEG embedded in this assembly. <see cref="Name"/> is the file name
/// the gallery and the folder widget show; <see cref="Slug"/> what a <c>sample:</c> wallpaper names ([S-2210]).
/// </summary>
public sealed record SamplePicture(string Name, string Slug, string Author, Uri Page)
{
    /// <summary>The picture's JPEG, read from the assembly's manifest resource <c>Themia.Sdk.Samples.Pictures.&lt;slug&gt;.jpg</c>.</summary>
    public Stream Open() =>
        typeof(SamplePictures).Assembly.GetManifestResourceStream(SamplePictures.ResourceName(Slug))
        ?? throw new InvalidOperationException($"the sample picture {Slug} is not embedded ({SamplePictures.ResourceName(Slug)})");

    /// <summary>The picture's encoded bytes (a JPEG).</summary>
    public byte[] Bytes()
    {
        using var stream = Open();
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }
}

/// <summary>
/// The sample day ([S-11850], [S-2056]): its pictures, so no preview shows a picture read from this PC: the music
/// widget's album cover, the gallery's pictures, the folder widget's pictures folder and the <c>sample:</c>
/// wallpapers ([S-2210]). They are the Store wallpapers' illustrations (<c>store/wallpapers.json</c>, the Unsplash
/// License ones), never pictures painted in code or generated (WR-80); <c>scripts/sample-pictures.py</c> makes the
/// embedded files, THIRD-PARTY-NOTICES.md names each with its author. Decoding is the UI SDK's
/// (<c>SamplePictureFiles</c>): this catalogue holds bytes and words only.
/// </summary>
public static class SamplePictures
{
    /// <summary>Every picture, in the order the folder shows them.</summary>
    public static IReadOnlyList<SamplePicture> All { get; } =
    [
        Of("warm-mountains", "Anna Magenta", "warm-toned-mountain-landscape-with-foliage-ua598LHEvBE"),
        Of("beach-sunset", "karem adem", "sunset-over-the-beach-and-mountains-29qWkaivnac"),
        Of("tropical-bay", "Alghozy", "lush-green-hills-overlooking-a-tropical-beach-and-ocean-fkMae_hrBrI"),
        Of("red-canyon", "Alghozy", "desert-canyon-landscape-with-mesas-and-sparse-vegetation-gOq_ruZyxns"),
        Of("night-trees", "saatvik 5554", "silhouetted-trees-under-moon-and-stars-jwBJOj6gakI"),
        Of("cactus-island", "WILLIAN REIS", "tall-cacti-on-rocky-island-in-vast-white-desert-V2P8NmvecQE"),
        Of("desert-arch", "Alghozy", "hiker-stands-on-natural-arch-in-desert-landscape-hjG1ACswZXk"),
        Of("golden-dunes", "Balaji Krishnamurty", "desert-landscape-with-stylized-sand-dunes-wOddDcCnuZ8"),
        Of("desert-cave", "Alghozy", "lone-figure-stands-at-cave-entrance-overlooking-desert-landscape-P65M-hx199k"),
        Of("pale-dunes", "Alghozy", "footprints-trail-across-rolling-sand-dunes-under-a-pale-sky-MqdHWXVBWcI"),
    ];

    /// <summary>The pictures' width over their height: every embedded file is 16:9.</summary>
    public const double Aspect = 16.0 / 9.0;

    /// <summary>The pictures' file names: the pictures folder the gallery and the folder widget show.</summary>
    public static IReadOnlyList<string> Names { get; } = [.. All.Select(p => p.Name)];

    /// <summary>[S-2210] Each picture's stable name, in the order of <see cref="Names"/>: what a store scene's <c>sample:</c> wallpaper names.</summary>
    public static IReadOnlyList<string> Slugs { get; } = [.. All.Select(p => p.Slug)];

    /// <summary>How many pictures there are.</summary>
    public static int Count => All.Count;

    /// <summary>The picture the sample track's album cover is cut from: the moon over the trees.</summary>
    public const string CoverSlug = "night-trees";

    /// <summary>The square around the moon the album cover is (on the 16:9 picture: half its width, eight ninths of its height).</summary>
    public static PictureCrop CoverCrop { get; } = new(0.34375, 0, 0.5, 8.0 / 9.0);

    /// <summary>The album cover's picture (<see cref="CoverSlug"/>).</summary>
    public static SamplePicture Cover => Find(CoverSlug)!;

    /// <summary>[S-24162] The picture the sample contact's photo is cut from: the hiker on the arch.</summary>
    public const string PortraitSlug = "desert-arch";

    /// <summary>The square around the hiker the photo is.</summary>
    public static PictureCrop PortraitCrop { get; } = new(0.4325, 0.17, 0.135, 0.24);

    /// <summary>[S-24162] The sample contact's photo's picture (<see cref="PortraitSlug"/>).</summary>
    public static SamplePicture Portrait => Find(PortraitSlug)!;

    /// <summary>Picture <paramref name="index"/>, cycled.</summary>
    public static SamplePicture At(int index) => All[((index % Count) + Count) % Count];

    /// <summary>[S-2210] The picture named <paramref name="slug"/>; null for a name there is not.</summary>
    public static SamplePicture? Find(string slug) =>
        All.FirstOrDefault(p => string.Equals(p.Slug, slug, StringComparison.Ordinal));

    /// <summary>The manifest resource a picture is embedded as (the csproj names it so: no folder-derived name).</summary>
    internal static string ResourceName(string slug) => $"Themia.Sdk.Samples.Pictures.{slug}.jpg";

    private static SamplePicture Of(string slug, string author, string unsplashPath) =>
        new(Title(slug) + ".png", slug, author, new Uri("https://unsplash.com/illustrations/" + unsplashPath));

    /// <summary>A slug's words as a file name's: the first capitalised, <c>beach-sunset</c> as <c>Beach sunset</c>.</summary>
    private static string Title(string slug)
    {
        var words = slug.Replace('-', ' ');
        return char.ToUpperInvariant(words[0]) + words[1..];
    }
}
