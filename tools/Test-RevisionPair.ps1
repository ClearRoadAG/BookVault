#requires -Version 7.3
# Run from Source with the lab SDK and populated NUGET_PACKAGES.
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$lab = (Resolve-Path .local).Path
$trial = Join-Path $lab ('r8-' + [guid]::NewGuid().ToString('N').Substring(0,10))
New-Item -ItemType Directory -Path $trial | Out-Null
$old = $env:BV_TRIAL, $env:BV_SYNTHETIC, $env:BV_STAGE
try {
    $env:BV_TRIAL = $trial
    $env:BV_SYNTHETIC = [guid]::NewGuid().ToString()
    foreach ($rev in '1153177','f9e69c6') {
        $dir = Join-Path $trial $rev
        New-Item -ItemType Directory -Path $dir | Out-Null
        git archive --format=tar --output="$dir/source.tar" $rev src tests Directory.Build.props
        tar -xf "$dir/source.tar" -C $dir
        $project = Join-Path $dir 'tests/BookVault.Desktop.Tests'
        Copy-Item -LiteralPath "$PSScriptRoot/RevisionTrial.cs.txt" -Destination "$project/RevisionTrial.cs"
        dotnet restore $project --source $env:NUGET_PACKAGES
        dotnet build $project -c Release --no-restore
    }
    foreach ($stage in 'seed','upgrade','rollback') {
        $env:BV_STAGE = $stage
        $rev = if ($stage -eq 'upgrade') { 'f9e69c6' } else { '1153177' }
        Write-Output "$stage $rev"
        dotnet test "$trial/$rev/tests/BookVault.Desktop.Tests" --no-build --no-restore -c Release --filter FullyQualifiedName~RevisionTrial
    }
} finally {
    $env:BV_TRIAL, $env:BV_SYNTHETIC, $env:BV_STAGE = $old
    if ((Split-Path $trial -Parent) -eq $lab -and (Split-Path $trial -Leaf) -match '^r8-[a-f0-9]{10}$') {
        Remove-Item -LiteralPath $trial -Recurse -Force
    }
}
