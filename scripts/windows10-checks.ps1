<#
.SYNOPSIS
    The release pipeline's Windows 10 try ([S-24782]): install the package, start Themia as a person does, look at the desktop.

.DESCRIPTION
    Only on a throwaway machine of the pipeline: it installs Themia under its own identity and starts it, which on a PC in use
    would toggle the running copy's edit mode.
    Exit 1 when the package does not register, Themia is gone after its start, or it logged an error on the way. The desktop's
    picture and Themia's log are left in -Out.

.PARAMETER Package
    The .msix to try.

.PARAMETER Out
    The folder the picture and the log go to.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $Package,
    [Parameter(Mandatory)] [string] $Out
)

$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true') { throw 'Only for the pipeline: it installs and starts Themia on this machine.' }

New-Item -ItemType Directory -Force $Out | Out-Null
$os = Get-CimInstance Win32_OperatingSystem
Write-Host "On $($os.Caption), build $($os.BuildNumber)"

$layout = Join-Path ([System.IO.Path]::GetTempPath()) 'themia-try'
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::ExtractToDirectory((Resolve-Path -LiteralPath $Package).Path, $layout)
$manifest = Join-Path $layout 'AppxManifest.xml'
Add-AppxPackage -Register $manifest
[xml] $xml = Get-Content -LiteralPath $manifest -Raw
$installed = Get-AppxPackage -Name $xml.Package.Identity.Name
$app = @($xml.Package.Applications.Application)[0].Id
Start-Process explorer.exe "shell:AppsFolder\$($installed.PackageFamilyName)!$app"

# As long as a first start on a slow machine takes: what is looked for is that it stays, not when it is ready.
Start-Sleep -Seconds 60
$running = @(Get-Process Themia -ErrorAction SilentlyContinue)

Add-Type -AssemblyName System.Windows.Forms, System.Drawing
$screen = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
$picture = New-Object System.Drawing.Bitmap $screen.Width, $screen.Height
$graphics = [System.Drawing.Graphics]::FromImage($picture)
$graphics.CopyFromScreen($screen.Location, [System.Drawing.Point]::Empty, $screen.Size)
$picture.Save((Join-Path $Out 'desktop.png'))
$graphics.Dispose(); $picture.Dispose()

$logs = @("$env:LOCALAPPDATA\Packages\$($installed.PackageFamilyName)", "$env:APPDATA\Themia 2", "$env:LOCALAPPDATA\Themia 2") |
    Where-Object { Test-Path $_ } | ForEach-Object { Get-ChildItem $_ -Recurse -File -Filter '*.log*' }
$n = 0
foreach ($log in $logs) { Copy-Item -LiteralPath $log.FullName (Join-Path $Out ("themia-{0}.log" -f $n++)) }
$running | Stop-Process -Force

if ($running.Count -eq 0) { throw 'Themia is not running a minute after its start.' }
if ($n -eq 0) { throw 'Themia left no log: it did not get as far as its own code.' }
$errors = @(Get-ChildItem $Out -Filter 'themia-*.log' | Select-String -Pattern '\b(ERROR|FATAL)\b')
$errors | ForEach-Object { Write-Host $_.Line -ForegroundColor Red }
Write-Host "Themia is up on build $($os.BuildNumber), $($errors.Count) errors in its log."
if ($errors.Count -gt 0) { exit 1 }
