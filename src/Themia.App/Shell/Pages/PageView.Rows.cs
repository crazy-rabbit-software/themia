using Microsoft.UI;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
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
    private FrameworkElement RowOf(PageRow row, int level, bool first)
    {
        var inside = level > 0;
        row = row with { Level = level };

        // [S-2317] A card's own lines carry no glyph of their setting, as Karpo's (§644): their names stand where every
        // row's does; a mark or a picture of their own stays, and a group's head keeps its glyph.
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
            SettingsRowKind.Text => TextField.Row(this, row),
            SettingsRowKind.Action => CommandField.Foot(row) ? CommandField.FootButton(row) : CommandField.Row(row),
            SettingsRowKind.Link => LinkField.Row(row),
            SettingsRowKind.Item => PartField.Row(this, row),
            SettingsRowKind.Note => NoteRow(row, first),
            SettingsRowKind.Heading => HeadingRow(row),
            SettingsRowKind.Radio => ChoiceField.Option(row),
            SettingsRowKind.SubPage => SubPageRow(row),
            SettingsRowKind.Ask or SettingsRowKind.Choice or SettingsRowKind.Lookup or SettingsRowKind.Colour or SettingsRowKind.Font or SettingsRowKind.Icon or SettingsRowKind.Moment or SettingsRowKind.Expander
                => Expander(row, inside),
            SettingsRowKind.Preview => PreviewRow(row),
            _ => new Border(),
        };

        // [S-2351] A row that does not open (an action, a sub-page's row, an item) holds what is asked at it (a question after
        // a step of its own, one of its tools') under it, in place: its hairline, then the section.
        if (row.Kind != SettingsRowKind.Ask && !Opens(row.Kind) && AskOf(row) is { } asked)
        {
            body = new StackPanel { Children = { body, Hairline(), AskSection(asked, row) } };
        }

        return new Border { Child = body, Tag = row.Key + "#row", CornerRadius = new CornerRadius(P.CardRadius) };
    }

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
                    UseTool(row, keyed, inside: false);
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

        var words = first ? Fluent.Text(FamilyType.Body, row.Danger ? "SystemFillColorCriticalBrush" : "TextFillColorSecondaryBrush") : CaptionText(row.Text, row.Danger);
        words.Text = row.Text;
        words.TextWrapping = TextWrapping.Wrap;
        words.IsTextSelectionEnabled = true;
        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = Fluent.Space2,
            Padding = first ? new Thickness(row.Level > 0 ? P.WordsAt(row.Level) : P.IconAt, Fluent.Space3, P.EndInset, Fluent.Space3) : new Thickness(P.WordsAt(row.Level), 0, P.EndInset, Fluent.Space3),
        };
        if (row.Busy)
        {
            panel.Children.Add(new ProgressRing { IsActive = true, Width = Fluent.IconSize, Height = Fluent.IconSize });
        }

        panel.Children.Add(words);
        words.MaxWidth = P.WordsRoom(row.Level);
        return panel;
    }

    /// <summary>
    /// A heading over the rows of its card (a group of a sub-page); [S-2349] one with a glyph a group's head (Karpo's
    /// §685): a line of its own, its glyph in the icon column and its words semibold where the rows' names start.
    /// </summary>
    private static FrameworkElement HeadingRow(PageRow row)
    {
        var words = Fluent.Text(FamilyType.BodyStrong);
        words.Text = row.Text;
        if (row.Icon is null)
        {
            words.Margin = new Thickness(row.Level > 0 ? P.WordsAt(row.Level) : P.IconAt, Fluent.Space3, P.EndInset, Fluent.Space1);
            return words;
        }

        var head = Lay(row, null, null);
        if (head.Children.OfType<StackPanel>().FirstOrDefault()?.Children.FirstOrDefault() is TextBlock name)
        {
            name.FontWeight = words.FontWeight;
        }

        return head;
    }

    /// <summary>[S-2307] A sub-page's head: 32 tall, the back arrow and its title in BodyStrong; the whole of it goes back.</summary>
    private Button BackHead(string title)
    {
        var words = Fluent.Text(FamilyType.BodyStrong);
        words.Text = title;
        words.TextTrimming = TextTrimming.CharacterEllipsis;
        words.VerticalAlignment = VerticalAlignment.Center;
        var head = Plain(new Button
        {
            Content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = Fluent.Space2,
                Padding = new Thickness(Fluent.Space3, 0, Fluent.Space3, 0),
                Children = { UiLanguage.Mirrored(new FontIcon { Glyph = Glyphs.Back, FontSize = Fluent.IconSize }), words },
            },
            Height = P.BackHead,
            Margin = new Thickness(0, 0, 0, P.HeadingGap),
            Tag = "back#head",
        });
        AutomationProperties.SetName(head, Str.Common_Back.Text());
        head.Click += (_, _) => Back();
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
        foreach (var tool in header.Tools)
        {
            var button = Plain(new Button
            {
                Content = new FontIcon { Glyph = tool.Glyph, FontSize = Fluent.IconSize },
                Width = P.Control,
                Height = P.Control,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                IsEnabled = !tool.Disabled,
                Tag = "header#" + tool.Key,
            });
            ToolTipService.SetToolTip(button, tool.Name);
            AutomationProperties.SetName(button, tool.Name);
            var run = tool.Run;
            button.Click += (_, _) => Do(run);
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
            Children = { tile, named, tools },
        };
        tile.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(named, 1);
        Grid.SetColumn(tools, 2);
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
