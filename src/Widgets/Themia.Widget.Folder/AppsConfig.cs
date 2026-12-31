using System.Text.Json.Serialization;
using Themia.Core.Widgets;
using Themia.Sdk.Items;

namespace Themia.Core.Model;

/// <summary>[S-24892] An app taken off the list: what opens it, and its name for the page that brings it back.</summary>
public sealed record HiddenApp(string Target, string Name);

/// <summary>
/// [S-24891] Apps: every file list's settings (<see cref="FileListConfig"/>) over the apps this PC has, with base settings of its own: a
/// Grid by name in which one click opens. An app has no size, no date and no extension to say; which there are is Windows' to say, less
/// those the user hid.
/// </summary>
public sealed class AppsConfig : FileListConfig
{
    public AppsConfig()
    {
        Style = FolderStyle.Grid;
        ClickMode = ItemClickMode.Single;
    }

    /// <summary>[S-24892] The apps the user took off the list.</summary>
    public List<HiddenApp> Hidden { get; set; } = [];

    /// <inheritdoc />
    [JsonIgnore]
    public override FileListUse Use => FileListUse.Remove | FileListUse.Launch;

    private static readonly StyleOption[] AppStyles = [.. FolderStyles.OrderBy(static s => s.Value == (int)FolderStyle.Grid ? 0 : 1)];

    protected override IReadOnlyList<StyleOption> Styles => AppStyles;

    protected override ItemDensity NewDensity => ItemDensity.Compact;

    protected override IReadOnlyList<FolderColumn> NewColumns => [FolderColumn.Folder];

    /// <summary>The Start menu folder an app is in, all there is to say of one.</summary>
    [JsonIgnore]
    public override IReadOnlyList<FolderColumn> OfferedColumns => [FolderColumn.Folder];

    public override WidgetConfig Clone()
    {
        var copy = CopyTo(new AppsConfig());
        copy.Hidden = [.. Hidden];
        return copy;
    }

    public override IReadOnlyList<string> Repair()
    {
        List<string> said = [.. base.Repair()];
        var known = (Hidden ?? []).Where(static a => a is { Target.Length: > 0, Name: not null }).DistinctBy(static a => a.Target, StringComparer.OrdinalIgnoreCase).ToList();
        if (Hidden is null || known.Count != Hidden.Count)
        {
            said.Add($"{Kind}: {(Hidden?.Count ?? 0) - known.Count} of its hidden apps name none, or are there twice; left out");
            Hidden = known;
        }

        return said;
    }
}
