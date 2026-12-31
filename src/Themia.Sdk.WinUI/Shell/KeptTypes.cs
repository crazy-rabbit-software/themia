using System.Diagnostics.CodeAnalysis;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;

namespace Themia.Sdk.WinUI;

/// <summary>
/// [S-24690] The types of WinUI that Themia asks for (<c>is</c>, <c>as</c>, a cast, a case) and never makes itself. The published build leaves out what nothing
/// makes, and an object WinUI made then comes as the nearest base that is left: every question is answered with no, in the published build alone and without a word.
/// So each is kept here by name; <c>KeptTypesGuardTests</c> finds one that is missing, <c>--check kept-types</c> asks the published build.
/// </summary>
public static class KeptTypes
{
    private const DynamicallyAccessedMemberTypes Made = DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.NonPublicConstructors;

    /// <summary>Called once as the app starts; what keeps them is that it is called at all.</summary>
    [DynamicDependency(Made, typeof(ButtonBase))]
    [DynamicDependency(Made, typeof(CalendarDatePicker))]
    [DynamicDependency(Made, typeof(ColorAnimation))]
    [DynamicDependency(Made, typeof(ColorAnimationUsingKeyFrames))]
    [DynamicDependency(Made, typeof(ColorPicker))]
    [DynamicDependency(Made, typeof(CommandBar))]
    [DynamicDependency(Made, typeof(CommandBarFlyoutCommandBar))]
    [DynamicDependency(Made, typeof(DataTemplate))]
    [DynamicDependency(Made, typeof(DatePicker))]
    [DynamicDependency(Made, typeof(DoubleAnimationUsingKeyFrames))]
    [DynamicDependency(Made, typeof(FlyoutPresenter))]
    [DynamicDependency(Made, typeof(GridViewItem))]
    [DynamicDependency(Made, typeof(ItemsPresenter))]
    [DynamicDependency(Made, typeof(ItemsWrapGrid))]
    [DynamicDependency(Made, typeof(ListViewItem))]
    [DynamicDependency(Made, typeof(MenuFlyoutPresenter))]
    [DynamicDependency(Made, typeof(NumberBox))]
    [DynamicDependency(Made, typeof(ObjectAnimationUsingKeyFrames))]
    [DynamicDependency(Made, typeof(OverlappedPresenter))]
    [DynamicDependency(Made, typeof(PointAnimation))]
    [DynamicDependency(Made, typeof(ProgressBar))]
    [DynamicDependency(Made, typeof(RangeBase))]
    [DynamicDependency(Made, typeof(RepeatButton))]
    [DynamicDependency(Made, typeof(ResourceDictionary))]
    [DynamicDependency(Made, typeof(RichTextBlock))]
    [DynamicDependency(Made, typeof(ScrollContentPresenter))]
    [DynamicDependency(Made, typeof(Selector))]
    [DynamicDependency(Made, typeof(SelectorItem))]
    [DynamicDependency(Made, typeof(Thumb))]
    [DynamicDependency(Made, typeof(TimePicker))]
    [DynamicDependency(Made, typeof(UserControl))]
    [DynamicDependency(Made, typeof(XamlControlsResources))]
    public static void Keep()
    {
    }
}
