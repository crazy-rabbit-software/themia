using Themia.Sdk.Kit;

namespace Themia.App.Widgets;

/// <summary>
/// [S-12807] [S-12808] A part that knows where its ink stands in its box without being measured (a family row, a
/// readout): what <see cref="Ink"/> reads of it.
/// </summary>
public interface IInked
{
    /// <summary>The room in its box over its first ink and under its last.</summary>
    LineInk Ink { get; }
}
