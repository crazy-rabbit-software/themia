using Themia.Core.Widgets;
using Themia.Sdk.Cards;

namespace Themia.Sdk.Kit;

/// <summary>
/// The box a card is planned in: the card's own size, the title bar's band standing in it (0: none), and whether it stands on no card
/// (<paramref name="Bare"/>: its content reaches the edges, with no inset of its own).
/// </summary>
public readonly record struct AnswerBox(double Width, double Height, double Bar = 0, bool Bare = false)
{
    /// <summary>[S-21188] From this size a card has its title bar.</summary>
    public const double PanelWidth = 160, PanelHeight = 130;

    public double Body => Math.Max(0, Height - Bar);

    /// <summary>The least body of a card with its title bar, <paramref name="bar"/> high.</summary>
    public static (double Width, double Height) Least(double bar) => (PanelWidth * CardForms.Grown, (PanelHeight * CardForms.Grown) - bar);
}
