using Themia.Core.Model;

namespace Themia.Sdk.WinUI;

/// <summary>
/// [S-25005]..[S-25007] What a fence's page asks of the desktop about its rules: how many icons match now, which of the view's fences an item
/// is offered to first, and a sort of what is there already. A fence is named by its live config. UI thread.
/// </summary>
public interface IFenceSorting
{
    /// <summary>[S-25007] How many of the desktop's items its rules match now, and how many of them stand in no fence.</summary>
    (int Matching, int Loose) Count(IHoldsDesktopItems fence);

    /// <summary>[S-25005] The fences of its view that have rules, in the order an item is offered to them.</summary>
    IReadOnlyList<IHoldsDesktopItems> Order(IHoldsDesktopItems fence);

    /// <summary>[S-25005] The fence at <paramref name="from"/> of that order put at <paramref name="to"/>.</summary>
    void Reorder(IHoldsDesktopItems fence, int from, int to);

    /// <summary>[S-25006] The loose icons its rules match go into it, once: one undo step, and a notice that says how many and from where.</summary>
    void SortNow(IHoldsDesktopItems fence);

    /// <summary>[S-25007] Hear each read of the desktop until the handle is disposed.</summary>
    IDisposable Watch(Action read);
}
