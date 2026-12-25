#Requires -Version 5.1
[CmdletBinding()]
param(
    [ValidatePattern('^10\.0\.\d+$')]
    [string]$RuntimeVersion = '10.0.16'
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem

$temp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$name = 'PhoneBridge-' + [guid]::NewGuid().ToString('N')
$stage = Join-Path $temp $name
if ($stage.StartsWith("$PSScriptRoot\", [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Set TEMP to a directory outside the source checkout.'
}
$artifacts = Join-Path $stage 'artifacts'
$app = Join-Path $stage 'app'
$archive = Join-Path $stage 'PhoneBridge-win-x64.zip'
$dist = Join-Path $PSScriptRoot 'dist'
$project = Join-Path $PSScriptRoot 'PhoneBridge.csproj'

# Publish to an empty directory. An installed copy may already have a pairing key.
New-Item -Path $stage -ItemType Directory | Out-Null
try {
    dotnet publish $project -c Release -r win-x64 --self-contained true `
        --artifacts-path $artifacts --output $app `
        "-p:RuntimeFrameworkVersion=$RuntimeVersion" -p:PublishTrimmed=false `
        -p:DebugType=None -p:DebugSymbols=false
    if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed' }

    foreach ($file in Get-ChildItem -LiteralPath $app -Recurse -File -Force) {
        $relative = $file.FullName.Substring($app.Length + 1)
        if ($relative -notmatch '^(PhoneBridge\.(deps|runtimeconfig)\.json|(PhoneBridge|createdump)\.exe|[^\\]+\.dll|[a-z]{2,3}(-[a-z]+)?\\[^\\]+\.resources\.dll)$') {
            throw "Unexpected publish output: $relative"
        }
    }
    foreach ($file in 'PhoneBridge.exe','PhoneBridge.dll','hostfxr.dll','coreclr.dll','System.Windows.Forms.dll','Microsoft.AspNetCore.dll') {
        if (-not (Test-Path -LiteralPath (Join-Path $app $file) -PathType Leaf)) {
            throw "Missing application or runtime file: $file"
        }
    }

    # Include notices from the exact runtime packs resolved by NuGet.
    $assets = Get-ChildItem -LiteralPath $artifacts -Recurse -Filter project.assets.json |
        Select-Object -First 1
    $metadata = Get-Content -LiteralPath $assets.FullName -Raw -Encoding UTF8 | ConvertFrom-Json
    $roots = $metadata.packageFolders.PSObject.Properties.Name
    $config = Get-Content -LiteralPath (Join-Path $app 'PhoneBridge.runtimeconfig.json') -Raw | ConvertFrom-Json
    foreach ($framework in $config.runtimeOptions.includedFrameworks) {
        $package = $framework.name.ToLowerInvariant() + '.runtime.win-x64'
        $pack = $roots | ForEach-Object { Join-Path $_ "$package\$($framework.version)" } |
            Where-Object { Test-Path -LiteralPath $_ -PathType Container } | Select-Object -First 1
        if (-not $pack) { throw "Missing runtime notices for $package $($framework.version)" }
        $notices = Join-Path $app "licenses\$($framework.name)"
        New-Item -Path $notices -ItemType Directory -Force | Out-Null
        Get-ChildItem -LiteralPath $pack -File |
            Where-Object { $_.Name -match '^(LICENSE(\.txt)?|THIRD-PARTY-NOTICES\.txt)$' } |
            Copy-Item -Destination $notices
    }

    foreach ($file in 'LICENSE', 'README.md','README.ko.md','Enable-Firewall.ps1') {
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot $file) -Destination $app
    }
    $docs = New-Item -Path (Join-Path $app 'docs') -ItemType Directory
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'docs\phone-bridge-demo.gif') -Destination $docs.FullName
    [IO.Compression.ZipFile]::CreateFromDirectory($app, $archive)
    New-Item -Path $dist -ItemType Directory -Force | Out-Null
    Copy-Item -LiteralPath $archive -Destination $dist -Force
    Get-FileHash -LiteralPath (Join-Path $dist 'PhoneBridge-win-x64.zip') -Algorithm SHA256
}
finally {
    $resolved = (Resolve-Path -LiteralPath $stage).ProviderPath
    if ($resolved -eq (Join-Path $temp $name) -and $name -match '^PhoneBridge-[0-9a-f]{32}$') {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
