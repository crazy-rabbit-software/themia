using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Settings;
using Themia.Sdk.WinUI;
using static Themia.App.Shell.RowFrame;

namespace Themia.App.Shell;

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
                stack.Children.Add(Within(build(), level));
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
