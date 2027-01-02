using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;

namespace Themia.Sdk.WinUI.Bases.Head;

/// <summary>[S-25061] The tabs of a title bar to a screen reader: a tab list, one of them always selected.</summary>
internal sealed partial class HeadTabsAutomationPeer(HeadTabs owner) : FrameworkElementAutomationPeer(owner), ISelectionProvider
{
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Tab;

    protected override string GetClassNameCore() => nameof(HeadTabs);

    protected override string GetNameCore() => owner.ListName;

    protected override AutomationOrientation GetOrientationCore() => AutomationOrientation.Horizontal;

    protected override object? GetPatternCore(PatternInterface patternInterface)
        => patternInterface == PatternInterface.Selection ? this : base.GetPatternCore(patternInterface);

    public bool CanSelectMultiple => false;

    public bool IsSelectionRequired => true;

    public IRawElementProviderSimple[] GetSelection()
        => [.. owner.Items.Where(item => item.Tab.Shown).Select(CreatePeerForElement).OfType<AutomationPeer>().Select(ProviderFromPeer)];
}

/// <summary>[S-25061] One tab to a screen reader: its name, "2 of 3", whether it is the one shown, and chosen to show it.</summary>
internal sealed partial class HeadTabItemAutomationPeer(HeadTabItem owner) : FrameworkElementAutomationPeer(owner), ISelectionItemProvider
{
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.TabItem;

    protected override string GetClassNameCore() => nameof(HeadTabItem);

    protected override string GetNameCore() => owner.Tab.Title;

    /// <summary>How many of its items the bar's search finds.</summary>
    protected override string GetItemStatusCore() => owner.Tab.Found is { } found ? Themia.Core.Localization.LocaleFormat.Integer(found) : string.Empty;

    protected override int GetPositionInSetCore() => owner.Index + 1;

    protected override int GetSizeOfSetCore() => owner.Count;

    protected override object? GetPatternCore(PatternInterface patternInterface)
        => patternInterface == PatternInterface.SelectionItem ? this : base.GetPatternCore(patternInterface);

    public bool IsSelected => owner.Tab.Shown;

    public IRawElementProviderSimple? SelectionContainer => FromElement(owner.Line) is { } list ? ProviderFromPeer(list) : null;

    public void Select()
    {
        if (owner.Line.Acts())
        {
            owner.Line.Pick(owner.Tab);
        }
    }

    public void AddToSelection() => Select();

    public void RemoveFromSelection()
    {
        // ignore: one tab is always shown
    }

    /// <summary>The tab is shown now, or no more: told.</summary>
    internal void Shown(bool shown)
    {
        if (ListenerExists(AutomationEvents.PropertyChanged))
        {
            RaisePropertyChangedEvent(SelectionItemPatternIdentifiers.IsSelectedProperty, !shown, shown);
        }

        if (shown && ListenerExists(AutomationEvents.SelectionItemPatternOnElementSelected))
        {
            RaiseAutomationEvent(AutomationEvents.SelectionItemPatternOnElementSelected);
        }
    }
}
