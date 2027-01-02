using Themia.Core.Licensing;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Storage;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-3570]..[S-3584] The General page's Themia Pro, Data and About tabs, what each line asks for and what stands under it.
/// </summary>
public sealed partial class SettingsMenuTests
{
    /// <summary>A licence of the test's own: what the Store said, and what was asked of it.</summary>
    private sealed class FakeLicence : ILicenceMenuHost
    {
        public LicenseStatus Status { get; set; } = new(LicenseTier.Unrestricted, LicenseBasis.DeveloperBuild);

        public bool CanPurchase { get; set; }

        public string? Price { get; set; }

        public string? Refusal { get; set; }

        public int Purchases { get; private set; }

        public int Restores { get; private set; }

        public void Purchase() => Purchases++;

        public void Restore() => Restores++;
    }

    /// <summary>A settings file of the test's own: what was asked of it.</summary>
    private sealed class FakeBackup : IBackupMenuHost
    {
        public List<string> Asked { get; } = [];

        public void Export() => Asked.Add("export");

        public void Import() => Asked.Add("import");

        public void AskReset() => Asked.Add("reset");

        public IReadOnlyList<LayoutBackup> Kept { get; set; } = [];

        public void BackUpNow() => Asked.Add("now");

        public void AskRestore(LayoutBackup backup) => Asked.Add("restore " + Path.GetFileName(backup.Path));
    }

    /// <summary>An install of the test's own: what was opened, and how often the uninstall was asked for.</summary>
    private sealed class FakeAbout : IAboutMenuHost
    {
        public string Version => "1.2.3";

        public string Runtime => ".NET 10.0.0 · Windows App SDK 1.8";

        public List<Uri> Opened { get; } = [];

        public int AskedUninstall { get; private set; }

        public void Open(Uri page) => Opened.Add(page);

        public void AskUninstall() => AskedUninstall++;
    }

    private static string[] KeysOf(SettingsSubmenu submenu) => [.. submenu.Lines.Select(l => l is SettingsSeparator ? "-" : l.Key)];

    private static FakeHost Licensed(LicenseTier tier, LicenseBasis basis, DateTimeOffset? grace = null)
    {
        var host = new FakeHost();
        host.FakeLicence.Status = new LicenseStatus(tier, basis, grace);
        return host;
    }

    // ---- [S-3570] Licence --------------------------------------------------------------------------

    [Fact]
    public void S20670_a_store_build_has_the_one_tab_and_a_build_without_a_package_one_for_each_licence()
    {
        var free = new LicenseStatus(LicenseTier.Free, LicenseBasis.StoreFree);
        var pro = new LicenseStatus(LicenseTier.Pro, LicenseBasis.StorePro);

        // Every basis but the build's without a package: the one content, the copy's own.
        foreach (var basis in Enum.GetValues<LicenseBasis>().Where(b => b != LicenseBasis.DeveloperBuild))
        {
            var status = new LicenseStatus(LicenseTier.Free, basis);
            Assert.Equal([new ProState("pro", "Licence", status, Real: true)], SettingsMenu.ProStates(status));
        }

        Assert.Equal(
            [new ProState("pro", "Licence (Free)", free, Real: false), new ProState("pro/with", "Licence (Pro)", pro, Real: false)],
            SettingsMenu.ProStates(new LicenseStatus(LicenseTier.Unrestricted, LicenseBasis.DeveloperBuild)));
    }

    [Fact]
    public void S20670_each_tab_has_exactly_the_lines_the_store_build_has_in_that_state()
    {
        static string[] Texts(SettingsSubmenu lines) => [.. lines.Lines.Select(l => l switch
        {
            SettingsReading r => r.Text + "|" + r.Value,
            SettingsNote n => n.Text,
            SettingsCommand c => c.Text + "|" + c.Caption + "|" + c.Disabled,
            _ => "-",
        })];

        var free = Licensed(LicenseTier.Free, LicenseBasis.StoreFree);
        free.FakeLicence.CanPurchase = true;
        Assert.Equal(Texts(At<SettingsSubmenu>(free, "pro")), Texts(At<SettingsSubmenu>(new FakeHost(), "pro")));
        Assert.Equal(Texts(At<SettingsSubmenu>(Licensed(LicenseTier.Pro, LicenseBasis.StorePro), "pro")), Texts(At<SettingsSubmenu>(new FakeHost(), "pro/with")));

        // Side by side on the page.
        Assert.Equal(["Licence (Free)", "Licence (Pro)"], SettingsPages.General(new FakeHost()).Tabs.Skip(1).Take(2).Select(t => t.Title));
    }

    /// <summary>[S-3572] The Store's button of a tab's one row: Upgrade or Restore purchases, by the key its outcome is said under.</summary>
    private static SettingsCommand Store(FakeHost host, string key)
        => At<SettingsReading>(host, "pro", "pro/upgrade").Beside.Single(b => b.Key == key + "/run");

    [Theory]
    [InlineData("pro", "pro/upgrade")]
    [InlineData("pro", "pro/restore")]
    public void S20670_a_button_of_a_state_that_is_not_this_copys_asks_the_store_nothing_and_says_so(string state, string button)
    {
        var host = new FakeHost();
        Store(host, button).Run();

        Assert.Equal((0, 0, 0), (host.FakeLicence.Purchases, host.FakeLicence.Restores, host.Mutations));
        Assert.Equal(Str.Shell_License_NothingAsked.Text(), At<SettingsNote>(host, state, button + "/outcome").Text);
    }

    [Theory]
    [InlineData(LicenseTier.Free, LicenseBasis.StoreFree)]
    [InlineData(LicenseTier.Free, LicenseBasis.Checking)]
    [InlineData(LicenseTier.Free, LicenseBasis.StoreUnavailable)]
    [InlineData(LicenseTier.Pro, LicenseBasis.StorePro)]
    [InlineData(LicenseTier.Pro, LicenseBasis.OfflineGrace)]
    public void S3570_every_basis_says_what_this_copy_is_and_why(LicenseTier tier, LicenseBasis basis)
    {
        var status = new LicenseStatus(tier, basis, basis == LicenseBasis.OfflineGrace ? DateTimeOffset.UtcNow.AddDays(5) : null);
        var host = Licensed(tier, basis, status.GraceUntil);

        Assert.Equal(LicenseText.Title(status), At<SettingsReading>(host, "pro", "pro/status").Text);
        var detail = At<SettingsNote>(host, "pro", "pro/status/detail");
        Assert.Equal(LicenseText.Detail(status), detail.Text);
        Assert.NotEmpty(detail.Text);
    }

    [Fact]
    public void S3571_the_free_tier_reads_out_the_widgets_and_views_it_holds()
    {
        var host = Licensed(LicenseTier.Free, LicenseBasis.StoreFree);
        var usage = LicenseUsage.Of(host.State);
        var pro = At<SettingsSubmenu>(host, "pro");

        Assert.Equal(
            ["pro/status", "pro/status/detail", "pro/usage", "-", "pro/upgrade", "pro/upgrade/account", "pro/upgrade/outcome", "pro/restore/outcome"],
            KeysOf(pro));
        Assert.Equal((20, 3), (LicenseRules.FreeWidgetLimit, LicenseRules.FreeViewLimit));
        Assert.Equal(
            [
                new SettingsGauge("Views", usage.Views + " of 3", usage.Views / 3.0),
                new SettingsGauge("Widgets", usage.Widgets + " of 20", usage.Widgets / 20.0),
                new SettingsGauge("Icons", usage.Icons + " · Unlimited", 1) { Unlimited = true },
            ],
            At<SettingsGauges>(host, "pro", "pro/usage").Gauges);

        // Under the words, in their card.
        Assert.Contains(SettingsRows.Cards(pro.Lines), card => card[0].Key == "pro/status" && card[^1].Key == "pro/usage");
    }

    [Theory]
    [InlineData(LicenseBasis.StorePro)]
    [InlineData(LicenseBasis.OfflineGrace)]
    public void S23621_pro_has_the_same_gauges_full_and_unlimited_and_no_upgrade(LicenseBasis basis)
    {
        var host = Licensed(LicenseTier.Pro, basis, DateTimeOffset.UtcNow.AddDays(3));
        var usage = LicenseUsage.Of(host.State);
        var pro = At<SettingsSubmenu>(host, "pro");


        // [S-3572] Restore only while the Store cannot confirm it (owner, 2026-12-31).
        string[] again = basis == LicenseBasis.StorePro ? [] : ["-", "pro/restore", "pro/restore/outcome"];
        Assert.Equal(["pro/status", "pro/status/detail", "pro/usage", .. again], KeysOf(pro).Where(k => k != "pro/status/thanks"));
        Assert.Equal(
            [
                new SettingsGauge("Views", usage.Views + " · Unlimited", 1) { Unlimited = true },
                new SettingsGauge("Widgets", usage.Widgets + " · Unlimited", 1) { Unlimited = true },
                new SettingsGauge("Icons", usage.Icons + " · Unlimited", 1) { Unlimited = true },
            ],
            At<SettingsGauges>(host, "pro", "pro/usage").Gauges);
        Assert.Contains(SettingsRows.Cards(pro.Lines), card => card[0].Key == "pro/status" && card[^1].Key == "pro/usage");
    }

    [Theory]
    [InlineData(LicenseTier.Pro, LicenseBasis.StorePro, 1)]
    [InlineData(LicenseTier.Pro, LicenseBasis.OfflineGrace, 1)]
    [InlineData(LicenseTier.Free, LicenseBasis.StoreFree, 0)]
    [InlineData(LicenseTier.Free, LicenseBasis.Checking, 0)]
    public void S23622_a_copy_with_pro_says_thank_you_once_over_its_gauges(LicenseTier tier, LicenseBasis basis, int times)
    {
        var lines = At<SettingsSubmenu>(Licensed(tier, basis, DateTimeOffset.UtcNow.AddDays(3)), "pro").Lines;

        Assert.StartsWith("Thank you for supporting Themia.", LicenseText.Thanks(), StringComparison.Ordinal);
        Assert.Equal(times, lines.TakeWhile(l => l is not SettingsGauges).Count(l => l is SettingsNote n && n.Text == LicenseText.Thanks()));
    }

    [Fact]
    public void S23620_the_tab_is_called_licence_with_pro_and_without()
        => Assert.All(
            new[] { Licensed(LicenseTier.Free, LicenseBasis.StoreFree), Licensed(LicenseTier.Pro, LicenseBasis.StorePro) },
            host => Assert.Equal("Licence", At<SettingsSubmenu>(host, "pro").Text));

    [Fact]
    public void S3572_upgrade_is_greyed_with_why_while_pro_is_not_on_sale()
    {
        var host = Licensed(LicenseTier.Free, LicenseBasis.StoreFree);

        var upgrade = Store(host, "pro/upgrade");
        Assert.True(upgrade.Disabled);
        Assert.Equal("Upgrade", upgrade.Text);
        Assert.Equal(LicenseText.Purchase(PurchaseOutcome.NotConfigured), At<SettingsReading>(host, "pro", "pro/upgrade").Caption);
    }

    [Fact]
    public void S3572_on_sale_upgrade_carries_the_stores_price_and_asks_the_store()
    {
        var host = Licensed(LicenseTier.Free, LicenseBasis.StoreFree);
        host.FakeLicence.CanPurchase = true;
        Assert.Equal("Upgrade", Store(host, "pro/upgrade").Text);

        host.FakeLicence.Price = "CHF 19.00";
        var upgrade = Store(host, "pro/upgrade");
        Assert.False(upgrade.Disabled);
        Assert.Equal("Upgrade · CHF 19.00", upgrade.Text);
        Assert.Null(At<SettingsReading>(host, "pro", "pro/upgrade").Caption);
        Assert.Equal(["Restore purchases", "Upgrade · CHF 19.00"], At<SettingsReading>(host, "pro", "pro/upgrade").Beside.Select(b => b.Text));

        upgrade.Run();
        Store(host, "pro/restore").Run();
        Assert.Equal(1, host.FakeLicence.Purchases);
        Assert.Equal(1, host.FakeLicence.Restores);
        Assert.Equal(0, host.Mutations);
    }

    [Fact]
    public void S3572_while_the_store_is_asked_its_lines_are_greyed_and_how_it_ends_stands_under_them()
    {
        var host = Licensed(LicenseTier.Free, LicenseBasis.StoreFree);
        host.FakeLicence.CanPurchase = true;
        Assert.Empty(At<SettingsNote>(host, "pro", "pro/restore/outcome").Text);
        Assert.Empty(At<SettingsNote>(host, "pro", "pro/upgrade/outcome").Text);

        host.Outcomes.Say(SettingsMenu.Keys.ProUpgrade, new MenuOutcome("Waiting", Busy: true));
        Assert.True(Store(host, "pro/upgrade").Disabled);
        Assert.True(Store(host, "pro/restore").Disabled);
        Assert.True(At<SettingsNote>(host, "pro", "pro/upgrade/outcome").Busy);

        host.Outcomes.Say(SettingsMenu.Keys.ProUpgrade, new MenuOutcome(LicenseText.Purchase(PurchaseOutcome.NetworkError), Failed: true));
        var said = At<SettingsNote>(host, "pro", "pro/upgrade/outcome");
        Assert.True(said.Critical);
        Assert.False(said.Busy);
        Assert.False(Store(host, "pro/upgrade").Disabled);

        // [S-24776] What helps stands under it, and goes with it.
        host.Outcomes.Say(SettingsMenu.Keys.ProUpgrade, MenuOutcome.Of(new PurchaseResult(PurchaseOutcome.NotFinished)));
        Assert.Equal(Str.Shell_License_OpenStore.Text(), At<SettingsCommand>(host, "pro", "pro/upgrade/store").Text);
        Assert.Equal(Str.Shell_License_ContactSupport.Text(), At<SettingsCommand>(host, "pro", "pro/upgrade/support").Text);
        host.Outcomes.Say(SettingsMenu.Keys.ProUpgrade, MenuOutcome.Of(new PurchaseResult(PurchaseOutcome.Purchased)));
        Assert.DoesNotContain("pro/upgrade/store", KeysOf(At<SettingsSubmenu>(host, "pro")));

        host.Outcomes.Say(SettingsMenu.Keys.ProRestore, new MenuOutcome("Themia Free"));
        Assert.Equal("Themia Free", At<SettingsNote>(host, "pro", "pro/restore/outcome").Text);
    }

    [Fact]
    public void S3573_a_refusal_that_opened_the_menu_is_said_on_top_while_the_limits_apply()
    {
        var host = Licensed(LicenseTier.Free, LicenseBasis.StoreFree);
        host.FakeLicence.Refusal = LicenseText.Refusal(new LicenseUsage(20, 1), 1, 0);

        var pro = At<SettingsSubmenu>(host, "pro");
        Assert.Equal(["pro/refused", "pro/refused/why", "-", "pro/status"], KeysOf(pro).Take(4));
        Assert.Equal(Str.Shell_License_LimitReached.Text(), Assert.IsType<SettingsReading>(pro.Lines[0]).Text);
        Assert.Equal(host.FakeLicence.Refusal, Assert.IsType<SettingsNote>(pro.Lines[1]).Text);

        // Pro since: nothing is refused any more, so nothing is said.
        host.FakeLicence.Status = new LicenseStatus(LicenseTier.Pro, LicenseBasis.StorePro);
        Assert.DoesNotContain(At<SettingsSubmenu>(host, "pro").Lines, l => l.Key.StartsWith("pro/refused", StringComparison.Ordinal));
    }

    // ---- [S-3575] Back up & reset ------------------------------------------------------------------

    [Fact]
    public void S3575_the_data_section_is_one_row_with_import_export_and_reset_then_the_uninstall()
    {
        var host = new FakeHost();
        var backup = At<SettingsSubmenu>(host, SettingsMenu.Keys.Backup);

        Assert.Equal("Data", backup.Text);
        Assert.Equal(["backup/file", "backup/import/outcome", "backup/export/outcome", "backup/reset/outcome", "backup/list", "-", "uninstall"], KeysOf(backup));
        var row = At<SettingsReading>(host, "backup", "backup/file");
        Assert.Equal(
            [("Import", "Import settings"), ("Export", "Export settings"), ("Reset", "Reset all settings…")],
            row.Beside.Select(b => (b.Text, b.Caption!)));

        // What an export holds, and what it does not (owner, 2026-12-25).
        Assert.Equal("Views, widgets and preferences, not accounts or notes.", row.Caption);
        foreach (var button in row.Beside)
        {
            button.Run();
        }

        Assert.Equal(["import", "export", "reset"], host.FakeBackup.Asked);
        Assert.Equal(0, host.Mutations);
    }

    [Fact]
    public void S24989_the_backups_row_saves_one_now_and_lists_each_with_its_moment_its_reason_and_restore()
    {
        var host = new FakeHost();
        host.FakeBackup.Kept =
        [
            new LayoutBackup(Path.Combine("x", "state.daily-20270102-140300.json"), new DateTime(2027, 1, 2, 14, 3, 0), BackupReason.Daily),
            new LayoutBackup(Path.Combine("x", "state.before-import-20261004-090507.json"), new DateTime(2026, 10, 4, 9, 5, 7), BackupReason.Import),
        ];

        var row = At<SettingsSubmenu>(host, "backup", "backup/list");
        Assert.Equal(("Backups", "2"), (row.Text, row.Value));
        var lines = row.Lines.OfType<SettingsReading>().ToList();
        Assert.Equal(["Back up now", "Restore", "Restore"], lines.Select(l => Assert.Single(l.Beside).Text));
        Assert.Equal(("Jan 2, 2027 · 2:03 PM", "Daily backup"), (lines[1].Text, lines[1].Caption));
        Assert.Equal("Before an import", lines[2].Caption);
        foreach (var line in lines)
        {
            line.Beside[0].Run();
        }

        Assert.Equal(["now", "restore state.daily-20270102-140300.json", "restore state.before-import-20261004-090507.json"], host.FakeBackup.Asked);

        // While a dialog of the settings file is up, nothing else of it is started.
        host.Outcomes.Say(SettingsMenu.Keys.BackupImport, new MenuOutcome(string.Empty, Busy: true));
        Assert.All(At<SettingsSubmenu>(host, "backup", "backup/list").Lines.OfType<SettingsReading>(), l => Assert.True(l.Beside[0].Disabled));
    }

    [Fact]
    public void S24988_a_restore_asks_with_the_moment_what_is_saved_first_and_what_changes()
    {
        var done = 0;
        var backup = new LayoutBackup("x", new DateTime(2027, 1, 2, 14, 3, 0), BackupReason.Daily);
        var question = SettingsMenu.RestoreQuestion(backup, [.. Enumerable.Range(1, 8).Select(i => $"change {i}")], () => done++);

        Assert.Equal(("Restore this backup?", "Restore"), (question.Question, question.Accept));
        Assert.StartsWith("Jan 2, 2027 · 2:03 PM\n\nIt replaces", question.Detail, StringComparison.Ordinal);
        Assert.Contains("They are saved first", question.Detail, StringComparison.Ordinal);
        Assert.Contains("• change 6", question.Detail, StringComparison.Ordinal);
        Assert.DoesNotContain("change 7", question.Detail, StringComparison.Ordinal);
        question.Done();
        Assert.Equal(1, done);
    }

    [Fact]
    public void S3576_how_it_went_stands_under_its_line_and_a_dialog_up_greys_the_files_lines()
    {
        var host = new FakeHost();
        host.Outcomes.Say(SettingsMenu.Keys.BackupExport, new MenuOutcome(string.Empty, Busy: true));

        Assert.All(At<SettingsReading>(host, "backup", "backup/file").Beside, b => Assert.True(b.Disabled));

        host.Outcomes.Say(SettingsMenu.Keys.BackupExport, new MenuOutcome("Saved as Themia settings.json"));
        host.Outcomes.Say(SettingsMenu.Keys.BackupImport, new MenuOutcome("This isn't a Themia settings file.", Failed: true));

        Assert.Equal("Saved as Themia settings.json", At<SettingsNote>(host, "backup", "backup/export/outcome").Text);
        Assert.False(At<SettingsNote>(host, "backup", "backup/export/outcome").Critical);
        Assert.True(At<SettingsNote>(host, "backup", "backup/import/outcome").Critical);
        Assert.All(At<SettingsReading>(host, "backup", "backup/file").Beside, b => Assert.False(b.Disabled));
    }

    [Fact]
    public void S3576_closing_the_last_menu_forgets_what_was_said_but_not_what_is_still_out()
    {
        var outcomes = new SettingsOutcomes();
        var changes = 0;
        outcomes.Changed += () => changes++;

        outcomes.Say("pro/upgrade", new MenuOutcome("Waiting", Busy: true));
        outcomes.Say("backup/export", new MenuOutcome("Saved"));
        outcomes.Clear();

        Assert.Null(outcomes.Of("backup/export"));
        Assert.True(outcomes.Busy("pro/upgrade"));
        Assert.Equal(3, changes);

        outcomes.Clear();
        Assert.Equal(3, changes);
    }

    [Fact]
    public void S3578_resets_button_only_asks_and_the_question_says_what_goes_and_where_it_is_kept()
    {
        var host = new FakeHost();
        var row = At<SettingsReading>(host, "backup", "backup/file");
        var reset = row.Beside.Single(b => b.Text == "Reset");

        // [S-2351] Nothing opens in the page: Windows' dialog asks (owner, 2026-12-25).
        Assert.Equal(SettingsRowKind.Note, SettingsRows.KindOf(row));
        Assert.Null(reset.Confirm);
        reset.Run();
        Assert.Equal(["reset"], host.FakeBackup.Asked);

        var done = 0;
        var asked = SettingsMenu.ResetQuestion("state.json", () => done++);
        Assert.Equal((Str.Shell_About_ResetConfirm.Text(), "Reset", true), (asked.Question, asked.Accept, asked.Danger));
        Assert.Contains("state.json", asked.Detail, StringComparison.Ordinal);
        Assert.Equal(0, done);
        asked.Done();
        Assert.Equal(1, done);
    }

    [Fact]
    public void S3577_an_imports_question_says_what_changes_and_nothing_after_it()
    {
        var current = AppState.CreateDefault();
        var incoming = AppState.CreateDefault();
        incoming.Views[0].Name = "Desk";
        incoming.Design.CornerRadiusPx = 4;
        var changes = SettingsTransfer.Compare(current, incoming);
        var imported = 0;

        var question = SettingsMenu.ImportQuestion(changes, () => imported++);

        Assert.Equal(Str.Shell_About_ImportConfirm.Text(), question.Question);
        Assert.Equal(Str.Common_Import.Text(), question.Accept);
        Assert.False(question.Danger);
        var lines = question.Detail!.Split('\n');
        // First of all that what is there now is replaced (owner, 2026-12-25).
        Assert.Equal((Str.SettingsMenu_ImportReplaces.Text(), string.Empty), (lines[0], lines[1]));
        Assert.Equal(Str.Shell_About_WhatChanges.Text(), lines[2]);
        
        // Owner, 2026-12-25: "in settings import it should not show the good to know".
        Assert.NotEmpty(changes);
        Assert.Equal(changes.Select(c => "• " + c), lines[3..]);
        Assert.Equal(0, imported);

        question.Done();
        Assert.Equal(1, imported);
    }

    [Fact]
    public void S24717_the_question_over_a_Themia_1_file_says_what_does_not_come_first()
    {
        var old = new ThemiaOneData { Missing = [ThemiaOneMissing.GitHub, ThemiaOneMissing.Calculator], NotesLost = true };
        var lines = SettingsMenu.ImportQuestion(["change"], () => { }, old).Detail!.Split('\n');

        Assert.Equal(
            [Str.SettingsMenu_ImportReplaces.Text(), "", Str.SettingsMenu_Themia1Accounts.Text(), "Themia 2 has no widget for: GitHub, Calculator.", Str.SettingsMenu_Themia1Notes.Text(), "", Str.Shell_About_WhatChanges.Text(), "• change"],
            lines);
    }

    [Fact]
    public void S3577_the_same_settings_change_nothing_and_a_long_list_is_cut_at_six()
    {
        var same = SettingsMenu.ImportQuestion([], () => { });
        Assert.Contains("• " + Str.Shell_About_NoChanges.Text(), same.Detail!.Split('\n'));

        var many = SettingsMenu.ImportQuestion([.. Enumerable.Range(1, 15).Select(i => "change " + i)], () => { });
        var lines = many.Detail!.Split('\n');
        Assert.Contains("• change 6", lines);
        Assert.DoesNotContain("• change 7", lines);
        Assert.Contains(Str.Shell_About_AndMore.Plural(9), lines);
    }

    // ---- [S-3580] About Themia ---------------------------------------------------------------------

    [Fact]
    public void S3580_about_is_the_name_card_the_studio_with_its_site_then_the_links_and_the_sources_folded()
    {
        var host = new FakeHost();
        var about = At<SettingsSubmenu>(host, SettingsMenu.Keys.About);

        Assert.Equal("About", about.Text);
        Assert.Equal(["about/name", "-", "about/lometics", "-", "about/new", "-", "about/rate", "-", "about/support", "-", "about/privacy", "about/sources"], KeysOf(about));

        // Six cards, none beside another (WR-131: "support and privacy policy should be their own two entries"), then the one folded.
        Assert.Equal(7, SettingsRows.Cards(about.Lines).Count);

        // Karpo's two cards: the mark, the name over one line; Lometics GmbH's site a button beside it.
        var name = At<SettingsReading>(host, "about", "about/name");
        Assert.Equal("Themia", name.Text);
        Assert.Equal(MenuPicture.ThemiaLogo, name.Picture);
        Assert.Equal("Version 1.2.3 · \u200E.NET 10.0.0 · Windows App SDK 1.8\u200E", name.Caption);
        Assert.DoesNotContain('\n', name.Caption!);
        var maker = At<SettingsReading>(host, "about", "about/lometics");
        Assert.Equal(("Lometics GmbH", MenuPicture.Lometics, Str.Shell_About_Studio.Text()), (maker.Text, maker.Picture, maker.Caption));
        Assert.Equal("lometics.com", maker.Beside[0].Text);
        Assert.Equal(AboutLinks.SupportAddress, At<SettingsReading>(host, "about", "about/support").Beside[0].Text);
        Assert.Equal("Open", At<SettingsReading>(host, "about", "about/privacy").Beside[0].Text);

        // Uninstall is the Data section's last row, never About's.
        Assert.DoesNotContain(about.Lines, l => l.Key == SettingsMenu.Keys.Uninstall);
    }

    [Fact]
    public void S24768_what_is_new_is_on_the_website()
    {
        var host = new FakeHost();
        var row = At<SettingsReading>(host, "about", "about/new");
        Assert.Equal(("What's new", "themia.app"), (row.Text, row.Beside[0].Text));

        row.Beside[0].Run();
        Assert.Equal("https://themia.app/changelog/", Assert.Single(host.FakeAbout.Opened).OriginalString);
    }

    [Fact]
    public void S24709_rating_opens_themia_s_own_rating_in_the_store()
    {
        var host = new FakeHost();
        var rate = At<SettingsReading>(host, "about", "about/rate");
        Assert.Equal(("Rate Themia", "Microsoft Store"), (rate.Text, rate.Beside[0].Text));

        rate.Beside[0].Run();
        Assert.Equal("ms-windows-store://review/?ProductId=9NHLPKKJPCV4", Assert.Single(host.FakeAbout.Opened).OriginalString);
    }

    [Fact]
    public void S23849_the_data_sources_are_listed_once_each_with_what_they_are_for_their_site_and_what_their_terms_ask_for()
    {
        var host = new FakeHost();
        var card = At<SettingsSubmenu>(host, "about", "about/sources");
        var lines = card.Lines;
        Assert.Equal("Data sources", card.Text);

        foreach (var source in DataSources.All)
        {
            var row = Assert.IsType<SettingsReading>(Assert.Single(lines, l => l.Key == "about/source/" + source.Name));
            Assert.Equal((source.Name, source.Used.Text(), source.Glyph), (row.Text, row.Caption, row.Glyph));
            row.Beside[0].Run();
            Assert.Equal(source.Site, host.FakeAbout.Opened[^1]);
        }

        Assert.Equal("open-meteo.com", At<SettingsReading>(host, "about", "about/sources", "about/source/Open-Meteo").Beside[0].Text);
        var licence = At<SettingsReading>(host, "about", "about/sources", "about/source/Open-Meteo/licence");
        Assert.Equal(("Licence of Open-Meteo data", "CC BY 4.0"), (licence.Text, licence.Beside[0].Text));
        licence.Beside[0].Run();
        Assert.Equal("https://creativecommons.org/licenses/by/4.0/", host.FakeAbout.Opened[^1].AbsoluteUri);
        Assert.Equal(
            $"Generated using Copernicus Atmosphere Monitoring Service information {DateTime.Today.Year}",
            At<SettingsNote>(host, "about", "about/sources", $"about/source/{DataSources.Copernicus.Name}/credit").Text);
        Assert.Equal(0, host.Mutations);
    }

    [Fact]
    public void S3580_the_links_open_the_studio_the_policy_in_its_language_and_support()
    {
        var host = new FakeHost();
        At<SettingsReading>(host, "about", "about/lometics").Beside[0].Run();
        At<SettingsReading>(host, "about", "about/privacy").Beside[0].Run();
        At<SettingsReading>(host, "about", "about/support").Beside[0].Run();

        Assert.Equal(
            [SettingsMenu.LometicsSite, AboutLinks.Privacy(Locale.En), AboutLinks.Support],
            host.FakeAbout.Opened);

        try
        {
            Strings.SetLocale(Locale.De);
            At<SettingsReading>(host, "about", "about/privacy").Beside[0].Run();
            Assert.Equal(new Uri("https://lometics.com/de/legal/privacy/"), host.FakeAbout.Opened[^1]);
        }
        finally
        {
            Strings.SetLocale(Locale.En);
        }

        Assert.Equal(0, host.Mutations);
    }

    [Fact]
    public void S20680_uninstall_is_the_data_sections_last_row_with_one_button_that_only_asks()
    {
        var host = new FakeHost();
        var data = SettingsPages.General(host).Sections.Last(s => s.Key.StartsWith(SettingsMenu.Keys.Backup, StringComparison.Ordinal));

        var row = Assert.IsType<SettingsReading>(data.Lines[^1]);
        Assert.Equal(("uninstall", "Uninstall Themia"), (row.Key, row.Text));
        Assert.Equal("Uninstall…", row.Beside[0].Text);
        Assert.Null(row.Beside[0].Confirm);

        row.Beside[0].Run();
        Assert.Equal(1, host.FakeAbout.AskedUninstall);
        Assert.Equal(0, host.Mutations);
    }

    [Fact]
    public void S3580_the_new_sections_keep_their_keys_in_every_language()
    {
        static List<string> Keys(IReadOnlyList<SettingsLine> lines) => [.. lines.SelectMany(l => l is SettingsSubmenu s ? (IEnumerable<string>)[s.Key, .. Keys(s.Lines)] : [l.Key])];

        var host = Licensed(LicenseTier.Free, LicenseBasis.StoreFree);
        var english = Keys([.. SettingsMenu.Pro(host), SettingsMenu.Data(host), SettingsMenu.About(host)]);
        try
        {
            Strings.SetLocale(Locale.Ar);
            Assert.Equal(english, Keys([.. SettingsMenu.Pro(host), SettingsMenu.Data(host), SettingsMenu.About(host)]));
            Assert.Equal("إعادة تعيين كل الإعدادات…", At<SettingsReading>(host, "backup", "backup/file").Beside[^1].Caption);
        }
        finally
        {
            Strings.SetLocale(Locale.En);
        }
    }
}
