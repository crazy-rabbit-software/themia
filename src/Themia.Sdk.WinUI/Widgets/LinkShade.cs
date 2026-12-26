using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Themia.Sdk.Kit;
using Themia.App.Shell.Motion;

namespace Themia.App.Widgets;

/// <summary>
/// [S-24534] An element's opacity where two things want a say: how strong its own view draws it (<see cref="Own"/>: a list's fade at the card's foot,
/// a mark's shade) and how far the links let it step back (<see cref="Dim"/>). It shows the one times the other. What the links change goes over
/// <see cref="FamilyShape.LinkFade"/> where Windows' animations are on; a view's own part never does.
/// </summary>
public static class LinkShade
{
    /// <summary>The elements that stand back, or did since their views last drew them, and how strong those draw them.</summary>
    private static readonly ConditionalWeakTable<UIElement, Shade> Shades = [];

    /// <summary>How strong its view draws the element.</summary>
    public static void Own(UIElement element, double opacity)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (Shades.TryGetValue(element, out var shade))
        {
            element.OpacityTransition = null;
            shade.Own = opacity;
            opacity *= shade.Dim;
            if (shade.Dim >= 1)
            {
                Shades.Remove(element);
            }
        }

        element.Opacity = opacity;
    }

    /// <summary>How far the links let it step back; 1: not at all.</summary>
    internal static void Dim(UIElement element, double dim, bool glide)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (!Shades.TryGetValue(element, out var shade))
        {
            if (dim >= 1)
            {
                return;
            }

            shade = new Shade { Own = element.Opacity };
            Shades.Add(element, shade);
        }
        else if (shade.Dim == dim)
        {
            return;
        }

        shade.Dim = dim;
        element.OpacityTransition = glide && SystemMotion.AnimationsEnabled ? new ScalarTransition { Duration = FamilyShape.LinkFade } : null;
        element.Opacity = shade.Own * dim;
    }

    /// <summary>[S-24557] Whether the links let it step back now, for the check.</summary>
    internal static bool IsBack(UIElement element) => Shades.TryGetValue(element, out var shade) && shade.Dim < 1;

    private sealed class Shade
    {
        public double Own { get; set; } = 1;

        public double Dim { get; set; } = 1;
    }
}
