using System.Runtime.InteropServices;

namespace Themia.Core.Diagnostics;

/// <summary>
/// [S-23530] Where an unhandled exception came from. Windows' UI hands one over as an error number: a throw of ours on the way through it
/// comes back as a new exception with that number and no stack, so the log said "COMException 0x8000FFFF" and nothing to go on. So the
/// last faults raised with such a number are remembered where they were raised (<see cref="Raised"/>), and the log line of an unhandled one
/// carries its own stack or, without one, the place its number was last raised (<see cref="Describe"/>). Thread-safe.
/// </summary>
public sealed class RaisedFaults
{
    /// <summary>How many different error numbers are kept.</summary>
    private const int Kept = 8;

    private readonly Lock _gate = new();
    private readonly List<(int HResult, string Text)> _last = [];

    [ThreadStatic]
    private static bool _reading;

    /// <summary>
    /// An exception was just raised (the runtime's first-chance event, so handled ones too). Only the UI framework's and COM's are kept:
    /// they are few, and the only ones that lose their stack. Never throws.
    /// </summary>
    /// <param name="error">What was raised.</param>
    /// <param name="stack">The stack now: an exception just raised knows only its last call.</param>
    public void Raised(Exception error, Func<string> stack)
    {
        if (_reading || (error is not COMException && error.GetType().Namespace?.StartsWith("Microsoft.UI.Xaml", StringComparison.Ordinal) != true))
        {
            return;
        }

        _reading = true;
        try
        {
            var text = $"{error.GetType().Name}: {error.Message}{Environment.NewLine}{stack()}";
            lock (_gate)
            {
                _last.RemoveAll(f => f.HResult == error.HResult);
                _last.Add((error.HResult, text));
                if (_last.Count > Kept)
                {
                    _last.RemoveAt(0);
                }
            }
        }
        catch (Exception)
        {
            // ignore: this runs while another exception is under way, which must reach its handler unchanged.
        }
        finally
        {
            _reading = false;
        }
    }

    /// <summary>What the log says of an unhandled <paramref name="error"/> besides the exception itself: the UI's own <paramref name="words"/> for it, its number and, where it has no stack, where that number was last raised.</summary>
    public string Describe(Exception? error, string? words)
    {
        var said = string.IsNullOrWhiteSpace(words) || words == error?.Message ? string.Empty : $" ({words.Trim()})";
        if (error is null)
        {
            return said;
        }

        said += $" 0x{error.HResult:X8}";
        if (!string.IsNullOrWhiteSpace(error.StackTrace))
        {
            return said;
        }

        string? raised;
        lock (_gate)
        {
            raised = _last.FindLast(f => f.HResult == error.HResult).Text;
        }

        return raised is null
            ? said + "; it has no stack and nothing of ours raised its number: it is the UI framework's own"
            : $"{said}; it has no stack, its number was last raised here:{Environment.NewLine}{raised}{Environment.NewLine}";
    }
}
