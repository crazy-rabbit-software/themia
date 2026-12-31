using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using I = Themia.Sdk.Kit.ShellMetrics.Inline;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell;

/// <summary>
/// [S-20121] What every input of a settings page is set in: a row's columns, its words, the chevron and the value at its end,
/// the ground a row opens on, and the one place its level becomes an indent (<see cref="Lay"/> for a row,
/// <see cref="Within{T}"/> for what is no row; <c>ShellMetrics.Page.WordsAt</c>, [S-20120]).
/// </summary>
internal static class RowFrame
{
    /// <summary>The thin chevron at a row's end.</summary>
    public const double Chevron = ShellMetrics.Chevron;

    /// <summary>
    /// [S-2305] A row's three columns: its icon at 16, its name at 48 (a caption under it makes the row
    /// 60 tall), its control ending 16 from the card's end; [S-2317] a thing put in order its handle
    /// (<paramref name="lead"/>) before its icon, which with its name stands where every row's does ([S-20641]).
    /// </summary>
    public static Grid Lay(PageRow row, UIElement? end, string? caption, bool critical = false, string? text = null, FrameworkElement? lead = null)
    {
        var grid = new Grid
        {
            MinHeight = SettingsRows.Height(caption is { Length: > 0 } || row.ForAll is not null),
            Padding = new Thickness(P.IconAt + P.Indent(row.Level), 0, P.EndInset, 0),
            ColumnSpacing = 0,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = new GridLength(P.NameAt - P.IconAt) },
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                new ColumnDefinition { Width = GridLength.Auto },
            },
        };

        if (lead is not null)
        {
            lead.HorizontalAlignment = HorizontalAlignment.Left;
            lead.VerticalAlignment = VerticalAlignment.Center;
            lead.Margin = new Thickness(P.HandleIn - P.IconAt, 0, 0, 0);
            grid.Children.Add(lead);
        }

        if (row.Icon?.Invoke() is { } icon)
        {
            if (icon is IconElement glyph && row.Danger)
            {
                glyph.Foreground = ThemeBrush.Of("SystemFillColorCriticalBrush", Colors.IndianRed);
            }

            var slot = IconSlot(icon, row.Disabled);
            slot.HorizontalAlignment = HorizontalAlignment.Left;
            grid.Children.Add(slot);
        }

        // A caption of several lines makes the row taller, never reaches its card's edge.
        var edge = caption is { Length: > 0 } ? Fluent.Space2 : 0;
        var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, edge, Fluent.Space3, edge) };
        var name = BodyText(text ?? row.Text, row.Danger);
        if (row.Disabled)
        {
            // Greyed as Windows greys a setting that cannot be changed now.
            name.Foreground = ThemeBrush.Of("TextFillColorDisabledBrush", Colors.Gray);
        }

        words.Children.Add(name);
        if (caption is { Length: > 0 })
        {
            words.Children.Add(CaptionText(caption, critical));
        }

        if (row.ForAll is { } everyone)
        {
            words.Children.Add(ForAll(everyone));
        }

        Grid.SetColumn(words, 1);
        grid.Children.Add(words);

        if (end is FrameworkElement control)
        {
            control.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(control, 2);
            grid.Children.Add(control);
        }

        return grid;
    }

    /// <summary>
    /// [S-2377] An icon in its slot, the one way a page puts one (a row's icon column, a foot button's, a button beside a
    /// row's, an option's): <see cref="P.IconSlot"/> square, a glyph drawn at <see cref="P.IconGlyph"/> whatever size it
    /// was built at, anything larger still scaled down into the slot, never cut by it. A widget's entries build their glyph
    /// for a menu (<c>ItemMenu.IconFor</c>: WinUI's FontIcon at its 20, which a menu's own icon slot scales); a fixed 16 box
    /// cut it 4 off its end and 2 off its top and foot (owner, 2026-11-19: "in the settings pages the icons show clipped").
    /// [S-20127] <paramref name="greyed"/>, it is dimmed with its row's words: a glyph in their colour, a picture faded.
    /// </summary>
    public static Viewbox IconSlot(UIElement icon, bool greyed = false)
    {
        if (icon is FontIcon glyph)
        {
            glyph.FontSize = P.IconGlyph;
            if (greyed)
            {
                glyph.Foreground = ThemeBrush.Of("TextFillColorDisabledBrush", Colors.Gray);
            }
        }
        else if (greyed)
        {
            icon.Opacity = P.GreyedOpacity;
        }

        if (icon is FrameworkElement shaped)
        {
            shaped.HorizontalAlignment = HorizontalAlignment.Center;
            shaped.VerticalAlignment = VerticalAlignment.Center;
        }

        return new Viewbox
        {
            Width = P.IconSlot,
            Height = P.IconSlot,
            Stretch = Stretch.Uniform,
            StretchDirection = StretchDirection.DownOnly,
            VerticalAlignment = VerticalAlignment.Center,
            Child = icon,
        };
    }

    /// <summary>
    /// [S-2317] What stands at a row's end, as Karpo's painter sets it: its value in Caption and the secondary
    /// colour (a link's, a reading's, a shut expander's), 12 before the chevron's room; the chevron's middle 20
    /// in from the control's end.
    /// </summary>
    public static StackPanel? End(string? value, string? glyph, bool greyed = false)
    {
        if (value is null && glyph is null)
        {
            return null;
        }

        var end = new StackPanel { Orientation = Orientation.Horizontal };
        if (value is { Length: > 0 })
        {
            var words = Said(value, FamilyType.Caption, greyed);
            if (glyph is not null)
            {
                words.Margin = ToChevron;
            }

            end.Children.Add(words);
        }

        if (glyph is not null)
        {
            end.Children.Add(ChevronOf(glyph));
        }

        return end;
    }

    /// <summary>[S-2317] A value said at a row's end in <paramref name="type"/>, the secondary colour, cut short past the value column; [S-20127] a greyed row's with its name.</summary>
    public static TextBlock Said(string value, Themia.Core.Widgets.TypeStep type, bool greyed = false)
    {
        var words = Fluent.Text(type, greyed ? "TextFillColorDisabledBrush" : "TextFillColorSecondaryBrush");
        words.Text = value;
        words.MaxWidth = P.ControlWide;
        words.TextTrimming = TextTrimming.CharacterEllipsis;
        words.VerticalAlignment = VerticalAlignment.Center;
        return words;
    }

    /// <summary>The words a row is said by (a tooltip, a screen reader).</summary>
    public static string Said(PageRow row) => string.Join(", ", new[] { row.Text, row.Value, row.ForAll }.Where(w => w is { Length: > 0 }));

    /// <summary>
    /// [S-2317] A chevron whose middle stands 20 in from its control's end (Karpo's <c>ChevronIn</c>): a 12 glyph,
    /// 14 off the end.
    /// </summary>
    public static FrameworkElement ChevronOf(string glyph)
    {
        var chevron = UiLanguage.Mirrored(new FontIcon { Glyph = glyph, FontSize = Chevron, VerticalAlignment = VerticalAlignment.Center });
        chevron.Margin = new Thickness(0, 0, P.ChevronOff, 0);
        return chevron;
    }

    /// <summary>[S-2317] What stands before a chevron's room (a value, a thing's last button) ends 12 before it: Karpo's <c>Label</c> before <c>ChevronRoom</c>.</summary>
    public static Thickness ToChevron => new(0, 0, P.ChevronRoom + P.Label - P.ChevronOff - Chevron, 0);

    /// <summary>[S-2317] The last of a thing's buttons ends where the chevron's room starts.</summary>
    public static Thickness ToChevronRoom => new(0, 0, P.ChevronRoom - P.ChevronOff - Chevron, 0);

    /// <summary>
    /// A row that is one button (an action, a link, a sub-page, a picker's head): no fill at rest, the
    /// subtle fills under the pointer and pressed, the whole row the target.
    /// </summary>
    public static T Plain<T>(T button)
        where T : ButtonBase
    {
        button.HorizontalAlignment = HorizontalAlignment.Stretch;
        button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        button.VerticalContentAlignment = VerticalAlignment.Stretch;
        button.Padding = new Thickness(0);
        button.BorderThickness = new Thickness(0);
        button.CornerRadius = new CornerRadius(P.CardRadius);
        button.MinHeight = 0;

        var clear = ThemeBrush.Of("SubtleFillColorTransparentBrush", Colors.Transparent);
        var hover = ThemeBrush.Of("SubtleFillColorSecondaryBrush", Colors.Gray);
        var pressed = ThemeBrush.Of("SubtleFillColorTertiaryBrush", Colors.DimGray);
        var text = ThemeBrush.Of("TextFillColorPrimaryBrush", Colors.White);
        var name = button is ToggleButton ? "ToggleButton" : "Button";
        foreach (var state in new[] { string.Empty, "Checked" })
        {
            if (state.Length > 0 && button is not ToggleButton)
            {
                continue;
            }

            button.Resources[name + "Background" + state] = clear;
            button.Resources[name + "Background" + state + "PointerOver"] = hover;
            button.Resources[name + "Background" + state + "Pressed"] = pressed;
            button.Resources[name + "Background" + state + "Disabled"] = clear;
            button.Resources[name + nameof(Control.BorderBrush) + state] = clear;
            button.Resources[name + nameof(Control.BorderBrush) + state + "PointerOver"] = clear;
            button.Resources[name + nameof(Control.BorderBrush) + state + "Pressed"] = clear;
            button.Resources[name + nameof(Control.BorderBrush) + state + "Disabled"] = clear;
            button.Resources[name + "Foreground" + state] = text;
            button.Resources[name + "Foreground" + state + "PointerOver"] = text;
            button.Resources[name + "Foreground" + state + "Pressed"] = text;
        }

        return button;
    }

    /// <summary>
    /// [S-2302] A row that is a click: an action, a sub-page, a card's head that opens (its grip the <paramref name="lead"/>); a
    /// danger's words in the critical colour.
    /// </summary>
    public static Button ClickRow(PageRow row, UIElement? end, Action? run, FrameworkElement? lead = null)
        => Head(row.Key, Said(row), Lay(row, end, row.Caption, lead: lead), run, !row.Disabled);

    /// <summary>A head that is one button, keyed <paramref name="key"/>, holding <paramref name="content"/> and said as <paramref name="name"/>.</summary>
    public static Button Head(string key, string name, UIElement content, Action? run, bool enabled = true)
    {
        var button = Plain(new Button { Content = content, IsEnabled = enabled, Tag = key + "#head" });
        AutomationProperties.SetName(button, name);
        button.Click += (_, _) => Do(run);
        return button;
    }

    /// <summary>[S-3549] An icon button at a row's end: its words the tooltip and its name; [S-2351] one that asks first asks in its card.</summary>
    public static Button ToolButton(IInputPage page, PageRow row, PageTool tool, bool inside)
        => IconButton(row.Key, tool, () => page.UseTool(tool));

    /// <summary>An icon button of what is keyed <paramref name="key"/> (a row, the header card): its words the tooltip and its name.</summary>
    public static Button IconButton(string key, PageTool tool, Action run)
    {
        var button = Plain(new Button
        {
            Content = UiLanguage.Mirrored(new FontIcon { Glyph = tool.Glyph, FontSize = Fluent.IconSize }),
            Width = P.Control,
            Height = P.Control,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            IsEnabled = !tool.Disabled,
            Tag = key + "#" + tool.Key,
        });
        button.HorizontalAlignment = HorizontalAlignment.Right;
        ToolTipService.SetToolTip(button, tool.Name);
        AutomationProperties.SetName(button, tool.Name);
        button.Click += (_, _) => run();
        return button;
    }

    /// <summary>A Caption line in the secondary colour (a row's second line, a lookup's status).</summary>
    public static TextBlock CaptionText(string text, bool critical = false)
    {
        var words = Fluent.Text(FamilyType.Caption, critical ? "SystemFillColorCriticalBrush" : "TextFillColorSecondaryBrush");
        words.Text = text;
        words.TextWrapping = TextWrapping.Wrap;
        return words;
    }

    /// <summary>
    /// [S-20661] The mark of a setting stored once for several widgets, the same on every page that has one: a globe and whom
    /// it is for ("All weather widgets") in Caption under the setting's name.
    /// </summary>
    private static StackPanel ForAll(string everyone)
    {
        var words = CaptionText(everyone);
        words.TextWrapping = TextWrapping.NoWrap;
        words.TextTrimming = TextTrimming.CharacterEllipsis;
        return new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = Fluent.Space1,
            Children =
            {
                new FontIcon { Glyph = Glyphs.Globe, FontSize = Chevron, Foreground = words.Foreground, VerticalAlignment = VerticalAlignment.Center },
                words,
            },
        };
    }

    /// <summary>A Body line, trimmed with an ellipsis.</summary>
    public static TextBlock BodyText(string text, bool danger = false)
    {
        var words = Fluent.Text(FamilyType.Body, danger ? "SystemFillColorCriticalBrush" : "TextFillColorPrimaryBrush");
        words.Text = text;
        words.TextTrimming = TextTrimming.CharacterEllipsis;
        words.TextWrapping = TextWrapping.NoWrap;
        words.VerticalAlignment = VerticalAlignment.Center;
        return words;
    }

    public static Rectangle Hairline() => new()
    {
        Height = FamilyShape.Hairline,
        HorizontalAlignment = HorizontalAlignment.Stretch,
        Fill = ShellBrush.Of(ShellRole.CardStroke),
    };

    /// <summary>
    /// [S-2308] The ground of what a row opened: the secondary card fill across the card, 12 over and under what stands on it;
    /// what stands on it takes its own level's x ([S-20120]). Square at its foot <paramref name="inside"/> a card.
    /// </summary>
    public static Border Opened(FrameworkElement body, bool inside)
    {
        var ground = Ground(body, inside);
        ground.Padding = new Thickness(0, I.Pad, 0, I.Pad);
        return ground;
    }

    /// <summary>[S-22969] The ground alone, for rows, which keep their own room over and under them. See-through: one inside another is a step further off the card.</summary>
    public static Border Ground(FrameworkElement body, bool inside) => new()
    {
        Background = ShellBrush.Of(ShellRole.CardSecondary),
        CornerRadius = inside ? new CornerRadius(0) : new CornerRadius(0, 0, P.CardRadius, P.CardRadius),
        Child = body,
    };

    /// <summary>[S-20120] What is no row of its own (a box, swatches, a list) from where <paramref name="level"/>'s words start to where the card's controls end.</summary>
    public static T Within<T>(T part, int level)
        where T : FrameworkElement
    {
        part.Margin = new Thickness(P.WordsAt(level), part.Margin.Top, P.EndInset, part.Margin.Bottom);
        return part;
    }

    /// <summary>Run what a row does: an exception is logged, never raised out of a click.</summary>
    public static void Do(Action? run)
    {
        try
        {
            run?.Invoke();
        }
        catch (Exception ex)
        {
            Log.Error("pages", "a page's row failed", ex);
        }
    }
}
