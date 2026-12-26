namespace Themia.Core.Tests;

/// <summary>
/// The widths and heights a sweep over a card's boxes stands at: every cell of 10 to <see cref="Fine"/>, where the forms change, then every fourth
/// to 800, the largest always among them. What it skips: three of four cells over 300, so a fault in one such cell alone is seen only by the sweeps
/// whose <c>phase</c> stands on it; the four phases together stand on every cell. Two neighbours are compared whatever lies between them, so
/// "a larger card never says less" is held over the whole range.
/// </summary>
internal static class BoxSides
{
    public const int Least = 20, Fine = 300, Most = 800;

    private const int Cell = 10, Coarse = 4;

    private static readonly int[][] Phases = [.. Enumerable.Range(0, Coarse).Select(phase => (int[])
        [.. Enumerable.Range(0, ((Fine - Least) / Cell) + 1).Select(i => Least + (i * Cell)),
            .. Enumerable.Range(0, (Most - Fine) / Cell).Select(i => Fine + ((1 + phase + (i * Coarse)) * Cell)).TakeWhile(side => side < Most), Most])];

    /// <summary>The sides of one sweep; sweeps of alike states take phases in turn.</summary>
    public static int[] Of(int phase) => Phases[phase % Coarse];

    /// <summary>The same by a state's name: the same phase at every run.</summary>
    public static int[] Of(string state) => Of(state.Sum(c => c));

    /// <summary>These sides with a rule's own turns over 300 and the cell before each.</summary>
    public static int[] Turning(this int[] sides, params int[] turns) => [.. sides.Union(turns).Union(turns.Select(t => t - Cell)).Order()];
}
