# Build a UIAccess-signed copy of UgIME so it can type into elevated windows
# (Task Manager, UAC prompts, regedit run as admin).
# Output: C:\Program Files\UgIME\  (must live in a secure folder for uiAccess)

$ErrorActionPreference = 'Stop'
# tools\build-uia.ps1 -> repo root is the parent of tools\
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$stage = Join-Path $root 'bin\uia'
$dest = Join-Path $env:ProgramFiles 'UgIME'
$csc = "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

Write-Output '[1/6] compiling with uiAccess manifest'
New-Item -ItemType Directory -Force -Path $stage | Out-Null
$src = @(
  'UeyTranslit.cs','KeyHook.cs','TextInjector.cs','CandidateForm.cs','FontHelper.cs',
  'TraditionalMap.cs','KeymapForm.cs','ToastForm.cs','Lexicon.cs','PetForm.cs',
  'FontPickerForm.cs','Prefs.cs','Phrases.cs','PhrasesForm.cs','KeyboardForm.cs','Stats.cs','NotifyToast.cs','UpdateService.cs','Program.cs'
) | ForEach-Object { Join-Path "$root\src" $_ }

& $csc /nologo /platform:x64 /target:winexe "/win32manifest:$root\src\app-uia.manifest" `
  "/out:$stage\UgIME.exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll @src
if ($LASTEXITCODE -ne 0) { throw 'compile failed' }

Write-Output '[2/6] ensuring self-signed code-signing certificate'
$subject = 'CN=Rewayat UgIME'
$cert = Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert |
        Where-Object { $_.Subject -eq $subject } | Select-Object -First 1
if (-not $cert) {
    $cert = New-SelfSignedCertificate -Type CodeSigningCert -Subject $subject `
        -KeyUsage DigitalSignature -KeySpec Signature `
        -CertStoreLocation Cert:\CurrentUser\My `
        -NotAfter (Get-Date).AddYears(5) `
        -TextExtension @('2.5.29.37={text}1.3.6.1.5.5.7.3.3','2.5.29.19={text}')
    Write-Output "  created: $($cert.Thumbprint)"
} else {
    Write-Output "  reusing: $($cert.Thumbprint)"
}

Write-Output '[3/6] trusting the certificate (Root + TrustedPublisher)'
foreach ($store in 'Cert:\LocalMachine\Root','Cert:\LocalMachine\TrustedPublisher','Cert:\CurrentUser\Root') {
    $existing = Get-ChildItem $store -ErrorAction SilentlyContinue | Where-Object { $_.Thumbprint -eq $cert.Thumbprint }
    if (-not $existing) {
        try { Export-Certificate -Cert $cert -FilePath "$env:TEMP\ugime-cert.cer" -Force | Out-Null
              Import-Certificate -FilePath "$env:TEMP\ugime-cert.cer" -CertStoreLocation $store | Out-Null
              Write-Output "  added to $store" }
        catch { Write-Output "  FAILED for $store : $($_.Exception.Message)" }
    } else { Write-Output "  already in $store" }
}

Write-Output '[4/6] signing'
$sig = Set-AuthenticodeSignature -FilePath "$stage\UgIME.exe" -Certificate $cert `
       -TimestampServer 'http://timestamp.digicert.com' -ErrorAction SilentlyContinue
if (-not $sig -or $sig.Status -ne 'Valid') {
    $sig = Set-AuthenticodeSignature -FilePath "$stage\UgIME.exe" -Certificate $cert
}
Write-Output "  status: $($sig.Status)"
if ($sig.Status -ne 'Valid') { throw "signature invalid: $($sig.StatusMessage)" }

Write-Output '[5/6] copying to Program Files'
New-Item -ItemType Directory -Force -Path $dest | Out-Null
Get-Process UgIME -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 500
Copy-Item "$stage\UgIME.exe" "$dest\UgIME.exe" -Force
foreach ($d in 'fonts','data') {
    $s = Join-Path "$root\bin" $d
    if (Test-Path $s) { Copy-Item $s (Join-Path $dest $d) -Recurse -Force }
}

Write-Output '[6/6] verify'
$v = Get-AuthenticodeSignature "$dest\UgIME.exe"
Write-Output "  $dest\UgIME.exe  =>  $($v.Status)"
$info = (Get-Item "$dest\UgIME.exe").VersionInfo
Write-Output "  size: $((Get-Item "$dest\UgIME.exe").Length)"

# keep a copy next to the sources so the installer builder can pick it up
$pkg = Join-Path $root 'dist\pkg'
New-Item -ItemType Directory -Force -Path $pkg | Out-Null
Copy-Item "$dest\UgIME.exe" (Join-Path $pkg 'UgIME.exe') -Force
$cer = Join-Path $pkg 'UgIME.cer'
Export-Certificate -Cert $cert -FilePath $cer -Force | Out-Null
Write-Output 'DONE'
