using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Settings;
using Themia.Sdk.Kit;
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
        box.Padding = new Thickness(Fluent.Space3, Fluent.Space1, P.SpinRoom, Fluent.Space1);
        if (box is TextBox { Text.Length: > 0 } typed && row.Edit!.Live is null)
        {
            Shorten(typed);
        }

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
                page.Typed[row.Key] = picked;
                page.Redraw();
                return;
            }

            page.Refused.Remove(row.Key);
            page.Typed.Remove(row.Key);
            Do(() => row.Edit.Commit(picked));
        }));
        return new Grid { Width = P.ControlWide, Children = { box, button } };
    }

    /// <summary>
    /// [S-20502] While it is not typed in, the box shows the end of a path too long for it (<see cref="PathWords"/>); the
    /// whole path is its tooltip, and its text again as soon as it has the keyboard. Its own check has run before a
    /// path is shortened again (<see cref="TextField"/> listens first), so what is shown short is never kept.
    /// </summary>
    private static void Shorten(TextBox box)
    {
        var whole = box.Text;
        var room = P.ControlWide - box.Padding.Left - box.Padding.Right - Fluent.Space1;
        var probe = Fluent.Text(FamilyType.Body);
        var shown = PathWords.End(whole, text =>
        {
            probe.Text = text;
            probe.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
            return probe.DesiredSize.Width <= room;
        });
        ToolTipService.SetToolTip(box, whole);
        if (shown == whole)
        {
            return;
        }

        AutomationProperties.SetHelpText(box, whole);
        box.Text = shown;
        box.GotFocus += (_, _) =>
        {
            if (box.Text == shown)
            {
                box.Text = whole;
                TypedBox.Give(box);
                box.Select(whole.Length, 0);
            }
        };
        box.LostFocus += (_, _) =>
        {
            if (box.Text == whole)
            {
                box.Text = shown;
            }
        };
    }
}
