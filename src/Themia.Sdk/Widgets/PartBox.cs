using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-12808] What a part draws as it is measured at its own size (its margin included): its box (<see cref="Width"/> ×
/// <see cref="Height"/>), the room in it over its first ink and under its last (<see cref="Ink"/>), before its first ink and
/// after its last across (<see cref="Left"/>, <see cref="Right"/>: a text's side bearings), and the smallest text and glyph
/// it draws (<see cref="Text"/>, <see cref="Glyph"/>: infinite, none).
/// </summary>
public readonly record struct PartBox(
    double Width,
    double Height,
    LineInk Ink = default,
    double Left = 0,
    double Right = 0,
    double Text = double.PositiveInfinity,
    double Glyph = double.PositiveInfinity);
