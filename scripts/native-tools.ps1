<#
.SYNOPSIS
    What is the processor's own about a build: the tools its link needs, and whether a package's files are its. Dot-sourced by
    publish.ps1 and package.ps1.
#>

<#
.SYNOPSIS
    The Native AOT link finds what it cannot find on its own, or this says what is missing.

.DESCRIPTION
    The ILCompiler shells out to vswhere.exe to find the MSVC linker and the C++ runtime of the processor it builds for. Without
    vswhere on PATH, or without that processor's build tools, the link fails minutes into the build with a line that names
    neither ('vswhere.exe' is not recognized ... exited with code 123; Platform linker not found). Asked here first.
#>

function Use-NativeTools([string[]] $architectures) {
    $vswhereDir = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer'
    $vswhere = Join-Path $vswhereDir 'vswhere.exe'
    if (-not (Test-Path $vswhere)) {
        throw "vswhere.exe not found under '$vswhereDir'. Visual Studio Build Tools with the C++ workload are required for Native AOT."
    }
    if ($env:PATH -notlike "*$vswhereDir*") { $env:PATH = "$vswhereDir;$env:PATH" }

    if ($architectures -contains 'arm64') {
        # As the ILCompiler asks (findvcvarsall.bat).
        $component = 'Microsoft.VisualStudio.Component.VC.Tools.ARM64'
        if (-not (& $vswhere -latest -prerelease -products * -requires $component -property installationPath)) {
            $installed = & $vswhere -latest -prerelease -products * -property installationPath
            throw ("The C++ build tools for ARM64 are missing ($component). In an elevated PowerShell: " +
                "& '$vswhereDir\setup.exe' modify --installPath '$installed' --add $component --passive --norestart")
        }
    }
}

# [S-25046] The .exe, .dll and .winmd of a package that are of another processor, each with its machine type. An ARM64 process loads
# ARM64 files alone (ARM64X says ARM64 in its header); a file without native code (a .winmd, a .mui's texts) is
# anyone's.
function Get-ForeignBinaries([string] $path, [string] $arch) {
    $wanted = @{ x64 = 0x8664; arm64 = 0xAA64 }[$arch]
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $package = [System.IO.Compression.ZipFile]::OpenRead($path)
    try {
        foreach ($entry in $package.Entries) {
            $head = New-Object byte[] 4096
            $stream = $entry.Open()
            try {
                $length = 0
                while ($length -lt $head.Length -and ($read = $stream.Read($head, $length, $head.Length - $length)) -gt 0) { $length += $read }
            } finally {
                $stream.Dispose()
            }
            if ($length -lt 64 -or $head[0] -ne 0x4D -or $head[1] -ne 0x5A) { continue } # MZ
            $pe = [BitConverter]::ToInt32($head, 0x3C)
            if ($pe -lt 0 -or $pe + 248 -gt $length -or [BitConverter]::ToUInt32($head, $pe) -ne 0x4550) { continue } # PE
            $machine = [BitConverter]::ToUInt16($head, $pe + 4)
            $ilOnly = $machine -eq 0x14C -and [BitConverter]::ToUInt16($head, $pe + 24) -eq 0x10B -and [BitConverter]::ToUInt32($head, $pe + 24 + 208) -ne 0
            $codeless = [BitConverter]::ToUInt32($head, $pe + 28) -eq 0
            # The Windows App SDK's own companion for an x64 process on an ARM PC.
            $companion = $arch -eq 'x64' -and $machine -eq 0xAA64 -and $entry.Name -like '*_ec.dll'
            if ($machine -ne $wanted -and -not ($ilOnly -or $codeless -or $companion)) { '{0} (0x{1:X4})' -f $entry.FullName, $machine }
        }
    } finally {
        $package.Dispose()
    }
}
