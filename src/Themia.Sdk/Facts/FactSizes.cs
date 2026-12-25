namespace Themia.Sdk.Facts;

/// <summary>[S-21960] How large a one-fact card is by itself, in DIPs. Any other size is the user's.</summary>
public static class FactSizes
{
    /// <summary>[S-21960] A reading that moves has a second line; what is fixed is one line.</summary>
    public static (double Width, double Height) Natural(FactClass kind) => (300, kind == FactClass.Live ? 60 : 30);

    /// <summary>[S-21970] As the gauge.</summary>
    public static (double Width, double Height) Gauge => (160, 130);
}

/// <summary>[S-21971] What a card may show, so what its view asks its feeds for: nothing it never says.</summary>
/// <param name="Context">A line under the figure: the fact's neighbours in words.</param>
/// <param name="Graph">Its own history or forecast.</param>
public readonly record struct FactReach(bool Context, bool Graph)
{
    /// <summary>[S-21971] A measured card, at every size: one line and its own graph (WR-181).</summary>
    public static FactReach Card => new(Context: true, Graph: true);
}
