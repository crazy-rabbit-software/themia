using Themia.Core.Storage;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24698] The files of 1.0.1 and 2.0.0 move into this major version's own folders, and nothing else does.</summary>
public sealed class DataFoldersTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("themia-folders-").FullName;

    private string Roaming => Path.Combine(_root, "Roaming");

    private string Local => Path.Combine(_root, "Local");

    public DataFoldersTests()
    {
        Directory.CreateDirectory(Roaming);
        Directory.CreateDirectory(Local);
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private static void Write(string text, params string[] path)
    {
        var file = Path.Combine(path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }

    private void WriteRelease()
    {
        Write("{views}", Roaming, "Themia", "state.json");
        Write("{accounts}", Roaming, "Themia", "accounts.json");
        Write("a note", Roaming, "Themia", "notes", "one.json");
        Write("a shelf", Local, "Themia", "sync", "mail.shelf");
        Write("sealed", Local, "Themia", "license.dat");
    }

    [Fact]
    public void S24698_every_file_of_the_user_is_there_after_the_move_and_the_old_folders_are_gone()
    {
        WriteRelease();

        var said = DataFolders.MoveOnce(Roaming, Local);

        Assert.All(said, line => Assert.Null(line.Error));
        Assert.Equal("{views}", File.ReadAllText(Path.Combine(Roaming, "Themia 2", "state.json")));
        Assert.Equal("{accounts}", File.ReadAllText(Path.Combine(Roaming, "Themia 2", "accounts.json")));
        Assert.Equal("a note", File.ReadAllText(Path.Combine(Roaming, "Themia 2", "notes", "one.json")));
        Assert.Equal("a shelf", File.ReadAllText(Path.Combine(Local, "Themia 2", "sync", "mail.shelf")));
        Assert.Equal("sealed", File.ReadAllText(Path.Combine(Local, "Themia 2", "license.dat")));
        Assert.Equal([Path.Combine(Roaming, "Themia 2")], Directory.GetFileSystemEntries(Roaming));
        Assert.Equal([Path.Combine(Local, "Themia 2")], Directory.GetFileSystemEntries(Local));
        Assert.Equal(Path.Combine(Roaming, "Themia 2"), DataFolders.Folder(Roaming));
    }

    /// <summary>The 0.x installer puts its program into the same local folder for one user.</summary>
    [Fact]
    public void S24698_the_old_program_in_the_local_folder_is_not_touched()
    {
        WriteRelease();
        Write("program", Local, "Themia", "themia.exe");
        Write("uninstaller", Local, "Themia", "uninstall.exe");

        DataFolders.MoveOnce(Roaming, Local);

        Assert.Equal(["themia.exe", "uninstall.exe"], Directory.GetFileSystemEntries(Path.Combine(Local, "Themia")).Select(Path.GetFileName).Order());
        Assert.False(File.Exists(Path.Combine(Local, "Themia 2", "themia.exe")));
        Assert.DoesNotContain(Path.Combine(Local, "Themia"), DataFolders.Leftovers(Roaming, Local));
    }

    [Fact]
    public void S24698_a_new_install_moves_nothing_and_uses_the_new_folder()
    {
        Write("program", Local, "Themia", "themia.exe");

        Assert.Empty(DataFolders.MoveOnce(Roaming, Local));
        Assert.Equal(Path.Combine(Roaming, "Themia 2"), DataFolders.Folder(Roaming));
        Assert.Empty(Directory.GetFileSystemEntries(Roaming));
    }

    [Fact]
    public void S24698_what_is_in_the_new_folder_is_never_written_over()
    {
        WriteRelease();
        Write("{newer}", Roaming, "Themia 2", "state.json");

        DataFolders.MoveOnce(Roaming, Local);

        Assert.Equal("{newer}", File.ReadAllText(Path.Combine(Roaming, "Themia 2", "state.json")));
        Assert.Equal("{views}", File.ReadAllText(Path.Combine(Roaming, "Themia", "state.json")));
    }

    /// <summary>A file another program holds: the user's layout must not be replaced by the defaults for it.</summary>
    [Fact]
    public void S24698_a_move_that_fails_leaves_everything_and_the_old_folder_in_use_until_one_succeeds()
    {
        WriteRelease();
        using (new FileStream(Path.Combine(Roaming, "Themia", "accounts.json"), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.Contains(DataFolders.MoveOnce(Roaming, Local), line => line.Error is not null);
            Assert.False(Directory.Exists(Path.Combine(Roaming, "Themia 2")));
            Assert.Equal(Path.Combine(Roaming, "Themia"), DataFolders.Folder(Roaming));
            Assert.Equal("{views}", File.ReadAllText(Path.Combine(Roaming, "Themia", "state.json")));
        }

        // The next start finds the half-made copy, begins it again and succeeds.
        Assert.All(DataFolders.MoveOnce(Roaming, Local), line => Assert.Null(line.Error));
        Assert.Equal("{accounts}", File.ReadAllText(Path.Combine(Roaming, "Themia 2", "accounts.json")));
        Assert.False(Directory.Exists(Path.Combine(Roaming, "Themia 2.moving")));
    }

    /// <summary>The log makes the new local folder on every start, so its being there does not say the sync data moved.</summary>
    [Fact]
    public void S24698_a_sync_folder_that_could_not_move_is_used_and_moves_at_the_next_start()
    {
        WriteRelease();
        using (new FileStream(Path.Combine(Local, "Themia", "sync", "mail.shelf"), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            DataFolders.MoveOnce(Roaming, Local);
            Write("log", Local, "Themia 2", "logs", "themia.log");
            Assert.Equal(Path.Combine(Local, "Themia", "sync"), DataFolders.Folder(Local, "sync"));
        }

        DataFolders.MoveOnce(Roaming, Local);

        Assert.Equal(Path.Combine(Local, "Themia 2", "sync"), DataFolders.Folder(Local, "sync"));
        Assert.Equal("a shelf", File.ReadAllText(Path.Combine(Local, "Themia 2", "sync", "mail.shelf")));
    }

    /// <summary>A layout file set aside as corrupt leaves accounts and notes without a <c>state.json</c> beside them.</summary>
    [Fact]
    public void S24698_accounts_and_notes_move_without_a_layout_file_too()
    {
        Write("{accounts}", Roaming, "Themia", "accounts.json");

        DataFolders.MoveOnce(Roaming, Local);

        Assert.Equal("{accounts}", File.ReadAllText(Path.Combine(Roaming, "Themia 2", "accounts.json")));
    }
}
