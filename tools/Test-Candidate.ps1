#requires -Version 7.2
# Read-only Windows staging checks. Never run the candidate or touch a live profile.
[CmdletBinding(DefaultParameterSetName='Inspect')]
param(
    [Parameter(Mandatory)][string]$Folder,
    [Parameter(Mandatory,ParameterSetName='Verify')][ValidatePattern('^[a-fA-F0-9]{64}$')][string]$ExpectedDigest,
    [Parameter(Mandatory,ParameterSetName='Verify')][ValidatePattern('^[a-fA-F0-9]{40}$')][string]$PublisherThumbprint,
    [Parameter(Mandatory,ParameterSetName='Verify')][ValidateRange(1,[long]::MaxValue)][long]$RequiredFreeBytes
)
$ErrorActionPreference = 'Stop'
$root = (Get-Item -Force -LiteralPath $Folder).FullName
if (!$IsWindows -or $root.StartsWith('\') -or ([IO.DirectoryInfo]$root).Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)) {
    throw 'Use a local Windows staging directory.'
}
$entries = @(Get-ChildItem -LiteralPath $root -Recurse -Force)
if ($entries.Where({ $_.Attributes.HasFlag([IO.FileAttributes]::ReparsePoint) }).Count) {
    throw 'Links in staging are unsupported.'
}
$files = @($entries.Where({ !$_.PSIsContainer }))
[string[]]$rows = foreach ($file in $files) {
    $hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
    $hash + ' ' + [IO.Path]::GetRelativePath($root, $file.FullName)
}
[Array]::Sort($rows, [StringComparer]::Ordinal)
$digest = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData(
    [Text.Encoding]::UTF8.GetBytes(($rows -join [char]10))))
if ($ExpectedDigest -and $digest -ne $ExpectedDigest) { throw 'Payload mismatch.' }
$exe = Join-Path $root 'BookVault.Desktop.exe'
$reader = [IO.BinaryReader]::new([IO.File]::OpenRead($exe))
try {
    if ($reader.ReadUInt16() -ne 0x5A4D) { throw 'Invalid executable.' }
    $reader.BaseStream.Position = 60
    $reader.BaseStream.Position = $reader.ReadUInt32()
    if ($reader.ReadUInt32() -ne 0x4550) { throw 'Invalid PE header.' }
    $arch = switch ($reader.ReadUInt16()) {
        0x8664 { 'X64' }
        0xAA64 { 'Arm64' }
        0x014C { 'X86' }
        default { throw 'Unknown architecture.' }
    }
} finally { $reader.Dispose() }
$signature = Get-AuthenticodeSignature -LiteralPath $exe
$free = [IO.DriveInfo]::new([IO.Path]::GetPathRoot($root)).AvailableFreeSpace
$native = [Runtime.InteropServices.RuntimeInformation]::OSArchitecture.ToString()
[pscustomobject]@{
    Files = $files.Count
    Bytes = ($files | Measure-Object Length -Sum).Sum
    Digest = $digest
    Architecture = $arch
    WindowsArchitecture = $native
    Signature = $signature.Status
    StagingFreeBytes = $free
}
if ($PSCmdlet.ParameterSetName -eq 'Verify') {
    if ($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Thumbprint -ne $PublisherThumbprint) {
        throw 'Publisher verification failed.'
    }
    if ($arch -ne $native) { throw 'Native architecture mismatch.' }
    if ($free -lt $RequiredFreeBytes) { throw 'Insufficient staging space.' }
}
