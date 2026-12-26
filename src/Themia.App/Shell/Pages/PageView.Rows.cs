using Microsoft.UI;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Settings;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Windows.System;
using static Themia.App.Shell.RowFrame;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell;

/// <summary>[S-2302] [S-2305] A page's rows, one builder per kind.</summary>
internal sealed partial class PageView
{
    /// <summary>A row: its body in a border that carries its key (a deep link lights it).</summary>
    private FrameworkElement RowOf(PageRow row, int level, bool inside, bool first)
    {
        row = row with { Level = level, Inside = inside };

        // [S-2317] A card's own lines carry no glyph of their setting, as Karpo's (§644): their names stand where every
        // row's does; a mark or a picture of their own stays.
        if (inside && !row.Marked && row.Kind is not (SettingsRowKind.Heading or SettingsRowKind.Radio) && !CommandField.Foot(row))
        {
            row = row with { Icon = null };
        }

        FrameworkElement body = row.Kind switch
        {
            SettingsRowKind.Toggle => SwitchField.Row(row),
            SettingsRowKind.Number => NumberField.Row(row),
            SettingsRowKind.Steps => StepSlider.Row(row),
            SettingsRowKind.Range => RangeSlider.Row(row),
            SettingsRowKind.Buttons => ButtonsField.Row(row),
            SettingsRowKind.Styles => StylesField.Row(row, _allStyles, ToggleStyles),
            SettingsRowKind.Text => TextField.Row(this, row),
            // [S-3727] One that asks first asks on its click.
            SettingsRowKind.Action when row.Question is { } question => Command(row with { Run = () => Confirm(question) }),
            SettingsRowKind.Action => Command(row),
            SettingsRowKind.Link => LinkField.Row(row),
            SettingsRowKind.Item => PartField.Row(this, row),
            SettingsRowKind.Note => NoteRow(row, first),
            SettingsRowKind.Gauges => new Border { Padding = new Thickness(P.IconAt, Fluent.Space1, P.EndInset, Fluent.Space4), Child = row.Picker?.Invoke() },
            SettingsRowKind.Tiles => new Border { Padding = new Thickness(P.IconAt, Fluent.Space3, P.EndInset, Fluent.Space3), Child = row.Picker?.Invoke() },
            SettingsRowKind.Heading => HeadingRow(row),
            SettingsRowKind.Radio => ChoiceField.Option(row),
            SettingsRowKind.SubPage => SubPageRow(row),
            SettingsRowKind.Ask or SettingsRowKind.Choice or SettingsRowKind.Lookup or SettingsRowKind.Colour or SettingsRowKind.Font or SettingsRowKind.Icon or SettingsRowKind.Looks or SettingsRowKind.Moment or SettingsRowKind.Expander
                => Expander(row, inside),
            SettingsRowKind.Preview => PreviewRow(row),
            _ => new Border(),
        };

        var ground = new Border { Child = body, Tag = row.Key + "#row", CornerRadius = new CornerRadius(P.CardRadius) };
        Marks(ground, row);
        return ground;
    }

    /// <summary>[S-24352] All the styles stand there, not the first eight alone.</summary>
    private bool _allStyles;

    /// <summary>[S-24352] All of the styles, or the first eight again: the keyboard stays on what asked.</summary>
    private void ToggleStyles()
    {
        _allStyles = !_allStyles;
        _signatures.Clear();
        Redraw();
    }

    private static FrameworkElement Command(PageRow row) => CommandField.Foot(row) ? CommandField.FootButton(row) : CommandField.Row(row);

    /// <summary>
    /// [S-2303] [S-11755] A sub-page's row: the whole row opens it; its icon buttons stand before the chevron, their keys working while the row has the keyboard (Delete).
    /// </summary>
    private Button SubPageRow(PageRow row)
    {
        var button = ClickRow(row, SubPageEnd(row), () => Push(row));
        if (row.Tools is { Count: > 0 } tools)
        {
            button.KeyDown += (_, e) =>
            {
                if (tools.FirstOrDefault(t => t.Shortcut == e.Key && !t.Disabled) is { } keyed)
                {
                    UseTool(keyed);
                    e.Handled = true;
                }
            };
        }

        return button;
    }

    /// <summary>[S-2317] A sub-page's end: its icon buttons 4 apart, its value in Caption, the chevron (a link's).</summary>
    private StackPanel? SubPageEnd(PageRow row)
    {
        var end = End(row.Value, Glyphs.ChevronRight, row.Disabled)!;
        var at = 0;
        foreach (var tool in row.Tools ?? [])
        {
            var button = ToolButton(this, row, tool, inside: false);
            button.Margin = new Thickness(0, 0, Fluent.Space1, 0);
            end.Children.Insert(at++, button);
        }

        return end;
    }

    /// <summary>[S-2307] A page of its own under this one: the keyboard on its first control.</summary>
    private void Push(PageRow row)
    {
        _nav.Push(row.Key);
        Redraw(() => FocusFirst());
    }

    /// <summary>[S-3728] [S-3561] Words only: under the row they follow (in at its name), or a card of their own.</summary>
    private FrameworkElement NoteRow(PageRow row, bool first)
    {
        if (row.Text.Length == 0)
        {
            return new Border();
        }

        if (row.Beside is { } beside)
        {
            return CommandField.BesideRow(row, beside);
        }

        if (row.Value is not null || row.Icon is not null)
        {
            // [S-3561] A reading: words (over its line, Karpo's note card, §579) and a value in Caption at its end.
            return Lay(row, End(row.Value, null, row.Disabled), row.Caption);
        }

        if (row.Bullet)
        {
            return Point(row, first);
        }

        var words = first ? Fluent.Text(FamilyType.Body, row.Danger ? "SystemFillColorCriticalBrush" : "TextFillColorSecondaryBrush") : CaptionText(row.Text, row.Danger);
        words.Text = row.Text;
        words.TextWrapping = TextWrapping.Wrap;
        words.IsTextSelectionEnabled = true;
        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = Fluent.Space2,
            Padding = first ? new Thickness(row.Inside ? P.WordsAt(row.Level) : P.IconAt, Fluent.Space3, P.EndInset, Fluent.Space3) : new Thickness(P.WordsAt(row.Level), 0, P.EndInset, Fluent.Space3),
        };
        if (row.Busy)
        {
            panel.Children.Add(new BusyMark());
        }

        panel.Children.Add(words);
        words.MaxWidth = P.WordsRoom(row.Level);
        return panel;
    }

    /// <summary>[S-20683] A point of a list: a bullet, then its words, a long one going on under them.</summary>
    private static Grid Point(PageRow row, bool first)
    {
        var bullet = Fluent.Text(FamilyType.Body);
        bullet.Text = "\u2022";
        AutomationProperties.SetAccessibilityView(bullet, AccessibilityView.Raw);
        var words = Fluent.Text(FamilyType.Body);
        words.Text = row.Text;
        words.TextWrapping = TextWrapping.Wrap;
        words.IsTextSelectionEnabled = true;
        Grid.SetColumn(words, 1);
        return new Grid
        {
            ColumnDefinitions = { new ColumnDefinition { Width = GridLength.Auto }, new ColumnDefinition() },
            ColumnSpacing = Fluent.Space2,
            Padding = new Thickness(P.WordsAt(row.Level), first ? Fluent.Space3 : 0, P.EndInset, Fluent.Space2),
            Children = { bullet, words },
        };
    }

    /// <summary>A heading over the rows of its card (a group of a sub-page).</summary>
    private static TextBlock HeadingRow(PageRow row)
    {
        var words = Fluent.Text(FamilyType.BodyStrong);
        words.Text = row.Text;
        words.Margin = new Thickness(row.Inside ? P.WordsAt(row.Level) : P.IconAt, Fluent.Space3, P.EndInset, Fluent.Space1);
        return words;
    }

    /// <summary>[S-2307] A sub-page's head: 32 tall, the back arrow and its title in BodyStrong; the whole of it goes back.</summary>
    private Button BackHead(string title)
    {
        var words = Fluent.Text(FamilyType.BodyStrong);
        words.Text = title;
        words.TextTrimming = TextTrimming.CharacterEllipsis;
        words.VerticalAlignment = VerticalAlignment.Center;
        var line = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = Fluent.Space2,
            Padding = new Thickness(Fluent.Space3, 0, Fluent.Space3, 0),
            Children = { UiLanguage.Mirrored(new FontIcon { Glyph = Glyphs.Back, FontSize = Fluent.IconSize }), words },
        };
        var head = Head("back", Str.Common_Back.Text(), line, () => Back());
        head.Height = P.BackHead;
        head.Margin = new Thickness(0, 0, 0, P.HeadingGap);
        return head;
    }

    /// <summary>
    /// [S-2340] The selection page's header card: 80 tall, a 48 tile with the kind's glyph, the name in
    /// Subtitle over a Caption line, its icon buttons (Cut, Copy, Remove) at its end.
    /// </summary>
    private Border HeaderCard(PageHeader header)
    {
        var tile = new Border
        {
            Width = P.HeaderTile,
            Height = P.HeaderTile,
            CornerRadius = new CornerRadius(P.CardRadius),
            Background = ShellBrush.Of(ShellRole.CardSecondary),
            Child = new FontIcon { Glyph = header.Glyph, FontSize = P.HeaderGlyph, Foreground = ShellBrush.Of(ShellRole.AccentText) },
        };
        var name = Fluent.Text(FamilyType.Title);
        name.Text = header.Name;
        name.TextTrimming = TextTrimming.CharacterEllipsis;

        var caption = CaptionText(header.Caption);
        caption.TextWrapping = TextWrapping.NoWrap;
        caption.TextTrimming = TextTrimming.CharacterEllipsis;
        ToolTipService.SetToolTip(caption, header.Caption);
        var named = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(P.IconAt, 0, Fluent.Space3, 0), Children = { name, caption } };

        var tools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Fluent.Space1, VerticalAlignment = VerticalAlignment.Center };
        var marks = new Canvas();
        foreach (var tool in header.Tools)
        {
            var run = tool.Run;
            Button? button = null;
            button = IconButton("header", tool, () =>
            {
                Do(run);
                if (tool.Said is { } said)
                {
                    DoneMark.Under(button!, marks, said);
                }
            });
            tools.Children.Add(button);
        }

        var grid = new Grid
        {
            Height = P.HeaderCard,
            Padding = new Thickness(P.IconAt, 0, P.EndInset, 0),
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Auto },
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                new ColumnDefinition { Width = GridLength.Auto },
            },
            Children = { tile, named, tools, marks },
        };
        tile.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(named, 1);
        Grid.SetColumn(tools, 2);
        Grid.SetColumn(marks, 2);
        return new Border
        {
            Child = grid,
            Background = ShellBrush.Of(ShellRole.CardFill),
            BorderBrush = ShellBrush.Of(ShellRole.CardStroke),
            BorderThickness = new Thickness(FamilyShape.Hairline),
            CornerRadius = new CornerRadius(P.CardRadius),
            Margin = new Thickness(0, 0, 0, P.CardGap),
            Tag = "header#card",
        };
    }
}
