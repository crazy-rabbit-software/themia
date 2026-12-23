namespace Themia.Core.Settings;

/// <summary>[S-20650] One shape of a logo: its fill as the brand writes it ("#F25022") and its outline as path data.</summary>
public sealed record LogoShape(string Fill, string Path);

/// <summary>[S-20650] A brand's logo as shapes on a square <paramref name="Box"/> wide; <paramref name="Name"/> is the brand's, for a screen reader.</summary>
public sealed record BrandLogo(string Name, double Box, IReadOnlyList<LogoShape> Shapes);

/// <summary>
/// [S-20650] The logos of the services an account is with (owner, 2026-12-23: "for the microsoft account or also other account types
/// add the microsoft logo"), the one place they are: vector shapes, so sharp at every scale, no file. A provider names its own
/// (<c>IProviderModule.Logo</c>). The colours here are the logos' own, the brands' to set, never theme tokens: the same on
/// light and dark.
/// </summary>
public static class BrandLogos
{
    private static readonly BrandLogo Microsoft = new("Microsoft", 23,
    [
        new("#F25022", "M1 1h10v10H1z"),
        new("#7FBA00", "M12 1h10v10H12z"),
        new("#00A4EF", "M1 12h10v10H1z"),
        new("#FFB900", "M12 12h10v10H12z"),
    ]);

    private static readonly BrandLogo Google = new("Google", 48,
    [
        new("#EA4335", "M24 9.5c3.54 0 6.71 1.22 9.21 3.6l6.85-6.85C35.9 2.38 30.47 0 24 0 14.62 0 6.51 5.38 2.56 13.22l7.98 6.19C12.43 13.72 17.74 9.5 24 9.5z"),
        new("#4285F4", "M46.98 24.55c0-1.57-.15-3.09-.38-4.55H24v9.02h12.94c-.58 2.96-2.26 5.48-4.78 7.18l7.73 6c4.51-4.18 7.09-10.36 7.09-17.65z"),
        new("#FBBC05", "M10.53 28.59c-.48-1.45-.76-2.99-.76-4.59s.27-3.14.76-4.59l-7.98-6.19C.92 16.46 0 20.12 0 24c0 3.88.92 7.54 2.56 10.78l7.97-6.19z"),
        new("#34A853", "M24 48c6.48 0 11.93-2.13 15.89-5.81l-7.73-6c-2.15 1.45-4.92 2.3-8.16 2.3-6.26 0-11.57-4.22-13.47-9.91l-7.98 6.19C6.51 42.62 14.62 48 24 48z"),
    ]);

    /// <summary>The logo <paramref name="picture"/> stands for; null for a picture drawn from a file ([S-3581]).</summary>
    public static BrandLogo? Of(MenuPicture picture) => picture switch
    {
        MenuPicture.MicrosoftLogo => Microsoft,
        MenuPicture.GoogleLogo => Google,
        _ => null,
    };
}
