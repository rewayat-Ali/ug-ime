# Create the GitHub repo (if needed) and push the code + a vX.Y.Z tag.
#
#   $env:GH_TOKEN = 'ghp_...'          # classic PAT with 'repo' scope
#   powershell -File push-github.ps1 -Owner rewayat-Ali -Repo ug-ime -Public
#
# The token is used for one-off push URLs and is NOT written into .git/config.
param(
    [Parameter(Mandatory = $true)][string]$Owner,
    [Parameter(Mandatory = $true)][string]$Repo,
    [switch]$Public,
    [string]$Tag = 'v0.9.0',
    [string]$GitExe = 'D:\tools\mingit\cmd\git.exe'
)
$ErrorActionPreference = 'Stop'

$token = $env:GH_TOKEN
if (-not $token) { throw 'set $env:GH_TOKEN first (GitHub classic PAT, scope: repo)' }

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $root

$headers = @{
    Authorization = "token $token"
    'User-Agent'  = 'UgIME-release'
    Accept        = 'application/vnd.github+json'
}

Write-Output "== repo $Owner/$Repo =="
$exists = $false
try {
    $r = Invoke-WebRequest "https://api.github.com/repos/$Owner/$Repo" -Headers $headers -UseBasicParsing -TimeoutSec 20
    $exists = ($r.StatusCode -eq 200)
} catch {
    if ($_.Exception.Response -and $_.Exception.Response.StatusCode.value__ -ne 404) { throw }
}

if (-not $exists) {
    $desc = 'Uyghur input method for Windows'
    $body = @{ name = $Repo; private = (-not $Public); description = $desc; has_issues = $true } | ConvertTo-Json
    try {
        Invoke-WebRequest "https://api.github.com/user/repos" -Method Post -Headers $headers `
            -Body $body -ContentType 'application/json; charset=utf-8' -UseBasicParsing -TimeoutSec 30 | Out-Null
        Write-Output '  created'
    } catch {
        $msg = ''
        try { $msg = (New-Object IO.StreamReader($_.Exception.Response.GetResponseStream())).ReadToEnd() } catch { }
        throw "create failed: $($_.Exception.Message) $msg"
    }
} else {
    Write-Output '  already exists'
}

$plain = "https://github.com/$Owner/$Repo.git"
$auth  = "https://x-access-token:$token@github.com/$Owner/$Repo.git"

Write-Output '== remote =='
& $GitExe remote remove origin 2>$null
& $GitExe remote add origin $plain
& $GitExe config user.name  $Owner
& $GitExe config user.email "$Owner@users.noreply.github.com"

Write-Output '== push main =='
& $GitExe push $auth 'HEAD:refs/heads/main' --force
if ($LASTEXITCODE -ne 0) { throw 'push failed' }

Write-Output "== tag $Tag =="
& $GitExe tag -f $Tag
& $GitExe push $auth "refs/tags/$Tag" --force
if ($LASTEXITCODE -ne 0) { throw 'tag push failed' }

Write-Output ''
Write-Output "repo    : https://github.com/$Owner/$Repo"
Write-Output "actions : https://github.com/$Owner/$Repo/actions"
Write-Output ''
Write-Output 'Next: the v* tag triggers the workflow. When it finishes, attach'
Write-Output 'dist\UgIME-Setup-<version>.exe to that release, then run release.ps1'
Write-Output 'again to regenerate version.json with the real asset URL.'
