# Report whether the C++ toolchain needed for the TSF DLL is ready.
$vs = 'C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools'
$vc = Join-Path $vs 'VC\Tools\MSVC'
$sdkInc = 'C:\Program Files (x86)\Windows Kits\10\Include'

Write-Output "== UgIME TSF toolchain check =="
if (Test-Path $vc) {
    $ver = Get-ChildItem $vc -Directory | Sort-Object Name -Descending | Select-Object -First 1
    $cl = Join-Path $ver.FullName 'bin\Hostx64\x64\cl.exe'
    Write-Output ("MSVC     : " + $ver.Name + "  cl.exe=" + (Test-Path $cl))
} else { Write-Output 'MSVC     : MISSING' }

if (Test-Path $sdkInc) {
    $sdkv = Get-ChildItem $sdkInc -Directory | Sort-Object Name -Descending | Select-Object -First 1
    $msctf = Join-Path $sdkv.FullName 'um\msctf.h'
    $tsattrs = Join-Path $sdkv.FullName 'um\tsattrs.h'
    Write-Output ("WindowsSDK: " + $sdkv.Name + "  msctf.h=" + (Test-Path $msctf) + "  tsattrs.h=" + (Test-Path $tsattrs))
} else { Write-Output 'WindowsSDK: MISSING' }

$vswhere = 'C:\Program Files (x86)\Microsoft Visual Studio\Installer\vswhere.exe'
if (Test-Path $vswhere) {
    Write-Output '-- vswhere --'
    & $vswhere -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
}
