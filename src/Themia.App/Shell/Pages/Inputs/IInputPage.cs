using Microsoft.UI.Xaml;

namespace Themia.App.Shell;

/// <summary>
/// [S-20121] What an input asks of the page it stands on: the page draws, keeps what is typed between two drawings and places
/// the keyboard; the input only says when.
/// </summary>
internal interface IInputPage
{
    /// <summary>The element an input's drag is measured against.</summary>
    UIElement Ground { get; }

    /// <summary>[S-2302] Why a text typed into a box was not kept, by the box's row's key.</summary>
    Dictionary<string, string> Refused { get; }

    /// <summary>[S-2308] What is typed in a box that outlives a drawing, by its row's key.</summary>
    Dictionary<string, string> Typed { get; }

    /// <summary>[S-23820] What is searched for in a picker standing open, by its row's key: a picker drawn anew goes on with it.</summary>
    Dictionary<string, string> Searched { get; }

    /// <summary>[S-24847] The pickers with a search standing open, by their rows' keys.</summary>
    Dictionary<string, FrameworkElement> Pickers { get; }

    /// <summary>[S-24847] The key of the row whose picker stands while its card is drawn round it; null for none.</summary>
    string? Standing { get; }

    /// <summary>[S-23820] The page drawn again once nothing is pressed on it: asked as the keyboard leaves a box, which a press elsewhere does.</summary>
    void Owe();

    /// <summary>[S-2361] The same rows drawn again after the event that asked, then <paramref name="after"/>.</summary>
    void Redraw(Action? after = null);

    /// <summary>A row that goes with an input, drawn at <paramref name="level"/> in the card the input opened in.</summary>
    FrameworkElement RowOf(PageRow row, int level, bool first);

    /// <summary>[S-3549] A row's icon button used: it does its thing, or asks first in its card.</summary>
    void UseTool(PageTool tool);

    /// <summary>The keyboard on the head of the row keyed <paramref name="key"/>.</summary>
    void FocusHead(string key);
}
