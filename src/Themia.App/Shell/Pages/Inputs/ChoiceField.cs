using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Settings;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using static Themia.App.Shell.RowFrame;
using I = Themia.Sdk.Kit.ShellMetrics.Inline;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell;

/// <summary>[S-2308] [S-20121] A choice's options, standing in the card they opened in: radio rows, their circles where the choice's name starts ([S-20640]).</summary>
internal static class ChoiceField
{
    /// <summary>
    /// [S-2308] A choice's options: radio rows 36 tall; more than six in up to three columns, each at least 180 wide.
    /// Their radio group is the choice's own (<paramref name="group"/>, its row's key): one name shared by every
    /// choice on the page made them one group, so the page showed one option of all its choices checked.
    /// </summary>
    public static FrameworkElement Options(IInputPage page, IReadOnlyList<PageRow> options, string group, int level)
    {
        var radios = options.Where(o => o.Kind == SettingsRowKind.Radio).ToList();
        var columns = radios.Count <= I.InColumn ? 1 : Math.Min(I.Columns, (int)Math.Floor(P.WordsRoom(level) / I.OptionLeast));
        columns = Math.Max(1, Math.Min(columns, (radios.Count + I.InColumn - 1) / I.InColumn));
        var perColumn = (radios.Count + columns - 1) / Math.Max(1, columns);

        var grid = Within(new Grid(), level);
        for (var c = 0; c < columns; c++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        }

        for (var r = 0; r < perColumn; r++)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        }

        // [S-20640] One option with an icon, and every name stands after an icon's room.
        var pictured = radios.Exists(r => r.Icon is not null);
        for (var i = 0; i < radios.Count; i++)
        {
            var radio = Option(radios[i], pictured);
            radio.Margin = new Thickness(0);
            radio.GroupName = group;
            Grid.SetColumn(radio, i / perColumn);
            Grid.SetRow(radio, i % perColumn);
            grid.Children.Add(radio);
        }

        var rest = options.Where(o => o.Kind != SettingsRowKind.Radio && o.Kind != SettingsRowKind.Break).ToList();
        if (rest.Count == 0)
        {
            return grid;
        }

        var stack = new StackPanel { Children = { grid } };
        foreach (var other in rest)
        {
            stack.Children.Add(page.RowOf(other, level, first: false));
        }

        return stack;
    }

    /// <summary>
    /// [S-2308] An option standing open: a radio row 36 tall, its icon (a view's mark) before its words; without one, where
    /// others of its choice are <paramref name="pictured"/>, that room is kept ([S-20640]).
    /// </summary>
    public static RadioButton Option(PageRow row, bool pictured = false)
    {
        var content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Fluent.Space2 };
        if (row.Icon?.Invoke() is { } icon)
        {
            content.Children.Add(IconSlot(icon));
        }
        else if (pictured)
        {
            content.Children.Add(new Border { Width = P.IconSlot, Height = P.IconSlot });
        }

        content.Children.Add(BodyText(row.Text));
        var radio = new RadioButton
        {
            Content = content,
            IsChecked = row.Holds,
            IsEnabled = !row.Disabled,
            MinHeight = ShellMetrics.Inline.Option,
            MinWidth = 0,
            Padding = new Thickness(Fluent.Space2, 0, 0, 0),
            Margin = OptionMargin(row),
            VerticalContentAlignment = VerticalAlignment.Center,
            Tag = row.Key + "#head",

            // A group of its own unless its choice names one (Options): never a group shared with another choice's.
            GroupName = row.Key,
        };
        radio.Click += (_, _) => Do(row.Run);
        return radio;
    }

    /// <summary>[S-20120] An option's sides: its dot in the icon column on the page, where its level's names start in what a row opened.</summary>
    public static Thickness OptionMargin(PageRow row) => new(row.Inside ? P.WordsAt(row.Level) : P.IconAt, 0, P.EndInset, 0);
}
