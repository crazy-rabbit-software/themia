using Themia.App.Shell;
using Themia.App.Shell.Gallery;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Sdk;

namespace Themia.Widget.Fence;

/// <summary>
/// [S-10915] Debug renders only ([S-1917]): a fence in each of its states, on the sample's items (names on no disk), drawn
/// in its cells of the icon grid as the desktop's icons are. <c>sample</c> the sample; <c>empty</c> a new fence;
/// <c>selected</c> two items selected, the focus on one; <c>inactive</c> the same while another window has the keyboard;
/// <c>title</c> the title's rename box; <c>rolledUp</c> the title bar alone; <c>many</c> more items than it shows (the
/// body's thumb); <c>cut</c> an item cut to the clipboard; <c>sorted</c> its items by name; [S-10921] <c>search</c> the head's
/// search open, <c>searching</c> holding words, <c>searchClosed</c> opened, typed in and closed again; [S-25057] <c>tabs</c> three fences in one frame,
/// <c>tabsMany</c> more than its title bar has room for, <c>tabsFound</c> while the head searches, <c>tabsJoin</c> another held over
/// the title bar, <c>tabsGap</c> a tab held between two others.
/// </summary>
internal sealed partial class FenceView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "empty", "selected", "inactive", "title", "rolledUp", "many", "cut", "sorted", "search", "searching", "searchClosed", "filter", "filters", "tabs", "tabsMany", "tabsFound", "tabsJoin", "tabsGap"];

    /// <summary>[S-11603] The state's own config sizes the card: rolled up, the title bar alone.</summary>
    public Themia.Core.Model.WidgetConfig? DrawnConfig => _fixture.On ? _config : null;

    public async Task ShowPreviewStateAsync(string state)
    {
        var name = FenceStr.Fence_SampleName.Text();
        switch (state)
        {
            case "empty":
                await ShowFixtureAsync(new FenceConfig(), []).ConfigureAwait(true);
                break;
            case "selected" or "inactive":
                await ShowFixtureAsync(new FenceConfig { Name = name }, SampleItems, f =>
                {
                    f.Selected.Add(SampleItems[1].Key);
                    f.Selected.Add(SampleItems[2].Key);
                    f.Focus = SampleItems[2].Key;
                    f.Inactive = state == "inactive";
                }).ConfigureAwait(true);
                break;
            case "title":
                await ShowFixtureAsync(new FenceConfig { Name = name }, SampleItems).ConfigureAwait(true);
                OpenTitleBox();
                break;
            case "search" or "searching" or "searchClosed":
                await ShowFixtureAsync(new FenceConfig { Name = name }, SampleItems).ConfigureAwait(true);
                Head.OpenSearch(state == "search" ? string.Empty : "re", takeKeys: false);
                if (state == "searchClosed")
                {
                    Head.CloseSearch();
                }

                break;
            case "filter" or "filters":
                var rules = state == "filter" ? new FenceRuleSet { Types = [FenceFileType.Documents] }
                    : new FenceRuleSet { Types = [FenceFileType.Images, FenceFileType.Documents], Extensions = [".psd"], NameContains = "invoice" };
                await ShowFixtureAsync(new FenceConfig { Name = name, Source = FenceSource.Desktop, Rules = rules }, SampleItems).ConfigureAwait(true);
                break;
            case "tabs" or "tabsMany" or "tabsFound" or "tabsJoin" or "tabsGap":
                await ShowFixtureAsync(Tabbed(name, state == "tabsMany" ? 9 : 3), SampleItems).ConfigureAwait(true);
                switch (state)
                {
                    case "tabsFound":
                        Head.OpenSearch("re", takeKeys: false);
                        break;
                    case "tabsJoin":
                        PreviewJoin(FenceStr.Fence_Type_Music.Text(), 1);
                        break;
                    case "tabsGap":
                        _ = PreviewTab(TabId(_config), 2); // ignore: where it would stand
                        break;
                }

                break;
            case "rolledUp":
                await ShowFixtureAsync(new FenceConfig { Name = name, Head = new() { RollUp = true, RolledUp = true } }, SampleItems).ConfigureAwait(true);
                break;
            case "many":
                await ShowFixtureAsync(new FenceConfig { Name = name }, Many()).ConfigureAwait(true);
                break;
            case "cut":
                await ShowFixtureAsync(new FenceConfig { Name = name }, SampleItems, f => f.Faded.Add(SampleItems[3].Key)).ConfigureAwait(true);
                break;
            case "sorted":
                await ShowFixtureAsync(new FenceConfig { Name = name, Sort = Themia.Core.Desktop.DesktopSortBy.Name }, SampleItems).ConfigureAwait(true);
                break;
            default:
                await ShowSampleAsync().ConfigureAwait(true);
                break;
        }
    }

    /// <summary>A frame of <paramref name="count"/> fences, the second of them shown; the first has a colour, the third an icon.</summary>
    private static FenceConfig Tabbed(string name, int count)
    {
        string[] names = [FenceStr.Fence_Type_Documents.Text(), FenceStr.Fence_Type_Images.Text(), FenceStr.Fence_Type_Installers.Text(), FenceStr.Fence_Type_Videos.Text(), FenceStr.Fence_Type_Archives.Text()];
        List<FenceConfig> others = [.. Enumerable.Range(0, count - 1).Select(i => new FenceConfig { TabId = $"{i + 1}", Name = names[i % names.Length], Items = [.. SampleItems.Take(i + 2).Select(item => item.Key)] })];
        others[0].TabColour = ColorPresets.Windows[0].Hex;
        others[1].Head.Icon = Glyphs.Group;
        var shown = new FenceConfig { TabId = "0", Name = name, TabColour = ColorPresets.Windows[9].Hex };
        ((IHoldsDesktopItems)shown).SetTabs(others, 1);
        return shown;
    }

    /// <summary>Twenty items: more than a fence of its natural size shows.</summary>
    private static IEnumerable<DesktopItem> Many()
    {
        string[] kinds = [".docx", ".xlsx", ".pdf", ".txt", ".png", ".zip", ".mp3"];
        for (var i = 1; i <= 20; i++)
        {
            var name = $"File {i}{kinds[i % kinds.Length]}";
            yield return new DesktopItem($@"C:\Users\Public\Desktop\{name}", name, DesktopItemKind.File);
        }
    }
}
