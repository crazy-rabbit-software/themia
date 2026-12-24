using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Bases.Message;

namespace Themia.App.Widgets;

/// <summary>
/// [S-1862] WR-44 (owner, 2026-12-10: "it should show a separate base design of the error message or of the setup prompt"):
/// the body of a widget that cannot show anything until it is set up, the message base (<see cref="MessageView"/>) in place of
/// its face: the widget's glyph, one sentence saying what it waits for ("Choose a place"), and the accent Set up button that
/// goes where it is set (its page, or settings › Accounts: <c>DesktopWindow.RequestSetup</c>).
/// <para>
/// The card puts it in place of the view (<c>WidgetCard.Setup</c>) when <see cref="Themia.Core.Widgets.WidgetSetup.Needed"/>
/// says so, for every widget alike, laid in the card's whole box.
/// </para>
/// </summary>
internal sealed partial class SetupPrompt : Grid
{
    private readonly MessageView _message = new() { Margin = default };

    public SetupPrompt(string glyph, string sentence, IReadOnlyList<string> shorter, Action open)
    {
        ArgumentNullException.ThrowIfNull(open);
        _message.Show(new ItemListState(StatusKind.Setup, glyph, sentence, new ItemStateAction(Str.Shell_Setup_Button.Text(), open) { Glyph = Glyphs.Add }) { Shorter = shorter });
        Children.Add(_message);
    }
}
