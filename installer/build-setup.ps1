# Build dist\UgIME-Setup-x.y.z.exe  (single file, requires admin, no external deps)
$ErrorActionPreference = 'Stop'
$proj = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$ver  = '0.8.0'
$stage = Join-Path $proj 'dist\_stage'
$zip  = Join-Path $proj 'dist\_payload.zip'
$out  = Join-Path $proj "dist\UgIME-Setup-$ver.exe"
$csc  = "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

Write-Output '[1/5] staging payload'
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory -Force -Path $stage, (Join-Path $stage 'data') | Out-Null
Copy-Item (Join-Path $proj 'dist\pkg\UgIME.exe') $stage -Force
Copy-Item (Join-Path $proj 'dist\pkg\UgIME.cer') $stage -Force
Copy-Item (Join-Path $proj 'bin\data\lexicon.txt') (Join-Path $stage 'data') -Force
Copy-Item (Join-Path $proj 'installer\uninstall.ps1') $stage -Force
Set-Content -Path (Join-Path $stage 'version.txt') -Value $ver -Encoding ASCII

Write-Output '[2/5] zipping'
if (Test-Path $zip) { Remove-Item $zip -Force }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($stage, $zip, [IO.Compression.CompressionLevel]::Optimal, $false)
Write-Output ("  payload: " + (Get-Item $zip).Length + " bytes")

Write-Output '[3/5] compiling setup'
$cs    = Join-Path $proj 'installer\Setup.cs'
$mf    = Join-Path $proj 'installer\setup-admin.manifest'
& $csc /nologo /target:winexe /platform:anycpu "/win32manifest:$mf" `
    "/resource:$zip,payload.zip" "/out:$out" `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll `
    /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll $cs
if ($LASTEXITCODE -ne 0) { throw 'setup compile failed' }

Write-Output '[4/5] cleanup'
Remove-Item $zip -Force -ErrorAction SilentlyContinue
Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue

Write-Output '[5/5] done'
$f = Get-Item $out
Write-Output ("  " + $f.FullName + "  " + [Math]::Round($f.Length/1KB,1) + " KB")
