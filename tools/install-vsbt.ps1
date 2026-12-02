$ErrorActionPreference = 'Continue'
$log = 'D:\tools\buildtools-install.log'
New-Item -ItemType Directory -Force -Path 'D:\tools' | Out-Null
function Log($m) { "$(Get-Date -Format 'HH:mm:ss') $m" | Out-File -FilePath $log -Append -Encoding utf8 }

Log "start"
$exe = 'D:\tools\vs_buildtools.exe'
if (-not (Test-Path $exe)) {
    try {
        Log "downloading vs_buildtools.exe"
        Invoke-WebRequest -Uri 'https://aka.ms/vs/17/release/vs_buildtools.exe' -OutFile $exe -UseBasicParsing -TimeoutSec 900
        Log ("downloaded " + (Get-Item $exe).Length)
    } catch {
        Log ("download failed: " + $_.Exception.Message)
        exit 1
    }
} else { Log "installer already present" }

$args = @(
  '--quiet','--wait','--norestart','--nocache',
  '--add','Microsoft.VisualStudio.Workload.VCTools',
  '--add','Microsoft.VisualStudio.Component.Windows11SDK.26100',
  '--includeRecommended'
)
Log "running installer"
$p = Start-Process -FilePath $exe -ArgumentList $args -PassThru -Wait
Log ("installer exit=" + $p.ExitCode)

$cl = Get-ChildItem 'C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\VC\Tools\MSVC' -Directory -ErrorAction SilentlyContinue | Select-Object -First 1
if ($cl) { Log ("msvc=" + $cl.Name) } else { Log "msvc NOT found" }
$sdk = Get-ChildItem 'C:\Program Files (x86)\Windows Kits\10\Include' -Directory -ErrorAction SilentlyContinue | Select-Object -First 1
if ($sdk) { Log ("sdk=" + $sdk.Name) } else { Log "sdk NOT found" }
Log "done"
