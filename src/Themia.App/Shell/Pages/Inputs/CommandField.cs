using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Core.Settings;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using static Themia.App.Shell.RowFrame;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell;

/// <summary>[S-2318] [S-20121] A row that acts: a card with a button of its words at its end, or its button alone.</summary>
internal static class CommandField
{
    /// <summary>
    /// [S-2318] A row that only acts with nothing to say before its button (Karpo's <c>PanelRow.Foot</c>, §578): its
    /// button alone, no card round it.
    /// </summary>
    public static bool Foot(PageRow row) => row.Kind == SettingsRowKind.Action && row.Caption is not { Length: > 0 };

    /// <summary>
    /// [S-2318] A row that says what it does (Karpo's §521): a card, its icon and what it does in Body before a
    /// standard button at its end whose words are the row's (12 either side, 120 to 240 wide), its value in Caption
    /// 12 before the button. [S-2351] A row that asks first is no action: it asks in place (an expander's head).
    /// </summary>
    public static FrameworkElement Row(PageRow row)
    {
        var end = new StackPanel { Orientation = Orientation.Horizontal };
        if (row.Value is { Length: > 0 } value)
        {
            var said = Said(value, FamilyType.Caption, row.Disabled);
            said.Margin = new Thickness(0, 0, P.Label, 0);
            end.Children.Add(said);
        }

        end.Children.Add(RowButton(row, row.Text, null, row.Run, row.Key + "#head"));
        return Lay(row with { Caption = null }, end, null, text: row.Caption);
    }

    /// <summary>
    /// [S-2318] A row that only acts, its button alone (Karpo's §578 foot): no card, a hyperlink button's look —
    /// no fill nor rim until pointed at, its glyph and its words in the accent's text colour (the critical colour
    /// for a danger); on a page from the cards' start, in a card's opened level its glyph where its rows' names
    /// start. Its value is its tooltip.
    /// </summary>
    public static Button FootButton(PageRow row)
    {
        var ink = row.Disabled ? ThemeBrush.Of("TextFillColorDisabledBrush", Colors.Gray) : row.Danger ? ThemeBrush.Of("SystemFillColorCriticalBrush", Colors.IndianRed) : ShellBrush.Of(ShellRole.AccentText);
        var content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Fluent.Space2 };
        if (row.Icon?.Invoke() is { } icon)
        {
            if (icon is IconElement glyph)
            {
                glyph.Foreground = ink;
            }

            content.Children.Add(IconSlot(icon, row.Disabled));
        }

        var words = Fluent.Text(FamilyType.Body);
        words.Foreground = ink;
        words.Text = row.Text;
        words.VerticalAlignment = VerticalAlignment.Center;
        words.TextTrimming = TextTrimming.CharacterEllipsis;
        content.Children.Add(words);
        var button = Plain(new Button
        {
            Content = content,
            Height = P.Control,
            IsEnabled = !row.Disabled,
            Tag = row.Key + "#head",
        });
        button.HorizontalAlignment = HorizontalAlignment.Left;
        button.HorizontalContentAlignment = HorizontalAlignment.Left;
        button.VerticalContentAlignment = VerticalAlignment.Center;

        // [S-20501] After Plain, which clears the padding: its words start where the names of the rows round it do.
        // On a page its plate stands out by as much as it is padded, so neither edge of it cuts into the words.
        button.Padding = row.Inside ? new Thickness(P.FootPad, 0, P.FootPad, 0) : new Thickness(Fluent.Space2, 0, Fluent.Space2, 0);
        button.Margin = row.Inside ? new Thickness(P.FootAt(row.Level), Fluent.Space1, 0, Fluent.Space1) : new Thickness(-Fluent.Space2, 0, 0, 0);
        button.Resources["ButtonForegroundDisabled"] = ThemeBrush.Of("TextFillColorDisabledBrush", Colors.Gray);
        AutomationProperties.SetName(button, Said(row));
        if (row.Value is { Length: > 0 } value)
        {
            ToolTipService.SetToolTip(button, value);
        }

        button.Click += (_, _) =>
        {
            Do(row.Run);
            if (row.Said is { } said)
            {
                DoneMark.In(button, said);
            }
        };
        return button;
    }

    /// <summary>
    /// [S-2318] A reading or a note that has buttons standing in its line (Karpo's §638 <c>Beside</c>: Lometics'
    /// site beside its name): at the line's end, several as wide as their words so that the row's own keep their room.
    /// </summary>
    public static FrameworkElement BesideRow(PageRow row)
    {
        var end = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Fluent.Space2 };
        foreach (var beside in row.Beside)
        {
            var button = RowButton(beside, beside.Text, null, beside.Run, beside.Key + "#beside");
            if (row.Beside.Count > 1)
            {
                button.MinWidth = 0;
            }

            if (beside.Caption is { Length: > 0 } does)
            {
                AutomationProperties.SetName(button, does);
                ToolTipService.SetToolTip(button, does);
            }

            if (beside.Icon?.Invoke() is { } icon)
            {
                ((StackPanel)button.Content).Children.Insert(0, IconSlot(icon, beside.Disabled));
            }

            end.Children.Add(button);
        }

        return Lay(row, end, row.Caption);
    }

    /// <summary>[S-2318] A standard button of words (and a chevron after them), 120 to 240 wide, its words the critical colour's for a danger.</summary>
    private static Button RowButton(PageRow row, string words, string? chevron, Action? run, string tag)
    {
        var said = BodyText(words, row.Danger);
        if (row.Disabled)
        {
            said.Foreground = ThemeBrush.Of("TextFillColorDisabledBrush", Colors.Gray);
        }

        var content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Fluent.Space2, HorizontalAlignment = HorizontalAlignment.Center };
        content.Children.Add(said);
        if (chevron is not null)
        {
            content.Children.Add(UiLanguage.Mirrored(new FontIcon { Glyph = chevron, FontSize = Chevron, VerticalAlignment = VerticalAlignment.Center }));
        }

        var button = new Button
        {
            Content = content,
            MinWidth = P.ActionLeast,
            MaxWidth = P.ButtonMost,
            Height = P.Control,
            Padding = new Thickness(P.Label, 0, P.Label, 0),
            IsEnabled = !row.Disabled,
            Tag = tag,
        };
        AutomationProperties.SetName(button, words);
        ToolTipService.SetToolTip(button, words);
        button.Click += (_, _) => Do(run);
        return button;
    }
}
