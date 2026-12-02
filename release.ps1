# Cut a release: build everything, write version.json, optionally tag + push.
#
#   powershell -File release.ps1 -Version 0.9.1
#   powershell -File release.ps1 -Version 0.9.1 -Push
#
# -Push needs a configured remote and credentials (see README).
param(
    [Parameter(Mandatory = $true)][string]$Version,
    [string]$Notes = "",
    [switch]$Push,
    [string]$GitExe = 'D:\tools\mingit\cmd\git.exe'
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $root

Write-Output "== $Version =="

# 1. bump the version in the three places that matter
$upd = Join-Path $root 'src\UpdateService.cs'
$t = [IO.File]::ReadAllText($upd)
$t = [regex]::Replace($t, 'public static string CurrentVersion = "[^"]+";',
                      "public static string CurrentVersion = `"$Version`";")
[IO.File]::WriteAllText($upd, $t, (New-Object Text.UTF8Encoding($true)))

$bs = Join-Path $root 'installer\build-setup.ps1'
$t = [IO.File]::ReadAllText($bs)
$t = [regex]::Replace($t, "\`$ver  = '[^']+'", "`$ver  = '$Version'")
[IO.File]::WriteAllText($bs, $t, (New-Object Text.UTF8Encoding($true)))

$su = Join-Path $root 'installer\Setup.cs'
$t = [IO.File]::ReadAllText($su)
$t = [regex]::Replace($t, 'uk\.SetValue\("DisplayVersion", "[^"]+"\);',
                      "uk.SetValue(`"DisplayVersion`", `"$Version`");")
[IO.File]::WriteAllText($su, $t, (New-Object Text.UTF8Encoding($true)))

# 2. build
Write-Output '-- build (dev)'
& cmd /c build.bat | Select-Object -Last 1
if ($LASTEXITCODE -ne 0) { throw 'build failed' }

Write-Output '-- build (uiAccess + sign)'
& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'tools\build-uia.ps1') | Select-Object -Last 2
if ($LASTEXITCODE -ne 0) { throw 'uia build failed' }

Copy-Item 'C:\Program Files\UgIME\UgIME.exe' (Join-Path $root 'dist\pkg\UgIME.exe') -Force

Write-Output '-- build (installer)'
& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'installer\build-setup.ps1') | Select-Object -Last 2
if ($LASTEXITCODE -ne 0) { throw 'installer build failed' }

# 3. manifest
$exe = Join-Path $root "dist\UgIME-Setup-$Version.exe"
if (-not (Test-Path $exe)) { throw "missing $exe" }
$size = (Get-Item $exe).Length
$hash = (Get-FileHash $exe -Algorithm SHA256).Hash.ToLower()

$repo = ''
if (Test-Path (Join-Path $root '.git')) {
    $repo = (& $GitExe config --get remote.origin.url) 2>$null
}
$slug = ''
if ($repo -match 'github\.com[:/](.+?)(\.git)?$') { $slug = $Matches[1] }
if ($slug) {
    $url = "https://github.com/$slug/releases/download/v$Version/UgIME-Setup-$Version.exe"
} else {
    $url = "https://example.invalid/UgIME-Setup-$Version.exe"
}

$manifest = [ordered]@{
    version = $Version
    url     = $url
    sha256  = $hash
    size    = $size
    notes   = $Notes
    force   = $false
}
$json = $manifest | ConvertTo-Json
[IO.File]::WriteAllText((Join-Path $root 'version.json'), $json, (New-Object Text.UTF8Encoding($false)))

Write-Output "installer : $exe  ($([Math]::Round($size/1KB,1)) KB)"
Write-Output "sha256    : $hash"
Write-Output "manifest  : $root\version.json"
if (-not $slug) { Write-Output 'remote    : (no github remote yet - url is a placeholder)' }

if ($Push) {
    if (-not $slug) { throw 'no github remote configured' }
    & $GitExe add -A
    & $GitExe commit -m "release v$Version"
    & $GitExe tag "v$Version"
    & $GitExe push origin HEAD
    & $GitExe push origin "v$Version"
    Write-Output 'pushed. now upload dist\UgIME-Setup-'"$Version"'.exe to the v'"$Version"' release on GitHub.'
}
