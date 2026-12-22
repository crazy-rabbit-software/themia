using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Sdk.WinUI;
using static Themia.App.Shell.RowFrame;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell;

/// <summary>
/// [S-20126] A path or an address one can point at: the text box with its check (<see cref="TextField"/>) and a Browse button in
/// it at its end, which opens Windows' picker; what is picked there is kept as a typed path is.
/// </summary>
internal static class PathField
{
    /// <summary><paramref name="box"/> with its Browse button, as wide as the box alone.</summary>
    public static FrameworkElement End(IInputPage page, PageRow row, Control box, Action<Action<string>> browse)
    {
        box.Padding = new Thickness(Fluent.Space3, Fluent.Space1, P.Spin + (2 * P.SpinInset), Fluent.Space1);
        var button = Plain(new Button
        {
            Content = new FontIcon { Glyph = Glyphs.Folder, FontSize = Fluent.IconSize },
            Width = P.Spin,
            Height = P.Spin,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, P.SpinInset, 0),
            IsEnabled = !row.Disabled,
            Tag = row.Key + "#browse",
        });
        button.HorizontalAlignment = HorizontalAlignment.Right;
        button.VerticalAlignment = VerticalAlignment.Center;
        var says = Str.SettingsPages_Input_Browse.Text();
        ToolTipService.SetToolTip(button, says);
        AutomationProperties.SetName(button, row.Text + ", " + says);
        button.Click += (_, _) => Do(() => browse(picked =>
        {
            if (row.Edit!.Reason(picked) is { } why)
            {
                page.Refused[row.Key] = why;
                page.Redraw();
                return;
            }

            page.Refused.Remove(row.Key);
            Do(() => row.Edit.Commit(picked));
        }));
        return new Grid { Width = P.ControlWide, Children = { box, button } };
    }
}
