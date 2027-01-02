using Microsoft.UI.Xaml;
using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Shell;
using Themia.Sdk.WinUI;

namespace Themia.App.Shell;

/// <summary>
/// [S-2340]..[S-2343] [S-11754] [S-11755] The selection's entry on this display's edit bar and its page:
/// selecting widgets adds their entry and opens nothing; [S-23590] a click on the widget selected already opens its page, the
/// next one closes it, as the entry does. A move or a resize neither opens nor closes it: it steps aside with the bar and is back after.
/// </summary>
internal sealed partial class DesktopWindow
{
    /// <summary>[S-3701] [S-11754] What the selection on this display is and offers, as last read; null for nothing.</summary>
    private SelectionModel? _selectionModel;

    /// <summary>[S-3701] What the selection on this display offers, as last read.</summary>
    private QuickSetOffer _selectionOffer = QuickSetOffer.None;

    /// <summary>[S-2343] The selection the open page is about; another selection closes it. Null while none is open.</summary>
    private string? _pageSelection;

    /// <summary>[S-3719] [S-3746] The lines built for the page as it was last drawn: one that is still reading asks for the page again.</summary>
    private readonly List<WidgetMenuLines> _pageLines = [];

    /// <summary>What the selection's page does for <paramref name="ids"/>, the selection: everything goes through the host, as one change each.</summary>
    private SelectionCommands SelectionCommands(IReadOnlyList<string> ids) => new(
        SetBackground: fill => _host.SetBackground(ids, fill),
        SetStyle: style => _host.SetStyle(ids, style),
        SetItemBackground: fill => _host.SetItemBackground(ids, fill),
        SetItemText: colours => _host.SetItemText(ids, colours),
        SetScale: scale => _host.SetScale(ids, scale),
        SetAlign: align => _host.SetAlign(ids, align),
        Cut: _host.CutSelected,
        Copy: _host.CopySelected,
        Delete: _host.DeleteSelected,
        WidgetLines: WidgetLinesOf,
        Preview: preview => PreviewWidgets(ids, preview),
        SetBackgroundImage: path => _host.SetBackgroundImage(ids, path),
        SetGround: ground => _host.SetGround(ids, ground))
    {
        SharedLines = SharedLinesOf,
        CopyStyle = ids.Count == 1 ? _host.CopyStyle : null,
        SetTitleFont = font => _host.SetTitleFont(ids, font),
        SetTitleColour = colours => _host.SetTitleColour(ids, colours),
        SetTitleButtonsOnHover = onHover => _host.SetTitleButtonsOnHover(ids, onHover),
        SetNeverFades = never => _host.SetNeverFades(ids, never),
        SetIconTint = tint => _host.SetIconTint(ids, tint),
        SetColour = (role, colours) => _host.SetColour(ids, role, colours),
        ResetColours = () => _host.ResetColours(ids),
        SetBackgroundImageOpacity = opacity => _host.SetBackgroundImageOpacity(ids, opacity),
        ImageUnusable = AppServices.PictureFiles.Unusable,

        // [S-2380] The Layout tab pictures the first selected widget as it is now, on this display's grid, in the design as it stands.
        Subject = () => Layout.Widgets.FirstOrDefault(w => ids.Contains(w.Id, StringComparer.Ordinal)),
        // [S-19302] On the display's own grid, at no view's zoom: a picture on a page.
        Looks = new StyleGround(Metrics.Local(), () => _host.State.Design),
    };

    /// <summary>[S-3719] One widget's own lines over its live config; [S-2351] what they ask they ask in place on the page.</summary>
    private WidgetMenuLines? WidgetLinesOf(string id)
    {
        try
        {
            return Kept(_host.WidgetMenuLines(id, link => RequestSetting(link)));
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "a widget's lines could not be built", ex);
            return null;
        }
    }

    /// <summary>[S-11751] A shared setting's lines, built over a scratch copy of one holder and set on every holder.</summary>
    private IReadOnlyList<SettingsLine> SharedLinesOf(SharedRow row)
    {
        var holders = Layout.Widgets.Where(w => row.Holders.Contains(w.Id, StringComparer.Ordinal)).ToList();
        try
        {
            return SharedRowLines.Of(
                row.Setting,
                row.Mixed,
                [.. holders.Select(h => (h.Kind, h.Config))],
                (kind, config, save) => Services.ModuleHost.MenuLines(kind, config, save, link => RequestSetting(link)),
                scratch => _host.SetShared(row.Setting, row.Holders, scratch),
                built => Kept(built));
        }
        catch (Exception ex)
        {
            Log.Error(Scope, $"the shared {row.Setting} lines could not be built", ex);
            return [];
        }
    }

    /// <summary>[S-3746] Lines built for the page: a line still reading (an account's calendars) asks to be built again once its answer has come.</summary>
    private WidgetMenuLines? Kept(WidgetMenuLines? built)
    {
        if (built is null)
        {
            return null;
        }

        _pageLines.Add(built);
        built.Outdated += () => _root.DispatcherQueue?.TryEnqueue(() =>
        {
            if (_pageLines.Contains(built))
            {
                SyncBarMenu();
            }
        });
        return built;
    }

    /// <summary>
    /// [S-2340] The selection's page as the selection is now: every line built again on every change
    /// (their closures hold the config as it is now; an undo replaces it).
    /// </summary>
    private PageModel SelectionModel()
    {
        _pageLines.Clear();
        var model = _selectionModel ?? new SelectionModel(SelectionKind.One, QuickSetOffer.None, []);
        var selection = _host.Selection;
        var kinds = Layout.Widgets.Where(w => selection.Contains(w.Id)).Select(w => Sdk.WidgetPick.Of(w.Config)).Distinct().ToList();
        return SelectionRows.Of(model, SelectionCommands([.. selection.Ids]), kinds);
    }

    /// <summary>[S-3731] The widgets' cards here show a value not yet kept (a fill's opacity, [S-24824] their scale); null shows what they hold again.</summary>
    private void PreviewWidgets(IReadOnlyList<string> ids, CardPreview? preview)
    {
        foreach (var card in _cards.Where(c => ids.Contains(c.Model.Id, StringComparer.Ordinal)))
        {
            card.Preview(preview);
            card.ApplyContentScale(ContentScale(card.Model, preview?.Scale));
        }

        _host.PreviewFenceItems(ids, preview?.Items);
    }

    /// <summary>
    /// [S-2343] The selection on this display as it is now: its entry on the bar; the page open for
    /// another selection closes, as it does for none.
    /// </summary>
    private void SyncProperties()
    {
        _selectionModel = EditMode ? _host.SelectionModelFor(_host.State.FindView(CurrentViewId) is { } shown ? _host.ShownArrangement(shown, Surface) : null) : null;
        _selectionOffer = _selectionModel?.Offer ?? QuickSetOffer.None;
        if (_open.IsSelection && !SelectionPage.Stands(_pageSelection, SelectionKey(), _selectionOffer.Shows))
        {
            CloseFlyout(focusEntry: false);
        }

        ShowEditBar();
    }

    /// <summary>The selection as one word, the same for the same widgets in any order.</summary>
    private string SelectionKey() => string.Join(",", _host.Selection.Ids.Order(StringComparer.Ordinal));

    /// <summary>[S-2343] The selection's entry, [S-23590] or a click on the one widget selected: its page opened, or closed again.</summary>
    private void ToggleSelectionPage(bool focus)
    {
        if (_open.IsSelection)
        {
            CloseFlyout(focusEntry: false);
        }
        else
        {
            OpenSelectionPage(focus, asked: true);
        }
    }

    /// <summary>
    /// The pointer let go of a widget (a click, the end of a move or of a resize): the entry and an open page as the selection is now.
    /// </summary>
    public void PressEnded(WidgetCard card)
    {
        // [S-23581] However the gesture ended (its card may be gone), nothing is held here any more.
        _host.SyncHolds();
        SyncProperties();
        PlaceFlyout();
    }
}
