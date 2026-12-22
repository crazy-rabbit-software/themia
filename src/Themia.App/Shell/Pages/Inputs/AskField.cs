using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Settings;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Windows.System;
using static Themia.App.Shell.RowFrame;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell;

/// <summary>[S-2351] [S-20121] What a row asks in place: a line of text with its accept, or an "are you sure?".</summary>
internal static class AskField
{
    /// <summary>
    /// [S-2351] [S-3721] A line of text asked: the field (what it holds, selected as it opens; its hint while empty) with
    /// the accept at its end in its own words, greyed while what is typed is refused, and why under the field (nothing
    /// said while it is only empty). Enter gives it as the accept does (<paramref name="give"/>, false: not kept); Escape
    /// (<paramref name="cancel"/>) closes it. What is typed outlives a drawing (<paramref name="held"/>, <paramref name="typed"/>).
    /// </summary>
    public static StackPanel Line(string key, PageEdit edit, string said, string? held, Action<string> typed, Func<string, bool> give, Action cancel)
    {
        var box = new TextBox
        {
            Text = held ?? edit.Initial,
            PlaceholderText = edit.Placeholder,
            MinHeight = P.Control,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Center,
            Tag = key + "#field",
        };
        AutomationProperties.SetName(box, said);

        var words = edit.Accept ?? Str.Common_Done.Text();
        var accept = new Button
        {
            Content = words,
            MinWidth = P.ActionLeast,
            MaxWidth = P.ButtonMost,
            Height = P.Control,
            Padding = new Thickness(P.Label, 0, P.Label, 0),
            Margin = new Thickness(Fluent.Space2, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Top,
            Tag = key + "#accept",
        };
        FluentLayout.ApplyStyle(accept, "AccentButtonStyle");
        AutomationProperties.SetName(accept, words);
        Grid.SetColumn(accept, 1);

        var why = CaptionText(string.Empty, critical: true);
        void Check()
        {
            var reason = edit.Reason(box.Text);
            accept.IsEnabled = reason is null;
            why.Text = reason ?? string.Empty;
            why.Visibility = reason is { Length: > 0 } ? Visibility.Visible : Visibility.Collapsed;
        }

        void Give()
        {
            if (!give(box.Text))
            {
                Check();
            }
        }

        box.TextChanged += (_, _) =>
        {
            typed(box.Text);
            Check();
        };
        box.KeyDown += (_, e) =>
        {
            switch (e.Key)
            {
                case VirtualKey.Enter:
                    Give();
                    e.Handled = true;
                    break;
                case VirtualKey.Escape:
                    cancel();
                    e.Handled = true;
                    break;
            }
        };
        accept.Click += (_, _) => Give();
        Check();

        var line = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                new ColumnDefinition { Width = GridLength.Auto },
            },
            Children = { box, accept },
        };
        return new StackPanel { Spacing = Fluent.Space1, Children = { line, why } };
    }

    /// <summary>
    /// [S-2351] [S-3727] An "are you sure?": the question, what goes with it under it in Caption, then its action (the
    /// accent's, the critical colour's for a danger) and Cancel. Only the action does it; Cancel or Escape closes it.
    /// </summary>
    public static StackPanel Question(string key, PageQuestion question, Action accepted, Action cancelled)
    {
        var asked = Fluent.Text(FamilyType.Body, "TextFillColorPrimaryBrush");
        asked.Text = question.Question;
        asked.TextWrapping = TextWrapping.Wrap;
        var stack = new StackPanel { Spacing = Fluent.Space1, Children = { asked } };
        if (question.Detail is { Length: > 0 } detail)
        {
            stack.Children.Add(CaptionText(detail));
        }

        var accept = new Button
        {
            Content = question.Accept,
            MinWidth = P.ActionLeast,
            MaxWidth = P.ButtonMost,
            Height = P.Control,
            Padding = new Thickness(P.Label, 0, P.Label, 0),
            Tag = key + "#accept",
        };
        FluentLayout.ApplyStyle(accept, "AccentButtonStyle");
        if (question.Danger)
        {
            var critical = ThemeBrush.Of("SystemFillColorCriticalBrush", Colors.IndianRed);
            accept.Resources["AccentButtonBackground"] = critical;
            accept.Resources["AccentButtonBackgroundPointerOver"] = critical;
            accept.Resources["AccentButtonBackgroundPressed"] = critical;
        }

        var cancel = new Button
        {
            Content = Str.Common_Cancel.Text(),
            MinWidth = P.ActionLeast,
            Height = P.Control,
            Padding = new Thickness(P.Label, 0, P.Label, 0),
            Tag = key + "#cancel",
        };
        accept.Click += (_, _) => accepted();
        cancel.Click += (_, _) => cancelled();

        stack.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = Fluent.Space2,
            Margin = new Thickness(0, Fluent.Space2, 0, 0),
            Children = { accept, cancel },
        });
        return stack;
    }
}
