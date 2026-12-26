namespace Themia.Sdk.Kit;

/// <summary>
/// The box a card is planned in: the card's own size, the title bar's band standing in it (0: none), and whether it stands on no card
/// (<paramref name="Bare"/>: its content reaches the edges, with no inset of its own).
/// </summary>
public readonly record struct AnswerBox(double Width, double Height, double Bar = 0, bool Bare = false)
{
    /// <summary>[S-21188] From this width a card has its title bar, where what it says has its room under it.</summary>
    public const double PanelWidth = 160;

    public double Body => Math.Max(0, Height - Bar);
}
