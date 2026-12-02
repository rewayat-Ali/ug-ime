# Punctuation + phrase expansion E2E (headless, capture mode)
$ErrorActionPreference = 'Stop'
$root = 'C:\Users\Administrator\.openclaw\workspace\ug-ime'
$out  = Join-Path $root 'tests\capture_extra.txt'
$apr  = Join-Path $env:APPDATA 'UgIME'
New-Item -ItemType Directory -Force -Path $apr | Out-Null

# seed one phrase: "salam" (سالم) -> full greeting
$phr = Join-Path $apr 'phrases.tsv'
[IO.File]::WriteAllText($phr, "# test" + [Environment]::NewLine +
  ([char]0x0633) + ([char]0x0627) + ([char]0x0644) + ([char]0x0627) + ([char]0x0645) + "`t" +
  ([char]0x0633) + ([char]0x0627) + ([char]0x0644) + ([char]0x0627) + ([char]0x0645) + ([char]0x060C) + "!" + [Environment]::NewLine,
  (New-Object Text.UTF8Encoding($false)))

Remove-Item $out -ErrorAction SilentlyContinue
Get-Process UgIME -ErrorAction SilentlyContinue | Stop-Process -Force
for ($i=0; $i -lt 20; $i++) { if (-not (Get-Process UgIME -ErrorAction SilentlyContinue)) { break }; Start-Sleep -Milliseconds 200 }

$ime = Start-Process -FilePath "$root\bin\UgIME.exe" -ArgumentList '--test','--capture',$out -PassThru
Start-Sleep -Milliseconds 1500
if ($ime.HasExited) { Write-Output "IME EXITED EARLY"; exit 1 }

Add-Type -AssemblyName System.Windows.Forms
# 1) punctuation: 'a' then , ; ?   (expect 0647 060C 061B 061F)
[System.Windows.Forms.SendKeys]::SendWait('a,;?')
Start-Sleep -Milliseconds 400
# 2) phrase: type "salam" then space -> PHRASE line
[System.Windows.Forms.SendKeys]::SendWait('sflfm ')
Start-Sleep -Milliseconds 600

Get-Process UgIME -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 300

$lines = @(Get-Content $out -Encoding UTF8 | Where-Object { $_.Trim() -ne '' })
$hex = @($lines | Where-Object { $_ -match '^[0-9A-F]{4}( [0-9A-F]{4})*$' })
Write-Output ('HEX: ' + ($hex -join ' | '))
$phrLines = @($lines | Where-Object { $_ -like 'PHRASE *' })
Write-Output ('PHRASE LINES: ' + $phrLines.Count)

$want = @('06BE','060C','061B','061F')
$ok = ($hex.Count -ge 4)
if ($ok) { for ($j=0; $j -lt 4; $j++) { if ($hex[$j] -ne $want[$j]) { $ok = $false } } }
if ($ok -and $phrLines.Count -ge 1) { Write-Output 'EXTRA PASS' } else { Write-Output ('EXTRA FAIL want: ' + ($want -join ' ')) }
