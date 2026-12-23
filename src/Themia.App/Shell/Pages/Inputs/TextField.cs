using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Themia.Core.Settings;
using Themia.Sdk.WinUI;
using Windows.System;
using static Themia.App.Shell.RowFrame;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell;

/// <summary>[S-2302] [S-20121] The text box: a line of text (a name, a form's field, a password), kept on Enter or on leaving it.</summary>
internal static class TextField
{
    /// <summary>The row: its name, why what was typed is not kept under it, the box at its end.</summary>
    public static FrameworkElement Row(IInputPage page, PageRow row)
        => Lay(row, row.Edit!.Browse is { } browse ? PathField.End(page, row, Box(page, row), browse) : Box(page, row), page.Refused.GetValueOrDefault(row.Key) ?? row.Caption, critical: page.Refused.ContainsKey(row.Key));

    /// <summary>
    /// [S-2302] A text box: 240 × 32; Enter or leaving it keeps what is typed (unless it cannot
    /// be kept: why, under the name, in the critical colour), Escape restores it; a form's field hands on
    /// every letter; a password's box never shows what it holds.
    /// </summary>
    private static Control Box(IInputPage page, PageRow row)
    {
        var edit = row.Edit!;
        if (edit.Masked)
        {
            var secret = new PasswordBox
            {
                Width = P.ControlWide,
                MinHeight = P.Control,
                PlaceholderText = edit.Placeholder,
                Password = edit.Fill?.Invoke() ?? string.Empty,
                IsEnabled = !row.Disabled,
                Tag = row.Key + "#box",
            };
            AutomationProperties.SetName(secret, row.Text);
            secret.PasswordChanged += (_, _) => Do(() => edit.Live?.Invoke(secret.Password));
            return secret;
        }

        var box = new TextBox
        {
            Text = edit.Initial,
            Width = P.ControlWide,
            MinHeight = P.Control,
            PlaceholderText = edit.Placeholder,
            VerticalContentAlignment = edit.Lines ? VerticalAlignment.Top : VerticalAlignment.Center,
            TextWrapping = edit.Lines ? TextWrapping.Wrap : TextWrapping.NoWrap,
            IsEnabled = !row.Disabled,
            InputScope = edit.Numeric ? new InputScope { Names = { new InputScopeName(InputScopeNameValue.Number) } } : null,
            Tag = row.Key + "#box",
        };
        AutomationProperties.SetName(box, row.Text);
        if (edit.Lines)
        {
            // [S-21288] Set after the box takes returns: before, it would keep the text's first line alone.
            box.AcceptsReturn = true;
            box.Text = edit.Initial;
            box.MinHeight = 2 * P.Control;
            box.MaxHeight = 5 * P.Control;
            box.Margin = new Thickness(0, Themia.Sdk.Kit.FamilySpace.S2, 0, Themia.Sdk.Kit.FamilySpace.S2);
            ScrollViewer.SetVerticalScrollBarVisibility(box, ScrollBarVisibility.Auto);
        }

        if (edit.Live is { } live)
        {
            box.TextChanged += (_, _) => Do(() => live(box.Text));
            return box;
        }

        void Keep()
        {
            // A box of several lines breaks them with carriage returns; what is kept breaks them with line feeds.
            var typed = (edit.Lines ? box.Text.ReplaceLineEndings("\n") : box.Text).Trim();
            if (typed == edit.Initial)
            {
                return;
            }

            if (edit.Reason(typed) is { } why)
            {
                page.Refused[row.Key] = why;
                page.Redraw();
                return;
            }

            page.Refused.Remove(row.Key);
            Do(() => edit.Commit(typed));
        }

        box.KeyDown += (_, e) =>
        {
            switch (e.Key)
            {
                case VirtualKey.Enter when !edit.Lines:
                    Keep();
                    e.Handled = true;
                    break;
                case VirtualKey.Escape when box.Text != edit.Initial:
                    box.Text = edit.Initial;
                    page.Refused.Remove(row.Key);
                    e.Handled = true;
                    break;
            }
        };
        box.LostFocus += (_, _) => Keep();
        return box;
    }
}
