using Windows.ApplicationModel.DataTransfer;

namespace Themia.App.Interop;

/// <summary>
/// [S-24699] Lists of strings that Windows made, for WinRT calls that take one. In the native build a call that takes an
/// <c>IIterable&lt;String&gt;</c> refuses every managed one (a collection expression, an array, a <c>List</c>): it throws
/// <see cref="InvalidCastException"/>, "Failed to create a CCW", before it does anything, and a Debug build never shows it. A
/// list Windows made itself goes back as it is. This one is the file types of a data package that is never put anywhere.
/// </summary>
internal static class WindowsStrings
{
    /// <summary>A list Windows made, holding <paramref name="text"/>.</summary>
    public static IList<string> Of(string text)
    {
        var list = new DataPackage().Properties.FileTypes;
        list.Add(text);
        return list;
    }
}
