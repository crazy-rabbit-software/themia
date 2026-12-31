using Themia.App.Services;
using Themia.App.Services.Files;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;
using Themia.Widget.Folder;

namespace Themia.App.Widgets;

/// <summary>
/// [S-20250] Where a file list's files come from: one folder (<see cref="FolderSource"/>), Windows' recent files, or a query.
/// The one view (<see cref="FolderView"/>) draws whatever it holds; what differs from kind to kind is here and in the config
/// (<see cref="FileListConfig.Use"/>), never in a second view. UI thread.
/// </summary>
internal abstract partial class FileListSource(IWidgetHost host)
{
    protected IWidgetHost Host { get; } = host;

    /// <summary>[S-24892] The widget's card, for a source that keeps something in the widget's own config.</summary>
    public IWidgetSurface? Surface { get; set; }

    /// <summary>The files or the state they are in changed: the list is drawn again.</summary>
    public event Action? Changed;

    /// <summary>What the head says beside the title (<see cref="Note"/>) changed, the files did not.</summary>
    public event Action? Noted;

    /// <summary>A read started or ended.</summary>
    public event Action<bool>? Busy;

    /// <summary>The view is a picture of the widget (the gallery, a render): nothing of the user's is read or changed for it.</summary>
    public bool Preview { get; set; }

    /// <summary>What is listed now, unsorted.</summary>
    public abstract FolderSnapshot Snapshot { get; }

    /// <summary>[S-18820] The head's title.</summary>
    public abstract string Title { get; }

    /// <summary>[S-2031] What a click on the card opens; null for nothing.</summary>
    public abstract CardOpen? Opens { get; }

    /// <summary>The clock the dates are read against, in their own frame.</summary>
    public virtual DateTimeOffset Now => DateTimeOffset.Now;

    /// <summary>What the head says beside the title, and its tooltip; null for nothing.</summary>
    public virtual (string Text, string Tip)? Note => null;

    /// <summary>[S-22204] The title bar's one phrase over what is <paramref name="listed"/>; empty for none.</summary>
    public virtual string Phrase(IReadOnlyList<FolderEntry> listed) => string.Empty;

    /// <summary>[S-24243] How far a list that is being searched for has come, in words; empty for one that cannot tell.</summary>
    public virtual string Progress => string.Empty;

    /// <summary>[S-22485] What of the phrase stands in a bar too narrow for it; null: all of it or nothing.</summary>
    public virtual ItemFact? PhraseFigure(ItemFact? phrase) => null;

    /// <summary>What a list without a file says: a folder's sentence, or the source's own.</summary>
    public virtual string Nothing => FolderStr.Folder_Empty.Text();

    /// <summary>[S-1334] What a list in <paramref name="status"/> says in place of its files: an empty one its source's <see cref="Nothing"/>, for every kind.</summary>
    public string Message(FolderListingStatus status) => status == FolderListingStatus.Empty ? Nothing : Reason(status);

    /// <summary>Why a list that is not read says so, in <paramref name="status"/>; an empty one never asks it.</summary>
    protected virtual string Reason(FolderListingStatus status) => FolderFormatting.StatusMessage(status);

    /// <summary>Take the config: true when it lists something else now (the selection and the search are let go).</summary>
    public abstract bool Apply(FileListConfig config);

    /// <summary>Read where a read is due and keep reading at the source's own cadence; true when a read will draw the list.</summary>
    public abstract bool Run(Ticker? ticker);

    /// <summary>Read again; draws only what changed.</summary>
    public abstract void Refresh();

    /// <summary>Let go of everything it follows.</summary>
    public abstract void Detach();

    /// <summary>[S-20250] The files the head's search keeps: by name, by the head's own rule (root [S-18804]).</summary>
    public virtual IReadOnlyList<FolderEntry> Found(string search) => HeadSearch.Filter(Snapshot.Entries, search, e => [e.Name]);

    /// <summary>The folder a file is in, by its name.</summary>
    public virtual string FolderOf(FolderEntry entry) => RecentFileRules.FolderName(entry.FullPath);

    /// <summary>[S-22201] That folder with those over it.</summary>
    public virtual string PathOf(FolderEntry entry) => FilePaths.Below(entry.FullPath, Tops);

    /// <summary>What those paths stand below, which is not said.</summary>
    protected virtual IEnumerable<string> Tops => [];

    /// <summary>[S-1327] Open a file as Explorer would.</summary>
    public virtual void Open(FolderEntry entry) => Host.FileOps.Open(entry.FullPath);

    /// <summary>[S-20253] Take files off the list, where it offers that (<see cref="FileListUse.Remove"/>).</summary>
    public virtual void Remove(IReadOnlyList<string> paths)
    {
    }

    /// <summary>The row after the last file when <paramref name="more"/> are not drawn: its words, its tooltip, and what a click on it opens (null: nothing).</summary>
    public abstract (string Text, string Tip, Action? Open)? More(int more);

    /// <summary>[S-11850] Show the source's sample in place of the user's files.</summary>
    public virtual void ShowSample()
    {
    }

    private DateOnly _day = DateOnly.FromDateTime(DateTime.Now);

    /// <summary>Whether the day turned since it was asked last: a date of today reads as a time only while it is today.</summary>
    protected bool IsNewDay()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var turned = today != _day;
        _day = today;
        return turned;
    }

    protected void RaiseChanged() => Changed?.Invoke();

    /// <summary>[S-22205] Time went on: an age may read otherwise now.</summary>
    public event Action? Aged;

    protected void RaiseAged() => Aged?.Invoke();

    protected void RaiseNoted() => Noted?.Invoke();

    protected void RaiseBusy(bool busy) => Busy?.Invoke(busy);
}
