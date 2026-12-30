#requires -Version 7.3
# Compile only. Run from Source with the lab SDK on PATH.
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$lab = New-Item -ItemType Directory ".local/qualification-$([guid]::NewGuid())"
$installer = New-Object -ComObject WindowsInstaller.Installer
function Read-Table($db, $name) {
    $view = $db.OpenView("SELECT * FROM " + $name)
    $null = $view.Execute()
    try {
        while ($row = $view.Fetch()) {
            ,@(1..(@{Property=2;InstallExecuteSequence=3;LaunchCondition=2;Component=6;File=8;Directory=3;Upgrade=7}[$name]) | ForEach-Object { $row.StringData([int]$_) })
        }
    } finally { $null = $view.Close() }
}
function Require-Check($ok, $label) { if (!$ok) { throw $label } }
git archive -o "$lab/app.tar" HEAD src Directory.Build.props
tar -xf "$lab/app.tar" -C $lab
dotnet restore "$lab/src/BookVault.Desktop" -r win-x64 -p:SelfContained=true --source $env:NUGET_PACKAGES
$previous = $null
foreach ($version in '0.8.1','0.8.2') {
    $stage = "$lab/$version"
    dotnet publish "$lab/src/BookVault.Desktop" -r win-x64 --self-contained -p:DebugType=None -c Release --no-restore -p:Version=$version -p:BaseOutputPath=bin/Package69/ -o $stage
    $product = [guid]::NewGuid()
    $path = "$lab/BookVault-$version.msi"
    $oldRoll = $env:DOTNET_ROLL_FORWARD
    try {
        $env:DOTNET_ROLL_FORWARD = 'Major'
        ../Validation/Lab/wix/wix build packaging/BookVault.wxs -arch x64 -d V=$version -d Publisher=UNVERIFIED-LAB -d Product=$product -d Stage=$stage -o $path
        ../Validation/Lab/wix/wix msi decompile $path -x "$lab/x$version" -o "$lab/$version.wxs"
    } finally { $env:DOTNET_ROLL_FORWARD = $oldRoll }
    $db = $installer.OpenDatabase($path,0)
    $props = @{}
    foreach ($r in Read-Table $db Property) { $props[$r[0]] = $r[1] }
    Require-Check ($props.ProductVersion -eq $version -and [guid]$props.ProductCode -eq $product -and $props.ALLUSERS -eq '1' -and $props.Manufacturer -eq 'UNVERIFIED-LAB') 'Product'
    Require-Check ($props.UpgradeCode -eq '{D618BC4D-C658-4396-81B3-B3E3074181BE}') 'Family'
    $seq = @{}
    foreach ($r in Read-Table $db InstallExecuteSequence) { $seq[$r[0]] = [int]$r[2] }
    Require-Check ($seq.InstallExecute -lt $seq.RemoveExistingProducts -and $seq.RemoveExistingProducts -lt $seq.InstallFinalize) 'Sequence'
    $rules = (Read-Table $db LaunchCondition | ForEach-Object { $_[0] }) -join '|'
    Require-Check ($rules.Contains('RollbackDisabled') -and $rules.Contains('BV_EQUAL') -and $rules.Contains('WIX_DOWNGRADE_DETECTED')) 'Launch conditions'
    $dirs = @{}
    foreach ($r in Read-Table $db Directory) { $dirs[$r[0]] = $r }
    Require-Check ($dirs.INSTALLFOLDER[1] -eq 'ProgramFiles64Folder' -and ($dirs.INSTALLFOLDER[2] -split '\|')[-1] -eq 'BookVault') 'Destination'
    $upgrades = @(Read-Table $db Upgrade)
    Require-Check ($upgrades.Count -eq 3 -and @($upgrades | Where-Object { $_[6] -eq 'BV_EQUAL' -and $_[1] -eq $version -and $_[2] -eq $version -and $_[4] -eq '770' }).Count -eq 1) 'Same version detection'
    $map = @{}
    foreach ($r in Read-Table $db Component) {
        Require-Check ($r[5] -and ([int]$r[3] -band 256) -and $r[1]) 'Component'
        $map[$r[0]] = "$($r[1])/$($r[2])/$($r[5])"
    }
    $files = @(Read-Table $db File)
    Require-Check ($files.Count -eq $map.Count -and $files.Count -eq 442 -and $files.Count -eq @(Get-ChildItem $stage -Recurse -File).Count) 'File count'
    foreach ($r in $files) {
        $name = ($r[2] -split '\|')[-1]
        $dir = ($map[$r[1]] -split '/')[1]
        $source = "$stage/$name"
        if ($dir -ne 'INSTALLFOLDER') {
            Require-Check ($dirs[$dir][1] -eq 'INSTALLFOLDER') 'Unexpected path'
            $source = "$stage/$(($dirs[$dir][2] -split '\|')[-1])/$name"
        }
        $extracted = "$lab/x$version/File/$($r[0])"
        Require-Check ((Get-FileHash -LiteralPath $source).Hash -eq (Get-FileHash -LiteralPath $extracted).Hash) "Payload mismatch $name"
        Require-Check ($map[$r[1]].EndsWith('/'+$r[0]) -and $name -match '\.(dll|exe|deps.json|runtimeconfig.json)$') 'Key path'
        if ($name -match '^BookVault.*\.(exe|dll)$') { Require-Check ($r[4] -eq "$version.0") "File version $name $($r[4])" }
    }
    $package = $db.SummaryInformation(0).Property(9)
    if ($previous) {
        Require-Check ($previous.Package -ne $package -and $previous.Product -ne $product) 'Reused identity'
        foreach ($id in $map.Keys) { Require-Check ($map[$id] -eq $previous.Map[$id]) "Component drift $id" }
    }
    $previous = @{ Package=$package; Product=$product; Map=$map }
    "$version Product $product Package $package Components $($map.Count) SHA256 $((Get-FileHash $path).Hash) $((Get-AuthenticodeSignature $path).Status)"
}
"Passed static comparison in $lab"
