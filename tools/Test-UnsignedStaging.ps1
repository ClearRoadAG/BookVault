#requires -Version 7.2
param([Parameter(Mandatory)][string]$UnsignedFolder)
$ErrorActionPreference = 'Stop'
$check = Join-Path $PSScriptRoot 'Test-Candidate.ps1'
$inventory = & $check -Folder $UnsignedFolder
if ($inventory.Signature -ne 'NotSigned') { throw 'Use the unsigned lab publish.' }
$settings = @{
    ExpectedDigest = $inventory.Digest
    PublisherThumbprint = ('0' * 40)
    RequiredFreeBytes = 1
}
function Assert-CandidateRejected([string]$Path, [string]$Reason) {
    try { & $check -Folder $Path @settings | Out-Null }
    catch {
        if ($_.Exception.Message -ne $Reason) { throw }
        "Passed rejection - $Reason"
        return
    }
    throw 'Unexpected verification success.'
}
Assert-CandidateRejected $UnsignedFolder 'Publisher verification failed.'
$stage = Join-Path ([IO.Path]::GetTempPath()) ('BookVault-' + [guid]::NewGuid())
Copy-Item -LiteralPath $UnsignedFolder -Destination $stage -Recurse
try {
    if ((& $check -Folder $stage).Digest -ne $inventory.Digest) { throw 'Copy mismatch.' }
    'Passed identical staging copy'
    Add-Content -LiteralPath (Join-Path $stage 'BookVault.Desktop.runtimeconfig.json') -Value ' '
    Assert-CandidateRejected $stage 'Payload mismatch.'
} finally {
    if ((Split-Path $stage -Parent) -eq [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetTempPath()) -and
        (Split-Path $stage -Leaf) -match '^BookVault-[0-9a-f-]{36}$') {
        Remove-Item -LiteralPath $stage -Recurse -Force
    }
}
