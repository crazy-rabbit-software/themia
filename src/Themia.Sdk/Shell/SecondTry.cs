namespace Themia.Core.Shell;

/// <summary>
/// [S-25165] Something Windows refuses now and then for no reason of Themia's (a menu among many opened, E_FAIL): tried once more on the next
/// frame, then given up. What it throws never leaves here. Pure: the frame and the log are the caller's.
/// </summary>
public static class SecondTry
{
    /// <summary>
    /// Run <paramref name="act"/>; where it throws, once more by <paramref name="nextFrame"/>. <paramref name="failed"/> hears each failure
    /// and whether it was the last; <paramref name="gaveUp"/> runs once after the second. Returns whether the first try held.
    /// </summary>
    public static bool Run(Action act, Action<Action> nextFrame, Action<Exception, bool> failed, Action? gaveUp = null)
    {
        ArgumentNullException.ThrowIfNull(act);
        ArgumentNullException.ThrowIfNull(nextFrame);
        ArgumentNullException.ThrowIfNull(failed);
        if (Try(last: false))
        {
            return true;
        }

        nextFrame(() =>
        {
            if (!Try(last: true))
            {
                gaveUp?.Invoke();
            }
        });
        return false;

        bool Try(bool last)
        {
            try
            {
                act();
                return true;
            }
            catch (Exception ex)
            {
                failed(ex, last);
                return false;
            }
        }
    }
}
