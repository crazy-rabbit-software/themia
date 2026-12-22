using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Settings;
using Themia.Sdk.WinUI;
using static Themia.App.Shell.RowFrame;

namespace Themia.App.Shell;

/// <summary>[S-3749] [S-20121] A row that leads where a setting is made.</summary>
internal static class LinkField
{
    /// <summary>[S-3749] A link row: the owner's setting, what it is set to in Caption and a chevron at its end; its tooltip names the owner.</summary>
    public static Button Row(PageRow row)
    {
        var button = ClickRow(row, End(row.Value, Glyphs.ChevronRight, row.Disabled), row.Run);
        if (row.Owner is { } owner)
        {
            ToolTipService.SetToolTip(button, Str.Menu_OpensIn.Format(("name", owner)));
        }

        return button;
    }
}
