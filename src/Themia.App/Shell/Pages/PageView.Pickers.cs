using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Windows.System;
using static Themia.App.Shell.RowFrame;
using I = Themia.Sdk.Kit.ShellMetrics.Inline;
using CP = Themia.Core.Settings.ColourPicker;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell;

/// <summary>
/// [S-2308] A card opened inside: an expander's rows, and the inline pickers (Karpo's §670..§676): a
/// choice's radio rows, a lookup's box over its results, a colour's swatches and custom picker, a font's
/// and an icon's picker. Never a popup or a drop-down: the picker stands in its card under a hairline on
/// the secondary card fill, its head showing what holds and a chevron.
/// </summary>
internal sealed partial class PageView
{
    /// <summary>
    /// [S-2308] A card that opens: its head (icon, name, what holds, a chevron) and, open, what it opens. [S-2303]
    /// <paramref name="inside"/> an opened card (Karpo's picker head in its expander, §682 <c>PanelRow.Folded</c>) it is
    /// folded until its head is clicked, its body unfolding under its line; the card's other rows stay as they are.
    /// [S-2351] A line that asks opens what it asks in place, the same way; a card asked at (a tool's question, a
    /// question after a step of its own) shows the question as its inner level until it is answered or closed.
    /// </summary>
    private StackPanel Expander(PageRow row, bool inside = false)
    {
        var asked = AskOf(row);
        // [S-20064] Greyed while it was open, it is shut: what it opens reaches nothing now.
        var open = !row.Disabled && (asked is not null || (row.Kind != SettingsRowKind.Ask && _nav.IsOpen(row.Key, inside)));
        void Toggle()
        {
            if (row.Kind == SettingsRowKind.Ask)
            {
                ToggleAsk(row.Key, row.Key, inside);
                return;
            }

            // [S-2351] A card asked at: its head closes the question, keeping nothing.
            if (asked is not null)
            {
                CloseAsk();
                return;
            }

            // [S-2303] Inside an opened card it unfolds or folds; on the page it is the one card open, and [S-2351] the section
            // asked closes (one open at a time).
            // ignore: whether it is open now; the drawing says it.
            _ = _nav.ToggleCard(row.Key, inside);
            if (!inside)
            {
                _question = null;
            }

            // [S-2347] The card with what it opened, scrolled only as far as it takes to stand whole in sight.
            Redraw(() =>
            {
                if (!open)
                {
                    Reveal(row.Key);
                }
            });
        }

        var card = new StackPanel();
        if (row.Kind == SettingsRowKind.Moment)
        {
            // [S-20124] A moment's head is its box, typed into: the button in it (and the rest of the row) opens.
            card.Children.Add(MomentField.Row(this, row, open, Toggle));
        }
        else
        {
            var head = Plain(new Button
            {
                Content = Lay(row, HeadEnd(row, open, inside), row.Caption, lead: row.Order is not null ? Grip(row) : null),
                IsEnabled = !row.Disabled,
                Tag = row.Key + "#head",
            });
            AutomationProperties.SetName(head, Said(row));
            head.Click += (_, _) => Toggle();
            ThingKeys(head, row, inside);
            card.Children.Add(head);
        }

        if (open)
        {
            card.Children.Add(Hairline());
            card.Children.Add(asked is { } section ? AskSection(section, row) : Body(row, inside));
        }

        return card;
    }

    /// <summary>
    /// [S-2308] [S-2317] A picker's head's end, as Karpo's <c>PickerHead</c>: what holds in Body and the secondary
    /// colour (a colour's swatch or a choice's picture 8 before its words), 12 before the chevron's room; the
    /// chevron, up while open. [S-2310] An expander's (a thing's) head: what it holds in Caption while shut (open,
    /// its rows say it: Karpo's §638), 12 before its icon buttons, those 4 apart before the chevron's room. [S-2351] A
    /// line that asks says what it holds as a picker's head does.
    /// </summary>
    private StackPanel HeadEnd(PageRow row, bool open, bool inside)
    {
        var end = new StackPanel { Orientation = Orientation.Horizontal };
        var expander = row.Kind == SettingsRowKind.Expander;
        var tools = row.Tools ?? [];
        TextBlock? said = null;
        if (row.Colour is { } colour)
        {
            var swatch = ColourField.Swatch(colour, colour.Mixed ? null : colour.Chosen, held: false, fill: colour.Fill);
            swatch.Margin = new Thickness(0, 0, Fluent.Space2, 0);
            swatch.Opacity = row.Disabled ? P.GreyedOpacity : 1;
            end.Children.Add(swatch);
            said = Said(colour.Mixed ? Str.Groups_Page_Mixed.Text() : colour.IsFill ? ColorChoice.DescribeFill(colour.Fill!, colour.Options) : ColorChoice.Describe(colour.Chosen, colour.Options), FamilyType.Body, row.Disabled);
        }
        else if (row.Value is { Length: > 0 } value && !(open && expander))
        {
            said = Said(value, expander ? FamilyType.Caption : FamilyType.Body, row.Disabled);
        }

        // [S-14322] What the picker holds pictured (an icon picker's chosen icon), as a choice's head says its choice.
        if (!(open && expander) && row.Shows?.Invoke() is FrameworkElement shows)
        {
            shows.VerticalAlignment = VerticalAlignment.Center;
            shows.Opacity = row.Disabled ? P.GreyedOpacity : 1;
            shows.Margin = said is not null ? new Thickness(0, 0, Fluent.Space2, 0) : tools.Count > 0 ? new Thickness(0, 0, P.Label, 0) : ToChevron;
            end.Children.Add(shows);
        }

        if (said is not null)
        {
            said.Margin = tools.Count > 0 ? new Thickness(0, 0, P.Label, 0) : ToChevron;
            end.Children.Add(said);
        }

        for (var i = 0; i < tools.Count; i++)
        {
            var button = ToolButton(this, row, tools[i], inside);
            button.Margin = i == tools.Count - 1 ? ToChevronRoom : new Thickness(0, 0, Fluent.Space1, 0);
            end.Children.Add(button);
        }

        end.Children.Add(ChevronOf(open ? Glyphs.ChevronUp : Glyphs.ChevronDown));
        return end;
    }

    /// <summary>
    /// [S-2308] What an opened card holds, one level further in than the row it opened under ([S-20120]);
    /// <paramref name="inside"/> a card, a picker's body square at its foot (more rows follow).
    /// </summary>
    private FrameworkElement Body(PageRow row, bool inside = false)
    {
        var level = row.Level + 1;
        if (row.Kind == SettingsRowKind.Expander)
        {
            // [S-2303] An expander's rows on its own card, one level in. [S-2349] Under a group's head (a heading with a glyph)
            // its rows one more; [S-20037] a row belonging to the one before it (an account's calendars) one more too.
            var rows = new StackPanel();
            var inner = row.Rows ?? [];
            var levels = SettingsRows.Levels(inner, level, r => r.Kind, r => r.Icon is not null, r => r.Inset);
            for (var i = 0; i < inner.Count; i++)
            {
                if (inner[i].Kind == SettingsRowKind.Break)
                {
                    rows.Children.Add(Hairline());
                    continue;
                }

                // [S-2308] Options standing open in the card: radio rows, more than six in columns.
                if (inner[i].Kind == SettingsRowKind.Radio)
                {
                    var run = inner.Skip(i).TakeWhile(r => r.Kind == SettingsRowKind.Radio).ToList();
                    rows.Children.Add(ChoiceField.Options(this, run, row.Key + "#" + i, levels[i]));
                    i += run.Count - 1;
                    continue;
                }

                rows.Children.Add(RowOf(inner[i], levels[i], first: i == 0 || inner[i - 1].Kind == SettingsRowKind.Break));
            }

            return rows;
        }

        FrameworkElement picker = row.Kind switch
        {
            SettingsRowKind.Choice => ChoiceField.Options(this, row.Rows ?? [], row.Key, level),
            SettingsRowKind.Lookup => _lookups.Open(row, level),
            SettingsRowKind.Colour => Within(ColourField.Open(row, P.WordsRoom(level)), level),
            SettingsRowKind.Moment => MomentField.Open(this, row, level),
            _ => PickerField.Open(this, row, level),
        };

        return Opened(picker, inside);
    }
}
