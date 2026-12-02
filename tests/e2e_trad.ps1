# Headless E2E for the traditional (ug-CN) mode: every key must emit one exact codepoint.

$ErrorActionPreference = 'Stop'
$root = 'C:\Users\Administrator\.openclaw\workspace\ug-ime'
$out  = Join-Path $root 'tests\capture_trad.txt'
Remove-Item $out -ErrorAction SilentlyContinue

Get-Process UgIME -ErrorAction SilentlyContinue | Stop-Process -Force
for ($i=0; $i -lt 20; $i++) { if (-not (Get-Process UgIME -ErrorAction SilentlyContinue)) { break }; Start-Sleep -Milliseconds 200 }

$ime = Start-Process -FilePath "$root\bin\UgIME.exe" -ArgumentList '--test','--capture',$out -PassThru
Start-Sleep -Milliseconds 1500
if ($ime.HasExited) { Write-Output "IME EXITED EARLY code=$($ime.ExitCode)"; exit 1 }

Add-Type -AssemblyName System.Windows.Forms
[System.Windows.Forms.SendKeys]::SendWait("salam")
Start-Sleep -Milliseconds 300
[System.Windows.Forms.SendKeys]::SendWait("cx")
Start-Sleep -Milliseconds 300
[System.Windows.Forms.SendKeys]::SendWait("+f")
Start-Sleep -Milliseconds 600

Get-Process UgIME -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 300

if (-not (Test-Path $out)) { Write-Output 'NO CAPTURE FILE'; exit 1 }
$lines = @(Get-Content $out -Encoding UTF8 | Where-Object { $_ -match '^[0-9A-F]{4}( [0-9A-F]{4})*$' })
Write-Output ("LINES: " + $lines.Count)
$i = 1
$lines | ForEach-Object { Write-Output ("  $i  " + $_.Trim()); $i++ }

$want = @('0633','06BE','0644','06BE','0645','063A','0634','0641')
$ok = $lines.Count -eq $want.Count
if ($ok) { for ($j = 0; $j -lt $want.Count; $j++) { if ($lines[$j].Trim() -ne $want[$j]) { $ok = $false } } }
if ($ok) { Write-Output 'TRAD E2E PASS' } else { Write-Output ("TRAD E2E FAIL want: " + ($want -join ' ')) }


