namespace Themia.Sdk.Samples;

/// <summary>[S-22691] The colours the sample day's apps are known by: their icons are not on every PC, so a sample brings what would be read from them.</summary>
public static class SampleAppColours
{
    /// <summary>[S-24420] The letter of a made-up icon, on the app's colour.</summary>
    public const string Letter = "#FFFFFF";

    private static readonly Dictionary<string, string> Icons = new(StringComparer.Ordinal)
    {
        ["code"] = "#22A5F1",
        ["edge"] = "#2FC2A3",
        ["teams"] = "#5B5FC7",
        ["outlook"] = "#0F6CBD",
        ["figma"] = "#F24E1E",
        ["spotify"] = "#1ED760",
        ["explorer"] = "#FFC83D",
        ["slack"] = "#E01E5A",
        ["terminal"] = "#6B6B6B",
        ["discord"] = "#5865F2",
        ["steam"] = "#2A6F97",
        ["vlc"] = "#E87500",
    };

    /// <summary>The colour of the sample's <paramref name="app"/>; null for another.</summary>
    public static string? Of(string app) => Icons.GetValueOrDefault(app);
}
