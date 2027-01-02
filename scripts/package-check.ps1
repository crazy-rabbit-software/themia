<#
.SYNOPSIS
    Start a built Store package's executable and register the package on this PC under a test
    identity, then remove it again.

.DESCRIPTION
    [S-1073] The last thing the Store's install does is register the package, and Windows checks
    things there that packaging, Partner Center and certification do not: 1.0.0.0 was certified and
    published, and the Store could not install it (0x80073CF6, a Resource language Windows did not
    accept).
    Run this on every package before it is uploaded.

    The script unpacks the .msix into a temporary folder, starts the packed Themia.exe with
    `--render list` (it prints its usage and exits: no window, no hand-off to a running Themia),
    renames the package identity to <Name>.RegTest so it never meets an installed Themia or its
    data, registers the loose files (this needs Developer Mode; no certificate is made or trusted),
    and removes the test package and the folder again whatever happened.

    An arm64 package starts and registers on an ARM PC alone: run this there for it ([S-25047]).

.PARAMETER Package
    The .msix to check. Default: the newest one for this PC's processor in artifacts\store.
#>
[CmdletBinding()]
param(
    [string] $Package
)

$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$here = if ('ARM64' -in $env:PROCESSOR_ARCHITECTURE, $env:PROCESSOR_ARCHITEW6432) { 'arm64' } else { 'x64' }
if (-not $Package) {
    $newest = Get-ChildItem (Join-Path $repoRoot 'artifacts\store') -Filter "Themia_*_$here.msix" -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if (-not $newest) { throw "No Themia_*_$here.msix in artifacts\store. Run scripts\package.ps1 first, or pass -Package." }
    $Package = $newest.FullName
}
$Package = (Resolve-Path -LiteralPath $Package).Path

$layout = Join-Path ([System.IO.Path]::GetTempPath()) ("themia-regtest-" + [guid]::NewGuid().ToString('N'))
$testName = $null
$failure = $null

try {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [System.IO.Compression.ZipFile]::ExtractToDirectory($Package, $layout)

    $for = [string] ([xml] [System.IO.File]::ReadAllText((Join-Path $layout 'AppxManifest.xml'))).Package.Identity.ProcessorArchitecture
    if ($for -eq 'arm64' -and $here -ne 'arm64') { throw 'An arm64 package starts and registers on an ARM PC alone: it is NOT checked.' }

    # The packed executable starts: `--render list` is the one command a Release build knows; it
    # prints its usage and exits without a window (a build without its compiled XAML or with an
    # AOT-only fault dies here).
    Write-Host "Starting the packed Themia.exe (--render list)..." -ForegroundColor Cyan
    $listed = Join-Path $layout 'render-list.txt'
    $run = Start-Process -FilePath (Join-Path $layout 'Themia.exe') -ArgumentList '--render', 'list' `
        -RedirectStandardOutput $listed -WindowStyle Hidden -PassThru
    $null = $run.Handle # held from now on: without it the exit code is lost after a timed wait
    if (-not $run.WaitForExit(60000)) {
        $run.Kill()
        throw 'The packed Themia.exe did not answer --render list within a minute.'
    }
    if ($run.ExitCode -ne 0) { throw "The packed Themia.exe --render list exited with $($run.ExitCode)." }
    if (-not (Select-String -LiteralPath $listed -SimpleMatch -Pattern '--render list' -Quiet)) {
        throw 'The packed Themia.exe --render list printed no usage.'
    }
    Remove-Item -LiteralPath $listed -Force

    $manifestPath = Join-Path $layout 'AppxManifest.xml'
    $text = [System.IO.File]::ReadAllText($manifestPath)
    if ($text -notmatch '<Identity\s+Name="([^"]+)"') { throw "No Identity/@Name in the package's AppxManifest.xml." }
    $name = $Matches[1]
    $testName = "$name.RegTest"
    $text = $text.Replace("<Identity Name=`"$name`"", "<Identity Name=`"$testName`"")
    if ($text -notmatch [regex]::Escape("<Identity Name=`"$testName`"")) { throw 'Could not rename the package identity for the test.' }
    [System.IO.File]::WriteAllText($manifestPath, $text, (New-Object System.Text.UTF8Encoding $true))

    Write-Host "Registering $([System.IO.Path]::GetFileName($Package)) as $testName..." -ForegroundColor Cyan
    try {
        Add-AppxPackage -Register $manifestPath
    } catch {
        $failure = $_.Exception.Message
    }

    if (-not $failure) {
        $registered = @(Get-AppxPackage -Name $testName)
        if ($registered.Count -ne 1) { $failure = "Windows reported no error, but $testName is not registered." }
        elseif ([string] $registered[0].Status -ne 'Ok') { $failure = "$testName is registered with status $($registered[0].Status)." }
    }
} finally {
    if ($testName) { Get-AppxPackage -Name $testName | Remove-AppxPackage }
    if (Test-Path -LiteralPath $layout) { Remove-Item -LiteralPath $layout -Recurse -Force -ErrorAction SilentlyContinue }
}

if ($testName -and @(Get-AppxPackage -Name $testName).Count -gt 0) {
    throw "The test package $testName is still registered. Remove it: Get-AppxPackage -Name $testName | Remove-AppxPackage"
}
if ($failure) {
    Write-Host ''
    Write-Host $failure -ForegroundColor Red
    throw 'Windows refuses to register this package: the Store could not install it. Do not upload it.'
}

Write-Host "Windows registers the package (test identity removed again)." -ForegroundColor Green
