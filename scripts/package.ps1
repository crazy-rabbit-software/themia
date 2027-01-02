<#
.SYNOPSIS
    Build Themia's Microsoft Store package: an UNSIGNED .msixupload (and the .msix inside it).

.DESCRIPTION
    [S-1060] Publishes the app with Native AOT as a single-project MSIX (-p:ThemiaPackage=true, which
    switches WindowsPackageType to MSIX for this build only) from src/Themia.App/Package.appxmanifest,
    and leaves in -OutDir:

        Themia_<version>_x64.msixupload   what Partner Center takes (the .msix plus its symbols)
        Themia_<version>_x64.msix         the same package, for inspection or a local sideload test

    [S-25045] With -Architecture x64,arm64 the one upload holds a package and symbols for each, and the Store
    gives every PC its own: Themia_<version>_x64_arm64.msixupload, and a .msix of each beside it. They are two
    packages and no .msixbundle: a product that once shipped a bundle can never go back to plain packages.

    Nothing is signed: the Store signs the package with its own certificate for the reserved
    publisher. This script never creates, imports, trusts or references a certificate.

    The version comes from the manifest's Identity/@Version (the one place it is kept; the Store
    wants the fourth part 0) and is stamped into Themia.exe as well, so About shows what the Store
    installed.

    While the manifest still carries the identity placeholders (see the comment at its top), the
    package builds, but Partner Center will refuse it; the script says so.

    Sideload test (manual, the user's call - it needs a certificate this script will not make):
    see docs/STORE.md.

.PARAMETER OutDir
    Where the packages go. Default: artifacts\store under the repository root (git-ignored).

.PARAMETER ArtifactsPath
    The dotnet --artifacts-path for the build's intermediate files. Default: artifacts\store-build.

.PARAMETER Architecture
    The processors the upload is for: x64, arm64 or both. Default: x64. arm64 needs the C++ build tools for ARM64.
#>
[CmdletBinding()]
param(
    [string] $OutDir,
    [string] $ArtifactsPath,
    [string[]] $Architecture = @('x64')
)

$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repoRoot 'src\Themia.App\Themia.App.csproj'
$manifestPath = Join-Path $repoRoot 'src\Themia.App\Package.appxmanifest'
if (-not $OutDir) { $OutDir = Join-Path $repoRoot 'artifacts\store' }
if (-not $ArtifactsPath) { $ArtifactsPath = Join-Path $repoRoot 'artifacts\store-build' }
$OutDir = [System.IO.Path]::GetFullPath($OutDir)
$ArtifactsPath = [System.IO.Path]::GetFullPath($ArtifactsPath)

# x64 first, each once, however they were asked for: the upload's name says them in that order.
# (`powershell -File` hands over "x64,arm64" as one word.)
$asked = @($Architecture -split ',' | ForEach-Object { $_.Trim() })
$unknown = @($asked | Where-Object { $_ -notin 'x64', 'arm64' })
if ($unknown.Count -gt 0) { throw "-Architecture is x64, arm64 or both, not '$($unknown -join ', ')'." }
$Architecture = @('x64', 'arm64' | Where-Object { $asked -contains $_ })

. (Join-Path $PSScriptRoot 'native-tools.ps1')
Use-NativeTools $Architecture

# ---- The manifest: version and identity -------------------------------------------------------
[xml] $manifest = Get-Content -LiteralPath $manifestPath -Raw
$identity = $manifest.Package.Identity
$version = [string] $identity.Version
if ($version -notmatch '^(\d+)\.(\d+)\.(\d+)\.0$') {
    throw "Package.appxmanifest Identity/@Version is '$version'; the Store needs Major.Minor.Build.0."
}
$appVersion = "$($Matches[1]).$($Matches[2]).$($Matches[3])"

# [S-1073] Windows refuses to register a package with a Resource language whose script it cannot
# tell from the tag ('ha', 'yo': 0x80073CF6 at install), while Partner Center and certification
# accept it. Asked of Windows itself, in Windows PowerShell, which can load the WinRT type.
$languages = @($manifest.Package.Resources.Resource | ForEach-Object { [string] $_.Language })
$malformed = @($languages | Where-Object { $_ -notmatch '^[A-Za-z0-9]+(-[A-Za-z0-9]+)*$' })
if ($malformed.Count -gt 0) { throw "Package.appxmanifest declares malformed Resource languages: $($malformed -join ', ')." }
$probe = '$null = [Windows.Globalization.Language, Windows.Globalization, ContentType=WindowsRuntime]; ' +
    "foreach (`$t in '$($languages -join "','")') { " +
    'if (-not [Windows.Globalization.Language]::IsWellFormed($t) -or (New-Object Windows.Globalization.Language $t).Script -eq "Zyyy") { $t } }'
$unknownScript = @(& powershell.exe -NoProfile -NonInteractive -EncodedCommand ([Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($probe))))
if ($LASTEXITCODE -ne 0) { throw "The Resource language check did not run (powershell.exe exit code $LASTEXITCODE)." }
if ($unknownScript.Count -gt 0) {
    throw ("Package.appxmanifest declares Resource languages Windows cannot register: $($unknownScript -join ', '). " +
        "Give each its script, as in 'ha-Latn' ([S-1073]).")
}

$placeholders = @()
if ($identity.Name -like '*.RESERVE') { $placeholders += "Identity/@Name ($($identity.Name))" }
if ($identity.Publisher -eq 'CN=00000000-0000-0000-0000-000000000000') { $placeholders += "Identity/@Publisher ($($identity.Publisher))" }

Write-Host "Packaging Themia $version for $($Architecture -join ' and ') (Native AOT, MSIX, unsigned)..." -ForegroundColor Cyan

Add-Type -AssemblyName System.IO.Compression.FileSystem

# The <Identity> of the package in a stream.
function Get-PackageIdentity([System.IO.Stream] $stream) {
    $package = New-Object System.IO.Compression.ZipArchive $stream
    try {
        $reader = New-Object System.IO.StreamReader $package.GetEntry('AppxManifest.xml').Open()
        try { return ([xml] $reader.ReadToEnd()).Package.Identity } finally { $reader.Dispose() }
    } finally {
        $package.Dispose()
    }
}

$built = @()
foreach ($arch in $Architecture) {
    # Each processor's build stands alone: x64 in the folder itself, as the only one, arm64 in one of its own.
    $build = if ($arch -eq 'x64') { $ArtifactsPath } else { Join-Path $ArtifactsPath $arch }
    $target = if ($arch -eq 'x64') { @() } else { @('-r', "win-$arch") }

    $stage = Join-Path $build 'AppPackages'
    if (Test-Path $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }

    # The tooling keeps the manifest it made for the upload from an earlier build and does not make it anew for a new version:
    # the .msixupload of 2.0.1 held a package that said 2.0.0. So the one of an earlier build goes first.
    if (Test-Path $build) {
        Get-ChildItem -LiteralPath $build -Recurse -File -Filter 'AppxManifest.xml' |
            Where-Object { $_.Directory.Name -eq 'Upload' } | Remove-Item -Force
    }

    # AppxPackageDir ends in a forward slash: a trailing backslash before the closing quote would escape
    # the quote. The MSIX tooling packs the Native AOT publish output (no managed Themia.dll ships).
    # The tooling's own symbol package is off: it takes the managed Themia.pdb, which names nothing in a native build ([S-24850], below).
    & dotnet publish $project `
        -c Release `
        --artifacts-path $build `
        @target `
        -p:ThemiaPackage=true `
        -p:Version=$appVersion `
        -p:GenerateAppxPackageOnBuild=true `
        -p:UapAppxPackageBuildMode=StoreUpload `
        -p:AppxBundle=Never `
        -p:AppxPackageSigningEnabled=false `
        -p:AppxSymbolPackageEnabled=false `
        "-p:AppxPackageDir=$stage/"
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE." }

    # ---- Collect and check ------------------------------------------------------------------------
    $upload = @(Get-ChildItem $stage -Recurse -Filter '*.msixupload')
    $msix = @(Get-ChildItem $stage -Recurse -Filter '*.msix')
    if ($upload.Count -ne 1 -or $msix.Count -ne 1) {
        throw "Expected one .msixupload and one .msix under '$stage', found $($upload.Count) and $($msix.Count)."
    }

    # The package must hold the native executable and the compiled XAML (the published build dies at
    # the first InitializeComponent without them), and must not be signed.
    $zip = [System.IO.Compression.ZipFile]::OpenRead($msix[0].FullName)
    try {
        $names = $zip.Entries | ForEach-Object { $_.FullName }
    } finally {
        $zip.Dispose()
    }
    foreach ($required in @('Themia.exe', 'AppxManifest.xml', 'resources.pri')) {
        if ($names -notcontains $required) { throw "The package has no $required." }
    }
    if (-not ($names | Where-Object { $_ -like '*.xbf' })) { throw 'The package has no compiled XAML (.xbf).' }
    if ($names | Where-Object { $_ -like '*.pdb' }) { throw 'The package holds symbols; they belong in the upload alone.' }
    if ($names -contains 'AppxSignature.p7x') { throw 'The package is signed; the Store upload must not be.' }
    if ($names | Where-Object { $_ -like 'Themia.dll' -or $_ -like 'Themia.Core.dll' }) {
        throw 'The package holds managed Themia assemblies: the Native AOT publish did not run.'
    }

    # What Partner Center reads is the package inside the upload, which is built apart from the .msix: both must say this version.
    $outer = [System.IO.Compression.ZipFile]::OpenRead($upload[0].FullName)
    try {
        $inner = @($outer.Entries | Where-Object { $_.FullName -like '*.msix' })
        if ($inner.Count -ne 1) { throw "The upload holds $($inner.Count) packages, not one." }
        $uploaded = Join-Path (New-Item -ItemType Directory -Force -Path (Join-Path $stage 'uploaded')) $inner[0].Name
        [System.IO.Compression.ZipFileExtensions]::ExtractToFile($inner[0], $uploaded)
    } finally {
        $outer.Dispose()
    }
    $uploadIdentity = Get-PackageIdentity ([System.IO.File]::OpenRead($uploaded))
    $msixIdentity = Get-PackageIdentity ([System.IO.File]::OpenRead($msix[0].FullName))
    if ($uploadIdentity.Version -ne $version -or $msixIdentity.Version -ne $version) {
        throw "The manifest says $version, but the upload holds $($uploadIdentity.Version) and the .msix is $($msixIdentity.Version). Build with an empty -ArtifactsPath."
    }
    if ($uploadIdentity.ProcessorArchitecture -ne $arch -or $msixIdentity.ProcessorArchitecture -ne $arch) {
        throw "Built for $arch, but the upload's package says $($uploadIdentity.ProcessorArchitecture) and the .msix $($msixIdentity.ProcessorArchitecture)."
    }
    $foreign = @($uploaded, $msix[0].FullName | ForEach-Object { Get-ForeignBinaries $_ $arch } | Select-Object -Unique)
    if ($foreign.Count -gt 0) { throw "The $arch package holds files an $arch process cannot load: $($foreign -join ', ')." }

    # [S-24850] The symbols of this very Themia.exe go into the upload, for the Store alone: without them Partner Center names no crash
    # and no hang. An .appxsym is a zip of .pdb files.
    $native = Join-Path $build "bin\Themia.App\release_win-$arch\native"
    $pdb = Join-Path $native 'Themia.pdb'
    if (-not (Test-Path $pdb)) { throw "The native build left no Themia.pdb under '$native'." }
    $zip = [System.IO.Compression.ZipFile]::OpenRead($msix[0].FullName)
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        $packed = $zip.GetEntry('Themia.exe').Open()
        try { $packedHash = [BitConverter]::ToString($sha.ComputeHash($packed)) -replace '-', '' } finally { $packed.Dispose() }
    } finally {
        $sha.Dispose()
        $zip.Dispose()
    }
    if ($packedHash -ne (Get-FileHash -LiteralPath (Join-Path $native 'Themia.exe') -Algorithm SHA256).Hash) {
        throw "The packed Themia.exe is not the one '$native' has the symbols of. Build with an empty -ArtifactsPath."
    }
    $symbols = Join-Path $stage "Themia_${version}_$arch.appxsym"
    $zip = [System.IO.Compression.ZipFile]::Open($symbols, 'Create')
    try { $null = [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $pdb, 'Themia.pdb') } finally { $zip.Dispose() }

    $built += [pscustomobject] @{ Arch = $arch; Msix = $msix[0].FullName; Upload = $upload[0].FullName; Uploaded = $uploaded; Symbols = $symbols; Files = $names.Count }
}

New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

# The first package's upload is the one that goes out; the others join it, and the symbols of each.
$uploadOut = Join-Path $OutDir "Themia_${version}_$($Architecture -join '_').msixupload"
Copy-Item -LiteralPath $built[0].Upload -Destination $uploadOut -Force
$zip = [System.IO.Compression.ZipFile]::Open($uploadOut, 'Update')
try {
    foreach ($one in $built) {
        $joining = if ($one -eq $built[0]) { @($one.Symbols) } else { @($one.Uploaded, $one.Symbols) }
        foreach ($file in $joining) {
            $null = [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $file, (Split-Path -Leaf $file), 'NoCompression')
        }
    }
} finally {
    $zip.Dispose()
}

Write-Host ''
Write-Host ('  {0,-14} {1:N1} MB  {2}' -f 'msixupload', ((Get-Item $uploadOut).Length / 1MB), $uploadOut) -ForegroundColor Green
foreach ($one in $built) {
    $msixOut = Join-Path $OutDir "Themia_${version}_$($one.Arch).msix"
    Copy-Item -LiteralPath $one.Msix -Destination $msixOut -Force
    Write-Host ('  {0,-14} {1:N1} MB  {2}' -f 'msix', ((Get-Item $msixOut).Length / 1MB), $msixOut) -ForegroundColor Green
    Write-Host ('  {0,-14} {1:N1} MB  in the msixupload' -f 'symbols', ((Get-Item $one.Symbols).Length / 1MB)) -ForegroundColor Green
    Write-Host ('  {0,-14} {1}' -f 'files', $one.Files) -ForegroundColor Green
}

if ($placeholders.Count -gt 0) {
    Write-Host ''
    Write-Warning ("Partner Center will refuse this upload: the manifest still has placeholders for " + ($placeholders -join ' and ') +
        ". Copy the values from Partner Center > Product identity into src\Themia.App\Package.appxmanifest.")
}
