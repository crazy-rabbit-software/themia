namespace Themia.Core.Model;

/// <summary>
/// [S-6573] A widget of a kind with items ([S-6570]) that draws them only in some of its styles or
/// states: its config says whether it draws any now, so the selection's page offers
/// Item background and Item text only where they reach something ([S-6571]). Implemented by
/// the config, so the rule is the widget's own and <see cref="Themia.Core.Widgets.ItemKinds"/> names no
/// kind. A config without it draws what its kind's trait says.
/// </summary>
public interface IDrawsItems
{
    /// <summary>Whether the current style and state paint any item at all (a row, a tile, a chip or a track).</summary>
    bool DrawsItems => true;
}

/// <summary>
/// [S-24287] A widget whose items paint nothing at rest: its face is one item (a meter, a person, the week's days) that only lights
/// under the pointer. An item background or an item text would be seen nowhere, so its page offers neither.
/// </summary>
public interface ILightsAlone : IDrawsItems
{
    bool IDrawsItems.DrawsItems => false;
}
