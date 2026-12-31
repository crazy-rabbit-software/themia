using Themia.App.Interop;
using Themia.App.Services.Files;
using Themia.Core.Diagnostics;
using Themia.Core.Widgets;

namespace Themia.App.Services;

/// <summary>[S-24893] What Windows' folder of apps holds (<c>shell:AppsFolder</c>), each by its name and its id. Thread pool.</summary>
internal static unsafe class AppsFolderItems
{
    private const string Scope = "apps";

    /// <summary>The item's name within its folder, there the app's id.</summary>
    private const uint SigdnParentRelativeParsing = 0x80018001;

    /// <summary>A folder that never ends its list must not hold the reader for good.</summary>
    private const int MaxItems = 5000;

    private static readonly Guid BhidEnumItems = new("94f60519-2850-4924-aa5a-d15e84868039");
    private static readonly Guid IidEnumShellItems = new("70629033-e363-4a28-a567-0db78006e6d7");

    /// <summary>Every app; none, logged, where the folder could not be read.</summary>
    public static IReadOnlyList<(string Name, string Id)> List()
    {
        var found = new List<(string, string)>();
        try
        {
            using var apartment = ComApi.Apartment.Enter(ComApi.MultiThreaded);
            var iid = DragDropInterop.IidShellItem;
            nint folder = 0;
            var hr = DragDropInterop.SHCreateItemFromParsingName(LaunchTargets.ShellPrefix + LaunchTargets.AppsFolderName, 0, &iid, &folder);
            if (hr < 0 || folder == 0)
            {
                Log.Warn(Scope, $"no folder of apps (0x{hr:X8})");
                return found;
            }

            using var ownedFolder = new ComPtr(folder);
            nint list = 0;
            var bhid = BhidEnumItems;
            var iidEnum = IidEnumShellItems;

            // IShellItem::BindToHandler is slot 3.
            var bind = (delegate* unmanaged[Stdcall]<nint, nint, Guid*, Guid*, nint*, int>)ComApi.Slot(folder, 3);
            hr = bind(folder, 0, &bhid, &iidEnum, &list);
            if (hr < 0 || list == 0)
            {
                Log.Warn(Scope, $"the folder of apps could not be listed (0x{hr:X8})");
                return found;
            }

            using var ownedList = new ComPtr(list);

            // IEnumShellItems::Next is slot 3.
            var next = (delegate* unmanaged[Stdcall]<nint, uint, nint*, uint*, int>)ComApi.Slot(list, 3);
            while (found.Count < MaxItems)
            {
                nint item = 0;
                uint fetched = 0;
                if (next(list, 1, &item, &fetched) != 0 || fetched == 0 || item == 0)
                {
                    break;
                }

                using var ownedItem = new ComPtr(item);
                if (AppNames.Sanitize(DragDropInterop.NameOf(item)) is { Length: > 0 } name && IdOf(item) is { Length: > 0 } id)
                {
                    found.Add((name, id));
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "the folder of apps could not be read", ex);
        }

        return found;
    }

    private static string? IdOf(nint item)
    {
        char* text = null;

        // IShellItem::GetDisplayName is slot 5.
        var name = (delegate* unmanaged[Stdcall]<nint, uint, char**, int>)ComApi.Slot(item, 5);
        if (name(item, SigdnParentRelativeParsing, &text) < 0 || text is null)
        {
            return null;
        }

        try
        {
            return new string(text);
        }
        finally
        {
            ComApi.Free(text);
        }
    }
}
