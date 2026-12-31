namespace Themia.Core.Shell;

/// <summary>
/// [S-24851] Windows asks Themia to go, to replace or remove its files: heard once, answered once, whichever comes first, the question or the
/// one who answers it. Windows asks the windows it finds at that moment, and does not ask again: a question put while Themia still started
/// was heard by nobody, and Windows waited for a Themia that stayed, reported a hang and ended it. UI thread.
/// </summary>
public sealed class ClosingAsked
{
    private const uint EndSession = 0x0016; // WM_ENDSESSION
    private const nint CloseApp = 0x1; // ENDSESSION_CLOSEAPP

    private Action? _answer;
    private bool _answered;

    /// <summary>Windows has asked.</summary>
    public bool Asked { get; private set; }

    /// <summary>
    /// Whether a window message is that question: the session "ends" for this app alone. Not the end of the user's session (Windows ends the
    /// process itself then), nor one called off (<paramref name="wParam"/> 0).
    /// </summary>
    public static bool IsAsked(uint message, nint wParam, nint lParam)
        => message == EndSession && wParam != 0 && (lParam & CloseApp) != 0;

    /// <summary>Windows asks (it tells every window, so this comes several times).</summary>
    public void Ask()
    {
        Asked = true;
        Answer();
    }

    /// <summary>Who takes Themia down from now on; at once when Windows has asked already.</summary>
    public void AnswerWith(Action answer)
    {
        _answer = answer;
        if (Asked)
        {
            Answer();
        }
    }

    private void Answer()
    {
        if (_answered || _answer is not { } answer)
        {
            return;
        }

        _answered = true;
        answer();
    }
}
