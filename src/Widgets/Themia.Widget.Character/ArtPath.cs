using System.Globalization;

namespace Themia.Widget.Character;

/// <summary>One step of a path: its command (M, L, C, Q, A, Z, absolute) and its numbers.</summary>
public sealed record ArtStep(char Command, IReadOnlyList<double> Values);

/// <summary>
/// [S-10206] The designs' path data read into steps (the subset they use: M, L, C, Q, A, Z, absolute; numbers spaced or comma
/// separated). The view turns the steps into a geometry; a design that names anything else is refused here, by its tests,
/// never half drawn.
/// </summary>
public static class ArtPath
{
    /// <summary>How many numbers each command takes.</summary>
    public static int Arity(char command) => command switch
    {
        'M' or 'L' => 2,
        'Q' => 4,
        'C' => 6,
        'A' => 7,
        'Z' => 0,
        _ => -1,
    };

    /// <summary>The steps of <paramref name="data"/>; a command repeated without its letter takes the same one (an M's followers are L).</summary>
    public static IReadOnlyList<ArtStep> Parse(string data)
    {
        ArgumentNullException.ThrowIfNull(data);
        var steps = new List<ArtStep>();
        var tokens = data.Replace(',', ' ').Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var at = 0;
        char? command = null;
        while (at < tokens.Length)
        {
            var token = tokens[at];
            if (token.Length == 1 && char.IsLetter(token[0]))
            {
                command = token[0];
                at++;
                if (Arity(command.Value) < 0)
                {
                    throw new FormatException($"path data names '{command}', which a design may not use");
                }

                if (command == 'Z')
                {
                    steps.Add(new ArtStep('Z', []));
                    command = null;
                    continue;
                }
            }
            else if (command is null)
            {
                throw new FormatException($"path data starts '{token}' with no command");
            }

            var arity = Arity(command!.Value);
            if (at + arity > tokens.Length)
            {
                throw new FormatException($"path data ends inside a '{command}'");
            }

            var values = new double[arity];
            for (var i = 0; i < arity; i++)
            {
                if (!double.TryParse(tokens[at + i], NumberStyles.Float, CultureInfo.InvariantCulture, out values[i]))
                {
                    throw new FormatException($"path data has '{tokens[at + i]}' where a number goes");
                }
            }

            steps.Add(new ArtStep(command.Value, values));
            at += arity;
            if (command == 'M')
            {
                command = 'L';
            }
        }

        return steps;
    }
}
