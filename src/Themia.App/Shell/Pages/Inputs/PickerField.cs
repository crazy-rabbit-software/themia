using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Settings;
using Themia.Sdk.WinUI;
using static Themia.App.Shell.RowFrame;

namespace Themia.App.Shell;

/// <summary>[S-23820] A picker with a search of its own, whose words outlive a drawing of the page.</summary>
internal interface ISearchPicker
{
    /// <summary>Its search box.</summary>
    SearchBox Box { get; }

    /// <summary>Its search as if <paramref name="text"/> had been typed.</summary>
    void SetQuery(string text);
}

/// <summary>[S-2308] [S-20121] A font's or an icon's picker (<see cref="FontPicker"/>, <see cref="IconPicker"/>), standing in the card it opened in.</summary>
internal static class PickerField
{
    /// <summary>A font's or an icon's picker, with the rows that go with it (Add fonts).</summary>
    public static FrameworkElement Open(IInputPage page, PageRow row, int level)
    {
        var stack = new StackPanel { Spacing = Fluent.Space2 };
        if (row.Picker is { } build)
        {
            try
            {
                var picker = build();
                if (picker is ISearchPicker { Box: var search } searched)
                {
                    // [S-23820] Drawn anew, it goes on with the words that were in it, the keyboard's place found by its key.
                    search.Key = row.Key + "#find";
                    if (page.Searched.TryGetValue(row.Key, out var words) && words.Length > 0)
                    {
                        searched.SetQuery(words);
                    }

                    search.Typed += typed => page.Searched[row.Key] = typed;
                }

                stack.Children.Add(Within(picker, level));
            }
            catch (Exception ex)
            {
                Log.Error("pages", $"the picker of '{row.Key}' could not be built", ex);
            }
        }

        foreach (var more in row.Rows ?? [])
        {
            stack.Children.Add(page.RowOf(more, level, first: false));
        }

        return stack;
    }
}
