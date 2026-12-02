# Build the TSF DLL for x64 and x86.
# Usage: powershell -File tsf\build.ps1 [-Arch x64|x86|both]
param([string]$Arch = 'both')
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$proj = Split-Path -Parent $root          # ug-ime\
$src  = Join-Path $root 'src'
$out  = Join-Path $proj 'bin\tsf'
$vs   = 'C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools'

function Import-VcEnv([string]$bits) {
    $vcvars = Join-Path $vs ("VC\Auxiliary\Build\vcvars" + $bits + ".bat")
    if (-not (Test-Path $vcvars)) { throw "vcvars missing: $vcvars" }
    $lines = & cmd.exe /c "`"$vcvars`" >nul 2>&1 && set"
    foreach ($l in $lines) {
        if ($l -match '^([^=]+)=(.*)$') {
            $k = $Matches[1]; $v = $Matches[2]
            if ($k -match '^(PATH|INCLUDE|LIB|LIBPATH|VSCMD_\w+|WindowsSdkDir|WindowsSDKVersion|VCToolsInstallDir|UCRTVersion|UniversalCRTSdkDir)$') {
                Set-Item -Path "env:$k" -Value $v
            }
        }
    }
}

$targets = @{ x64 = @{ vcvars = '64'; flag = '/machine:x64' }; x86 = @{ vcvars = '32'; flag = '/machine:x86' } }
if ($Arch -eq 'both') { $list = @('x64','x86') } else { $list = @($Arch) }

New-Item -ItemType Directory -Force -Path $out | Out-Null

foreach ($a in $list) {
    Write-Output "== building $a =="
    Import-VcEnv $targets[$a].vcvars
    $cl = (Get-Command cl.exe -ErrorAction SilentlyContinue)
    if (-not $cl) { throw "cl.exe not on PATH after vcvars ($a)" }

    $dll = Join-Path $out ("UgIME" + ($(if ($a -eq 'x64') {'64'} else {'32'})) + ".dll")
    $def = Join-Path $src 'UgIME.def'
    $objs = @()
    foreach ($f in @('DllMain.cpp')) {
        $obj = Join-Path $out ("$a`_" + [IO.Path]::GetFileNameWithoutExtension($f) + '.obj')
        & cl.exe /nologo /c /EHsc /W4 /DUNICODE /D_UNICODE /I"$src" "/Fo$obj" (Join-Path $src $f)
        if ($LASTEXITCODE -ne 0) { throw "compile failed: $f ($a)" }
        $objs += $obj
    }
    & link.exe /nologo /DLL "/MACHINE:$a" "/OUT:$dll" "/DEF:$def" $objs ole32.lib oleaut32.lib user32.lib advapi32.lib
    if ($LASTEXITCODE -ne 0) { throw "link failed ($a)" }
    $size = (Get-Item $dll).Length
    Write-Output ("  -> $dll  ($size bytes)")
}
Write-Output 'TSF BUILD OK'
