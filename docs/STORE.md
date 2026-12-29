# Microsoft Store release

Themia ships through the Microsoft Store only: the Store installs it, updates it and sells the Pro
add-on. Every other build (F5, `dotnet build`, `scripts/publish.ps1`) is unpackaged, runs as a
**Developer build** and is unrestricted. Spec: `docs/spec/release.md`, section *Microsoft Store package and
licensing* ([S-1060]..[S-1071]).

## One-time setup in Partner Center

1. **The product** (done 2026-12-06): an *MSIX or PWA app*, Store ID `9NHLPKKJPCV4`, on the developer
   account "Nathan Walser" (the publisher shown; owner, 2026-12-28: that is fine). **The Store's names follow the
   major version** (owner, 2026-12-28): this product is **Themia 2**, the old *EXE or MSI app* (the Tauri build,
   `XP8M4MVFKMT6DV`) **Themia 1**. Both are published under
   these names since 2026-12-29; the names "Themia Widgets" and "Themia Classic" can be deleted now (Product
   management › Manage app names). "Themia" stays reserved on the old product,
   so nobody else can take it.
2. **Product identity** (Product management › Product identity; in `src/Themia.App/Package.appxmanifest`):
   - `Package/Identity/@Name` = `NathanWalser.ThemiaWidgets` (permanent, from the first name reserved)
   - `Package/Identity/@Publisher` = `CN=C470EED8-37EC-4C04-9586-6B249062A51A`
   - `Package/Properties/PublisherDisplayName` = `Nathan Walser`
   - `Package/Properties/DisplayName` must be a name reserved for the product: `Themia 2`.
3. **Pro add-on** (created 2026-12-06): type **Durable**, product id `themia-pro`, Store ID
   `9NS1KCMDH31Z`, in `StoreIds.ProAddOn` (`src/Themia.App/Services/Licensing/StoreIds.cs`). On sale since 2026-12-29
   (lifetime Forever, USD 18.99).
   The account's tax and payout profiles are complete and assigned to Microsoft Store, paid out in CHF (Account
   settings › Payout and tax › Payout and tax profile assignment). An add-on with a price cannot be submitted until
   all three statuses there, *Verification status* too, say Complete.
4. **Restricted capability `runFullTrust`**: say in the submission notes that Themia is a Win32
   desktop app (desktop windows, input hooks, audio and Wi-Fi APIs). `radios` and `bluetooth` are
   for the Bluetooth widget.
5. The Store listing, age rating, a privacy policy URL (required, since Themia goes online) and
   screenshots: every text, URL and answer to paste is in [STORE-LISTING.md](STORE-LISTING.md).

## Ready to submit: checklist

Done in this repository:

- Single-project MSIX, Native AOT, Windows App SDK self-contained, unsigned (`scripts/package.ps1`).
- The product's identity and publisher display name (`Nathan Walser`); every logo size in `Assets/Package/`.
- The 40 interface languages declared ([S-1073]); targets Windows 10 2004 and later, and Windows 11, x64 (10.0.19041.0+, [S-24781]).
- Capabilities limited to what is used ([S-1061]), with the certification notes in STORE-LISTING.md.
- Privacy policy and support address in ⚙ › General › About ([S-1072]) and in the listing.
- Store licensing for the Pro add-on with a 7-day offline grace ([S-1063]..[S-1069]).

Still open, in order:

1. One real purchase on 2.0.1 or later, to see Pro unlock at once ([S-24704]).
2. Run `scripts/package.ps1`. Microsoft sign-in needs no review, but the app registration's
   publisher should be verified (Lometics' Microsoft Partner Network id).
3. *Deferred:* Google. Themia does not offer Google accounts for now (SPEC [S-3562]): Gmail read
   access (`gmail.readonly`) is a *restricted* scope, and until the OAuth app passes Google's
   verification, including the CASA security assessment, it is limited to 100 test users and shows
   the "unverified app" warning (calendar, contacts and tasks are *sensitive* scopes and need the
   lighter brand verification; docs/GOOGLE-VERIFICATION.md). The first submission needs neither
   the verification nor `THEMIA_CLIENT_SECRETS`. When Google is offered again, put the Google
   Desktop client secret in `THEMIA_CLIENT_SECRETS` before packaging (without it Google sign-in
   does not work in the package) and Google back into STORE-LISTING.md.
4. Sideload test of the package (below), then the Windows App Certification Kit on it:
   `appcert.exe test -appxpackagepath Themia_<v>_x64.msix -reportoutputpath wack.xml`, elevated.
5. The pictures of this build: `store/capture.ps1`, then `node store/compose.mjs` ([store/README.md](../store/README.md)).
6. Upload the `.msixupload`, fill in the listing, and submit. Publish hidden first if you want to
   test a real Pro purchase.

## Releasing

A release is a tag; `.github/workflows/release.yml` tests, packs, checks and publishes it
([S-1081]).

```powershell
# 1. On main: set Package.appxmanifest Identity/@Version (Major.Minor.Build.0), move CHANGELOG.md's
#    Unreleased notes under "## [1.0.2] - <date>" (the tag's tests fail otherwise), commit, push.
# 2. Tag that commit and push the tag:
git tag v1.0.2
git push origin v1.0.2
```

The run then goes: `test` (both suites) and `package` (`package.ps1`, `package-check.ps1`) side by
side, the package kept on the run (Artifacts) for a week; when both passed, `store` (the update
submitted to the Microsoft Store, published as soon as certification passes). The Store takes about
a day; Partner Center mails the result.

**No GitHub release is made, by the pipeline or by hand.** Themia 2 is published in the Microsoft
Store alone. The repository's releases are the old (0.x) Themia's installers, and its updater reads
`releases/latest/download/latest.json`: a release of the Store's package becomes "latest" and that
file is gone for every installed 0.x (v1.0.1 did so for some hours on 2026-12-07, and themia.app's
download link led to a file nobody can install). The 0.x releases stay as they are.

To try the pipeline without releasing, push a tag `v1.0.2-rc.1`: it stops after `test` and
`package` and keeps the package on the run. Delete the tag afterwards
(`git push origin :refs/tags/v1.0.2-rc.1`).

**One-time setup for `store`** (until it is done, a release stops at the package kept on its run:
`gh run download <run> -n Themia_1.0.2_x64`, uploaded by hand in Partner Center > Themia 2 >
Packages):

1. Partner Center > Account settings > Tenants: associate a Microsoft Entra ID tenant with the
   developer account (or create one there).
2. Account settings > User management > Microsoft Entra applications: create an application with
   the **Manager** role, and a key for it. Partner Center shows the key once.
3. In this repository's settings > Secrets and variables > Actions:
   - secrets `STORE_TENANT_ID` (the tenant's id), `STORE_CLIENT_ID` (the application's id),
     `STORE_CLIENT_SECRET` (the key), `STORE_SELLER_ID` (Account settings > Legal info > Seller ID);
   - variable `STORE_SUBMIT` = `true`.

   The same four values serve every product of the account (Karpo's pipeline uses them too).

What the pipeline cannot do: a submission that changes the listing, the screenshots, the price or
the age rating (Partner Center; the next pipeline release carries the change on), the Pro add-on's
own submission, and a release while another submission is still in certification (msstore
refuses; start the `store` job again once it is through).

## Building a submission

```powershell
# 1. Set the version: Package.appxmanifest Identity/@Version, Major.Minor.Build.0
# 2. The client secrets the build compiles in ([S-9917]): one variable, an entry per provider whose
#    sign-in needs one (today Google's Desktop client, deferred while Google is held back, [S-3562]).
#    Never committed; keep it in .env.
$env:THEMIA_CLIENT_SECRETS = "google=<Google Desktop client secret>"
# 3. Build (Native AOT, unsigned):
.\scripts\package.ps1
#    -> artifacts\store\Themia_<version>_x64.msixupload  (upload this)
#    -> artifacts\store\Themia_<version>_x64.msix        (the same package)
# 4. Let Windows register it, under a test identity that is removed again (needs Developer Mode):
.\scripts\package-check.ps1
```

Never upload a package `package-check.ps1` has not passed. Registering is the last step of the
Store's install, and Windows refuses things there that Partner Center and certification let
through: 1.0.0.0 was certified and published on 2026-12-07 and the Store could not install it
(0x80073CF6), because its manifest declared the languages `ha` and `yo` without their script
([S-1073]).

The package is **not signed**. The Store signs it on ingestion with its own certificate for the
reserved publisher. No certificate is created, imported or referenced anywhere in this repository.
The script warns if an identity placeholder is in the manifest again. Partner Center refuses such
an upload.

## Local sideload test (manual)

Windows only installs signed packages, so a local test needs a self-signed certificate whose subject
equals the manifest's `Publisher`. This is a deliberate manual step for the developer. The scripts
never do it, because it means trusting a certificate on the machine.

1. In an elevated PowerShell, create a test certificate whose subject is the manifest's publisher
   (`CN=C470EED8-37EC-4C04-9586-6B249062A51A`), export
   it as `.pfx`, and import the public part into *Local Machine › Trusted People*.
2. Sign a **copy** of the `.msix` with it: `signtool sign /fd SHA256 /f test.pfx /p <pwd> Themia_<v>_x64.msix`.
   Never upload a self-signed package.
3. Install it by double-clicking it, or with `Add-AppxPackage .\Themia_<v>_x64.msix`. Quit any
   unpackaged Themia first.
4. Check:
   - Start menu tile and taskbar icon use the Themia logo; ⚙ › General › About shows the manifest version.
   - The edit bar's ⚙ › Start with Windows toggles the `ThemiaStartup` task (also visible in
     Settings › Apps › Startup), and a sign-in starts Themia.
   - Starting Themia again from the Start menu while it runs enters edit mode with ⚙ open on the
     main display; the startup task starting it at sign-in while a copy runs opens nothing.
   - The edit bar's ⚙ › Licence says **Themia Free** (a sideloaded package has no Store licence),
     reads out the usage of 20 widgets and 3 views and the icons (no limit), and the 21st widget (place, paste, duplicate)
     or the 4th view is refused; the notice's See plans opens ⚙ › Licence on that display, the
     refusal on top. Nothing already there is removed. Upgrade opens the Store's dialog over the
     desktop once the add-on is on sale.
   - The Bluetooth widget lists devices (radios/bluetooth capabilities).
   - Volume/Mixer device picks switch the Windows default output.
   - Errors still reach Event Viewer › Application (source *Themia*, with the "description cannot
     be found" preamble: the package registers no event message file).
   - ⚙ › General › Uninstall Themia: no "also delete" choice (the data goes with the package);
     Uninstall… asks first. Themia closes, the package is removed,
     and `%LOCALAPPDATA%\Packages\<family name>` is gone.
5. Remove the package (`Get-AppxPackage *Themia* | Remove-AppxPackage`) and delete the test
   certificate from *Trusted People*.

What a purchase says without the Store can be tested on a PC whose Store app is removed (Windows Sandbox comes without it):
Upgrade says it is not installed and how to get it back ([S-24775]).

A real purchase can only be tested once the app is published (it may be hidden): install it from the
Store and buy Pro in the Store's sandbox or with a promo code.
