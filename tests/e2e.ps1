# Headless E2E: hook receives injected keys, converts, writes hex lines to a file.
# Nothing is typed into any real application (the hook swallows the keys).

$ErrorActionPreference = 'Stop'
$root = 'C:\Users\Administrator\.openclaw\workspace\ug-ime'
$out  = Join-Path $root 'tests\capture.txt'
Remove-Item $out -ErrorAction SilentlyContinue

Get-Process UgIME -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 400

$ime = Start-Process -FilePath "$root\bin\UgIME.exe" -ArgumentList '--test','--capture',$out -PassThru
Start-Sleep -Milliseconds 1500
if ($ime.HasExited) { Write-Output "IME EXITED EARLY code=$($ime.ExitCode)"; exit 1 }

Add-Type -AssemblyName System.Windows.Forms
[System.Windows.Forms.SendKeys]::SendWait("salam ")
Start-Sleep -Milliseconds 400
[System.Windows.Forms.SendKeys]::SendWait("kitab")
Start-Sleep -Milliseconds 300
[System.Windows.Forms.SendKeys]::SendWait("{TAB}")
Start-Sleep -Milliseconds 600

Get-Process UgIME -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 300

if (-not (Test-Path $out)) { Write-Output 'NO CAPTURE FILE'; exit 1 }
$lines = Get-Content $out -Encoding UTF8
Write-Output ("LINES: " + $lines.Count)
$lines | ForEach-Object { Write-Output ("  " + $_) }

$want1 = '0633 0627 0644 0627 0645 0020'
$want2 = '0643 0649 062A 0627 0628'
if ($lines.Count -eq 2 -and $lines[0].Trim() -eq $want1 -and $lines[1].Trim() -eq $want2) {
  Write-Output 'E2E PASS'
} else {
  Write-Output "E2E FAIL want: $want1 / $want2"
}

