using Themia.App.Shell.Gallery;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917], [S-2056]): <c>list</c> is the notifications' sample
/// (<see cref="ShowSampleAsync"/>); the rest the same notifications in more states, never the person's.
/// </summary>
internal sealed partial class NotificationsView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "search", "searching", "searchClosed", "many", "empty", "denied", "unspecified", "unsupported"];

    partial void PreviewAttached()
    {
        if (_source.Pending)
        {
            _glyphOf = SampleGlyph;
            _source.Hold(new NotificationSnapshot(NotificationAccess.Allowed, Sample(5)));
        }
    }

    public async Task ShowPreviewStateAsync(string state)
    {
        if (state == "sample")
        {
            await ShowSampleAsync().ConfigureAwait(true);
            return;
        }

        if (state is "search" or "searching" or "searchClosed")
        {
            // [S-13950] The head's search over the sample: open and empty, typed in, closed again; nothing takes the keys.
            await ShowSampleAsync().ConfigureAwait(true);
            _frame.Head.OpenSearch(state == "search" ? string.Empty : "outlook", takeKeys: false);
            if (state == "searchClosed")
            {
                _frame.Head.CloseSearch();
            }

            return;
        }

        ShowSnapshot(state switch
        {
            "many" => new NotificationSnapshot(NotificationAccess.Allowed, Sample(12)),
            "empty" => new NotificationSnapshot(NotificationAccess.Allowed, []),
            "denied" => new NotificationSnapshot(NotificationAccess.Denied, []),
            "unspecified" => new NotificationSnapshot(NotificationAccess.Unspecified, []),
            "unsupported" => new NotificationSnapshot(NotificationAccess.Unsupported, []),
            _ => null,
        });
    }
}
