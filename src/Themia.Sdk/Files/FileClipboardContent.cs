using Themia.Core.Files;

namespace Themia.App.Services.Files;

/// <summary>
/// What a paste would bring in: the files' paths, whether they were cut, and any virtual files.
/// <paramref name="Sequence"/> is which clipboard it was, so that a finished move empties that one alone ([S-23746]).
/// </summary>
public sealed record FileClipboardContent(IReadOnlyList<string> Paths, DropEffect Effect, int VirtualFiles, uint Sequence);
