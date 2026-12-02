# Uninstall UgIME (run by the Apps & Features entry, needs admin).
$ErrorActionPreference = 'SilentlyContinue'
$dir = 'C:\Program Files\UgIME'

Get-Process UgIME | Stop-Process -Force
Start-Sleep -Milliseconds 500

Remove-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name 'UgIME'
Remove-Item 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\UgIME' -Recurse
Remove-Item (Join-Path ([Environment]::GetFolderPath('Desktop')) 'UgIME 维语输入法.lnk')
Remove-Item (Join-Path ([Environment]::GetFolderPath('Programs')) 'UgIME') -Recurse

# drop the certificate we installed
$cer = Join-Path $dir 'UgIME.cer'
if (Test-Path $cer) {
    foreach ($loc in 'LocalMachine', 'CurrentUser') {
        foreach ($sn in 'Root', 'TrustedPublisher') {
            $store = New-Object System.Security.Cryptography.X509Certificates.X509Store($sn, $loc)
            $store.Open('ReadWrite')
            $c = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2($cer)
            $store.Remove($c)
            $store.Close()
        }
    }
}

# delete the folder from a detached process (this script lives inside it)
$cmd = "Start-Sleep -Seconds 2; Remove-Item '$dir' -Recurse -Force"
Start-Process powershell.exe -ArgumentList @('-NoProfile', '-WindowStyle', 'Hidden', '-Command', $cmd) -WindowStyle Hidden
