using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Widgets;

/// <summary>[S-15001] What an icon widget shows: its glyph and the person's name for it (empty: none).</summary>
public sealed record IconShown(string Glyph, string Name = "");

/// <summary>
/// [S-15004] What a click on an icon widget opens, declared on its kind (<see cref="IconKind.Opens"/>): the target for the
/// card's config and what it shows now (null: nothing now) and the card menu's line that opens it.
/// </summary>
public sealed record IconOpen(LocalText Label, Func<WidgetConfig, IconShown, CardOpen?> Target);
