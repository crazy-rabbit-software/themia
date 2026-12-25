using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Shell;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Shell;

/// <summary>[S-23824] The card's part in the one Refresh of every widget: what its own view reads, and the sign while it is read.</summary>
internal sealed partial class WidgetCard
{
    /// <summary>How many rounds this card still waits for, and the sign it shows meanwhile.</summary>
    private int _refreshing;

    private KitStatus? _refreshSign;

    /// <inheritdoc cref="Themia.App.Widgets.IWidgetSurface.RequestRefresh"/>
    public void RequestRefresh() => _host.RequestRefresh(this);

    /// <summary>
    /// The view's own Refresh now; null for one with nothing to refresh, and, unless the user <paramref name="asked"/> on this
    /// card, for one that would break off what it plays (<see cref="WidgetAction.Alone"/>).
    /// </summary>
    internal Action? OwnRefresh(bool asked)
    {
        try
        {
            return OwnActions.Where(a => a.Quick == QuickCommand.Refresh && (asked || !a.Alone)).Select(a => a.Invoke).FirstOrDefault();
        }
        catch (Exception ex)
        {
            // One widget that cannot say what it offers must not keep the others from refreshing.
            Log.Error(Scope, $"{Model.Kind} threw saying what it refreshes", ex);
            return null;
        }
    }

    /// <summary>
    /// The ring in the card's corner until <paramref name="done"/>. A view with a status of its own shows it there (the lists, the
    /// calendar): it knows its fetches itself.
    /// </summary>
    internal async void ShowRefreshing(Task done)
    {
        if (done.IsCompleted || _view is not Panel view || (_refreshSign is null && view.Children.OfType<KitStatus>().Any()))
        {
            return;
        }

        try
        {
            if (_refreshSign is null)
            {
                _refreshSign = new KitStatus(_widgetHost);
                _refreshSign.Place(view);
            }

            _refreshing++;
            _refreshSign.Show([], busy: true);
            await done.ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            // An async void: nothing may escape. The runs end without a fault; anything here is a bug.
            Log.Error(Scope, "a refresh's sign failed", ex);
        }

        if (--_refreshing <= 0 && _refreshSign is { } sign)
        {
            _refreshing = 0;
            _refreshSign = null;
            sign.Show([], busy: false);
            (sign.Parent as Panel)?.Children.Remove(sign);
        }
    }
}
