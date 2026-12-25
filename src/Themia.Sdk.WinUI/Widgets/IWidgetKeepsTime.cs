namespace Themia.App.Widgets;

/// <summary>
/// [S-23641] A view whose own run state is time the user started (the pomodoro's phases): while it runs it stays attached
/// where every other widget is taken down because a full-screen app covers its display ([S-928]), so the time goes on and its
/// end still sounds. A widget whose time is kept outside its view (an alarm, a focus session, the stopwatch) needs none of this.
/// </summary>
public interface IWidgetKeepsTime
{
    /// <summary>Whether time runs now: only then is the view kept.</summary>
    bool KeepsTime { get; }
}
