using Themia.App.Services.Brightness;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Widget.Brightness;

/// <summary>[S-21010] What a brightness card shows, whatever its size.</summary>
/// <param name="Pending">The screens have not been looked at yet.</param>
/// <param name="Level">The level of the screen the card says, its own first (0..100); null: no screen can be dimmed.</param>
/// <param name="OnlyOwn">Whether it dims only the screen it is on.</param>
public sealed record ShownBrightness(bool Pending, int? Level, bool OnlyOwn);

/// <summary>[S-21010] The brightness in words and as a level: the title bar says how bright, the body is the bar. Pure.</summary>
public static class BrightnessCard
{
    /// <summary>[S-4445] What the card says where no screen can be dimmed (null: one can, or they have not been looked at): the message base's, its reason a ladder of wordings.</summary>
    public static ItemListState? State(ShownBrightness shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        return shown.Pending || shown.Level is not null ? null
            : new ItemListState(StatusKind.Empty, (shown.OnlyOwn ? BrightnessStr.Panels_Brightness_OwnNone : BrightnessStr.Panels_Brightness_None).Text())
            {
                Shorter = [BrightnessStr.Brightness_NoScreenToDim.Text(), BrightnessStr.Brightness_NoScreen.Text()],
            };
    }

    /// <summary>[S-21010] The card of the screens it dims, of ones not looked at yet, or the reason there is none.</summary>
    public static LevelTold Told(ShownBrightness shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        var level = Math.Clamp(shown.Level ?? 0, 0, 100) / 100.0;
        return new LevelTold(shown.Pending ? LevelTold.Unknown : Formatting.Percent(level), [Formatting.Percent(1)], shown.Pending ? 0 : level, Drags: !shown.Pending)
        {
            Glyph = Glyphs.Brightness,
            Absent = State(shown),
        };
    }
}
