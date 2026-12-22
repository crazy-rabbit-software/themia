#if DEBUG
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-19951] The icons' looks: an icon begun in every look a fence gives one (each kind of list, item style, item size and
/// density), as at a start, where the fence's look is there before the view attaches, then drawn in every other look and
/// back. A view that throws in any of them is an error card on the desktop, so it is a FAIL here.
/// </summary>
internal static partial class DeskSelectCheck
{
    private static List<DesktopLook> EveryLook()
    {
        var looks = new List<DesktopLook>();
        foreach (var kind in new[] { ItemStyle.Grid, ItemStyle.RowList })
        {
            foreach (var size in Enum.GetValues<DesktopIconSize>())
            {
                looks.AddRange(Enum.GetValues<DesktopIconLayout>().Select(layout => new DesktopLook(size, layout, kind)));
            }
        }

        looks.AddRange(Enum.GetValues<ItemDensity>().Select(density => new DesktopLook(DesktopIconSize.Medium, DesktopIconLayout.Below, ItemStyle.List, density)));
        return looks;
    }

    /// <summary>Each look an icon begins in under the desktop's own (<paramref name="surface"/>'s), and every look after it.</summary>
    private static void CheckLooks(DesktopWindow surface, CheckReport report)
    {
        var looks = EveryLook();
        var desktop = DesktopCell.CurrentLayout;
        foreach (var own in Enum.GetValues<DesktopIconLayout>())
        {
            DesktopCell.Apply(own);
            var (tried, failed) = (0, new List<string>());
            foreach (var first in looks)
            {
                // As the surface builds a card at a start: the held look is on the config before the view is made.
                var widget = WidgetInstance.Create(new WidgetId("desktopItem"), new FracRect(0.1, 0.1, 0.1, 0.1));
                var config = (IDesktopItemConfig)widget.Config;
                config.Item = @"C:\Users\Public\Desktop\look.txt";
                config.HeldLook = first;
                var card = new WidgetCard(surface, widget);
                tried++;
                if (card.IsFaulted)
                {
                    failed.Add($"begun in {first}");
                    continue;
                }

                foreach (var next in looks)
                {
                    foreach (var look in new DesktopLook?[] { next, null, first })
                    {
                        config.HeldLook = look;
                        tried++;
                        try
                        {
                            ((IWidgetView)card.View).ApplyConfig(widget.Config);
                        }
                        catch (Exception ex)
                        {
                            failed.Add($"{first} to {look?.ToString() ?? "the desktop's"}: {ex.Message.ReplaceLineEndings(" ")}");
                        }
                    }
                }

                card.Detach();
            }

            report.Expect(failed.Count == 0, $"an icon in every look of a fence, begun and changed ({own} on the desktop): {tried} looks, {failed.Count} failed"
                + (failed.Count == 0 ? string.Empty : $"; {string.Join(" | ", failed.Take(3))}"));
        }

        DesktopCell.Apply(desktop);
    }
}
#endif
