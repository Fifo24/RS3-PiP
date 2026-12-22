# Run in PowerShell 7 from the source directory after building and testing.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^[0-9a-fA-F]{40}$')][string]$Thumbprint,
    [string]$TimestampUrl = 'http://timestamp.digicert.com'
)
$ErrorActionPreference = 'Stop'
$source = Join-Path $PSScriptRoot 'dist/RS3PiP.exe'
if (!(Test-Path -LiteralPath $source)) { throw 'Build with Build.cmd first.' }
$cert = Get-Item "Cert:\CurrentUser\My\$Thumbprint"
if (!$cert.HasPrivateKey -or $cert.NotAfter -lt (Get-Date) -or $cert.NotBefore -gt (Get-Date)) {
    throw 'Check certificate validity and sign in to your signing provider.'
}
$tool = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\signtool.exe" -File |
    Sort-Object { [version]$_.Directory.Parent.Name } -Descending | Select-Object -First 1
if (!$tool) { throw 'Install Windows SDK Signing Tools for Desktop Apps.' }
$folder = Join-Path $PSScriptRoot 'release'
if (Test-Path -LiteralPath $folder) { throw 'Move the previous release directory before signing again.' }
Write-Host "Signing with $($cert.Subject)"
$stage = Join-Path $PSScriptRoot ('.signing-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $stage | Out-Null
try {
    $exe = Join-Path $stage 'RS3PiP.exe'
    Copy-Item -LiteralPath $source -Destination $exe
    & $tool.FullName sign /v /s My /sha1 $Thumbprint /fd SHA256 /tr $TimestampUrl /td SHA256 /d 'RS3 PiP' $exe
    if ($LASTEXITCODE -ne 0) { throw 'Signing or timestamping failed.' }
    & $tool.FullName verify /pa /all /v /tw $exe
    if ($LASTEXITCODE -ne 0) { throw 'Signature verification failed.' }
    $sig = Get-AuthenticodeSignature -FilePath $exe
    if ($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Thumbprint -ne $Thumbprint -or !$sig.TimeStamperCertificate) {
        throw 'Unexpected signer, invalid signature or missing timestamp.'
    }
    $hash = (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash
    Set-Content -LiteralPath (Join-Path $stage 'SHA256.txt') -Encoding ascii -Value "$hash  RS3PiP.exe"
    [IO.Directory]::Move($stage,$folder)
    Write-Host "Verified signed files in $folder"
} finally {
    if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
}
