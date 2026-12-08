param(
    [switch]$NoCopyToDownloads
)

$ErrorActionPreference = "Stop"
$projDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    throw "csc.exe not found at $csc"
}

$icoPath = Join-Path $projDir "app.ico"
if (-not (Test-Path $icoPath)) {
    & (Join-Path $projDir "generate_icon.ps1")
}

$outExe = Join-Path $projDir "MsStoreAccountSwitcher.exe"
$manifest = Join-Path $projDir "app.manifest"
$sources = @(
    (Join-Path $projDir "AssemblyInfo.cs"),
    (Join-Path $projDir "Strings.cs"),
    (Join-Path $projDir "ThemeManager.cs"),
    (Join-Path $projDir "Program.cs"),
    (Join-Path $projDir "StoreEngine.cs"),
    (Join-Path $projDir "MainForm.cs"),
    (Join-Path $projDir "ProfileEditDialog.cs"),
    (Join-Path $projDir "PasskeyGuideDialog.cs")
)

$argsList = @(
    "/nologo",
    "/target:winexe",
    "/platform:x64",
    "/optimize+",
    "/utf8output",
    "/win32manifest:$manifest",
    "/win32icon:$icoPath",
    "/out:$outExe",
    "/reference:System.dll",
    "/reference:System.Core.dll",
    "/reference:System.Drawing.dll",
    "/reference:System.Windows.Forms.dll",
    "/reference:System.Runtime.Serialization.dll"
) + $sources

& $csc @argsList
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

if (-not $NoCopyToDownloads) {
    $downloadsDir = Join-Path $env:USERPROFILE "Downloads"
    if (Test-Path $downloadsDir) {
        $downloadsExe = Join-Path $downloadsDir "MsStoreAccountSwitcher.exe"
        Copy-Item $outExe $downloadsExe -Force
        Write-Host "Copied to Downloads: $downloadsExe" -ForegroundColor Cyan
    }

    # Notify Explorer shell to refresh icon cache
    $sig = '[DllImport("shell32.dll")] public static extern void SHChangeNotify(int eventId, int flags, IntPtr item1, IntPtr item2);'
    $shell = Add-Type -MemberDefinition $sig -Name "ShellNotify" -Namespace "Win32" -PassThru
    $shell::SHChangeNotify(0x08000000, 0x0000, [IntPtr]::Zero, [IntPtr]::Zero)
}

Write-Host "Build succeeded: $outExe" -ForegroundColor Green
Get-Item $outExe | Select-Object FullName, Length, LastWriteTime
