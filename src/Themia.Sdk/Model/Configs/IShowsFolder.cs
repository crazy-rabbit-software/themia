namespace Themia.Core.Model;

/// <summary>[S-24981] The config of the widget that shows a folder's contents: which folder, for a desktop folder shown as a widget.</summary>
public interface IShowsFolder
{
    /// <summary>The folder's full path.</summary>
    string Folder { get; set; }
}
