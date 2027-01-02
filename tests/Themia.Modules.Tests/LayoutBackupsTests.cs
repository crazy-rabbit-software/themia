using Themia.Core.Model;
using Themia.Core.Storage;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24985]..[S-24988] The backups beside the state file: what saves one, what the list makes of the folder, and what goes.</summary>
public sealed class LayoutBackupsTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "themia-tests", Guid.NewGuid().ToString("n"));
    private readonly string _path;
    private DateTime _now = new(2027, 1, 2, 9, 30, 15);

    public LayoutBackupsTests()
    {
        Directory.CreateDirectory(_dir);
        _path = Path.Combine(_dir, "state.json");
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_dir, recursive: true);
        }
        catch (IOException)
        {
            // ignore: temp cleanup is best effort and must not fail a test run
        }
    }

    private LayoutBackups New() => new(_path, now: () => _now);

    private static AppState State(string view = "One")
    {
        var state = new AppState { Views = [ViewState.Create(view)] };
        state.ActiveViewId = state.Views[0].Id;
        return state;
    }

    private string[] Files() => [.. Directory.GetFiles(_dir).Select(f => Path.GetFileName(f)).Where(f => f != "state.json").Order(StringComparer.Ordinal)];

    [Fact]
    public void S24985_a_backup_is_the_exports_own_document_named_for_its_reason_and_moment()
    {
        var state = State();
        Assert.Null(New().Keep(state, BackupReason.Asked, out var kept));

        Assert.Equal(["state.asked-20270102-093015.json"], Files());
        Assert.Equal(SettingsTransfer.Serialize(state), File.ReadAllText(kept!.Path));

        // Another one in the same second has a name of its own: none is written over.
        var again = New();
        Assert.Null(again.Keep(State("Two"), BackupReason.Asked, out _));
        Assert.Equal(["state.asked-20270102-093015.json", "state.asked-20270102-093016.json"], Files());
        Assert.Equal(new DateTime(2027, 1, 2, 9, 30, 16), again.All()[0].At);
    }

    [Theory]
    [InlineData(BackupReason.Daily)]
    [InlineData(BackupReason.Asked)]
    [InlineData(BackupReason.Import)]
    [InlineData(BackupReason.Reset)]
    [InlineData(BackupReason.Upgrade)]
    [InlineData(BackupReason.Restore)]
    public void S24985_every_reasons_name_is_read_back(BackupReason reason)
    {
        var path = LayoutBackups.PathFor(_path, _now, reason);
        Assert.Equal(new LayoutBackup(path, _now, reason), LayoutBackups.Read(_path, path));
    }

    [Fact]
    public void S24985_the_list_holds_backups_alone_and_an_older_versions_too()
    {
        foreach (var name in new[]
        {
            "state.json", "state.json.tmp", "state.json.corrupt-20270101-080000", "state..json", "state.before-import-20261004-090507.json",
            "state.daily-20270101-080000.json.tmp", "state.daily-20271301-080000.json", "state.daily-.json", "state.other-20270101-080000.json", "accounts.json",
        })
        {
            File.WriteAllText(Path.Combine(_dir, name), "x");
        }

        var only = Assert.Single(New().All());
        Assert.Equal((BackupReason.Import, new DateTime(2026, 10, 4, 9, 5, 7)), (only.Reason, only.At));
        Assert.Empty(new LayoutBackups(Path.Combine(_dir, "nowhere", "state.json")).All());
    }

    [Fact]
    public void S24985_a_half_written_backup_is_listed_and_refused_when_it_is_restored()
    {
        var whole = SettingsTransfer.Serialize(State());
        File.WriteAllText(LayoutBackups.PathFor(_path, _now, BackupReason.Daily), whole[..(whole.Length / 2)]);

        var broken = Assert.Single(New().All());
        var read = SettingsTransfer.ReadFile(broken.Path);
        Assert.Null(read.State);
        Assert.NotNull(read.Problem);
    }

    [Fact]
    public async Task S24986_the_first_write_of_a_day_keeps_the_layout_from_before_it()
    {
        await using (var store = new AppStateStore(_path))
        {
            // No file yet: there is nothing to keep.
            store.SaveSoon(StateSnapshot.Take(State("Yesterday")));
            await store.FlushAsync();
            Assert.Empty(Files());
        }

        var before = File.ReadAllBytes(_path);
        await using (var store = new AppStateStore(_path))
        {
            store.SaveSoon(StateSnapshot.Take(State("Today")));
            await store.FlushAsync();
            store.SaveSoon(StateSnapshot.Take(State("Later")));
            await store.FlushAsync();

            var daily = Assert.Single(store.Backups.All());
            Assert.Equal(BackupReason.Daily, daily.Reason);
            Assert.Equal(before, File.ReadAllBytes(daily.Path));
        }

        // Started again the same day: the day has its backup.
        await using (var store = new AppStateStore(_path))
        {
            store.SaveSoon(StateSnapshot.Take(State("Evening")));
            await store.FlushAsync();
            Assert.Single(store.Backups.All());
        }
    }

    [Fact]
    public void S24986_a_day_without_a_change_since_the_last_backup_saves_none()
    {
        var backups = New();
        File.WriteAllText(_path, "one");
        backups.BeforeWrite();
        Assert.Single(backups.All());

        _now = _now.AddDays(1);
        backups.BeforeWrite();
        Assert.Single(backups.All());

        _now = _now.AddDays(1);
        File.WriteAllText(_path, "two");
        backups.BeforeWrite();
        Assert.Equal(2, backups.All().Count);
    }

    [Fact]
    public void S24985_nothing_is_saved_over_a_store_that_only_looks()
    {
        var looks = AppStateStore.Detached(_path).Backups;
        Assert.Null(looks.Keep(State(), BackupReason.Reset, out var kept));
        Assert.Null(kept);
        Assert.Empty(Files());
    }

    [Fact]
    public void S24985_what_cannot_be_saved_is_said()
    {
        // The folder's name is a file's: nothing can be written into it.
        File.WriteAllText(Path.Combine(_dir, "file"), "x");
        var backups = new LayoutBackups(Path.Combine(_dir, "file", "state.json"));
        Assert.NotNull(backups.Keep(State(), BackupReason.Reset, out var kept));
        Assert.Null(kept);
    }

    [Fact]
    public void S24987_a_year_of_days_leaves_the_last_week_and_eight_weeks_before_it()
    {
        var backups = New();
        for (var day = 0; day < 365; day++)
        {
            File.WriteAllText(_path, $"day {day}");
            backups.BeforeWrite();
            _now = _now.AddDays(1);
        }

        var all = backups.All();
        Assert.Equal(BackupThinning.Days + BackupThinning.Weeks, all.Count);
        var last = all[0].At.Date;
        Assert.Equal(Enumerable.Range(0, BackupThinning.Days).Select(d => last.AddDays(-d)), all.Take(BackupThinning.Days).Select(b => b.At.Date));
        Assert.True((last - all[^1].At.Date).TotalDays >= 7 * BackupThinning.Weeks - 7);
        Assert.Equal(all.Select(b => b.Path), New().All().Select(b => b.Path));
    }

    [Fact]
    public void S24987_the_last_before_each_kind_of_change_stays_however_old()
    {
        var upgrade = new LayoutBackup("upgrade", _now.AddYears(-1), BackupReason.Upgrade);
        var asked = Enumerable.Range(0, 20).Select(i => new LayoutBackup($"asked {i}", _now.AddMinutes(-i), BackupReason.Asked)).ToList();

        var gone = BackupThinning.Gone([.. asked.Append(upgrade).Select(b => (b, 1L))], asked[0]);

        Assert.Equal(asked.Skip(BackupThinning.Others), gone);
    }

    [Fact]
    public void S24987_over_the_room_the_oldest_go_and_what_was_just_saved_stays()
    {
        const long big = BackupThinning.MaxBytes / 2;
        var all = Enumerable.Range(0, 4).Select(i => new LayoutBackup($"{i}", _now.AddMinutes(-i), BackupReason.Asked)).ToList();

        Assert.Equal(all.Skip(2), BackupThinning.Gone([.. all.Select(b => (b, big))], all[0]));
        Assert.Equal(all.Skip(1), BackupThinning.Gone([.. all.Select(b => (b, BackupThinning.MaxBytes * 2))], all[0]));

        // A clock set back: the one just saved is not the newest by its name, and stays all the same.
        Assert.DoesNotContain(all[3], BackupThinning.Gone([.. all.Select(b => (b, big))], all[3]));
    }
}
