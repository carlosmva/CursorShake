[CmdletBinding()]
param(
    [ValidatePattern('^\d+\.\d+\.\d+\.0$')]
    [string]$Version = '2.0.0.0',
    # Microsoft Store packages for Windows on Arm should ship arm64 alongside x64.
    [ValidateSet('x64', 'arm64', 'both')]
    [string]$Architecture = 'both'
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$sdkBin = 'C:\Program Files (x86)\Windows Kits\10\bin\10.0.26100.0\x64'
$makeAppx = Join-Path $sdkBin 'makeappx.exe'
$makePri = Join-Path $sdkBin 'makepri.exe'
$templateRoot = Join-Path $repoRoot 'package\msix'
$outputRoot = Join-Path $repoRoot 'dist\msix'
$project = Join-Path $repoRoot 'CursorShake\CursorShake.App.csproj'

foreach ($tool in @($makeAppx, $makePri)) {
    if (-not (Test-Path -LiteralPath $tool)) {
        throw "Windows SDK packaging tool not found: $tool"
    }
}

$architectures = switch ($Architecture) {
    'x64' { @('x64') }
    'arm64' { @('arm64') }
    'both' { @('x64', 'arm64') }
}

New-Item -ItemType Directory -Force -Path $outputRoot | Out-Null
$packagePaths = @()

foreach ($arch in $architectures) {
    $stagingRoot = Join-Path $outputRoot "staging-$arch"
    $packagePath = Join-Path $outputRoot "CursorShake_${Version}_$arch.msix"
    Remove-Item -LiteralPath $stagingRoot, $packagePath -Recurse -Force -ErrorAction SilentlyContinue

    # Self-contained: the Store package carries the .NET runtime, so no runtime prerequisite.
    dotnet publish $project -c Release -r "win-$arch" --self-contained true -o $stagingRoot
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed for win-$arch with exit code $LASTEXITCODE" }

    Copy-Item -LiteralPath (Join-Path $templateRoot 'Assets') -Destination $stagingRoot -Recurse
    $manifest = (Get-Content -LiteralPath (Join-Path $templateRoot 'AppxManifest.xml') -Raw).Replace('__VERSION__', $Version).Replace('__ARCHITECTURE__', $arch)
    Set-Content -LiteralPath (Join-Path $stagingRoot 'AppxManifest.xml') -Value $manifest -Encoding utf8

    Push-Location $stagingRoot
    try {
        & $makePri createconfig /cf priconfig.xml /dq en-US
        if ($LASTEXITCODE -ne 0) { throw "makepri createconfig failed with exit code $LASTEXITCODE" }
        & $makePri new /pr . /cf priconfig.xml /mn AppxManifest.xml /of resources.pri /o
        if ($LASTEXITCODE -ne 0) { throw "makepri new failed with exit code $LASTEXITCODE" }
        Remove-Item -LiteralPath priconfig.xml -Force
        & $makeAppx pack /d . /p $packagePath /o
        if ($LASTEXITCODE -ne 0) { throw "makeappx pack failed with exit code $LASTEXITCODE" }
    }
    finally {
        Pop-Location
    }

    $packagePaths += $packagePath
    Write-Host "Created Store-ready package: $packagePath"
}

if ($packagePaths.Count -gt 1) {
    $bundleStaging = Join-Path $outputRoot 'bundle-staging'
    $bundlePath = Join-Path $outputRoot "CursorShake_$Version.msixbundle"
    Remove-Item -LiteralPath $bundleStaging, $bundlePath -Recurse -Force -ErrorAction SilentlyContinue
    New-Item -ItemType Directory -Force -Path $bundleStaging | Out-Null
    foreach ($packagePath in $packagePaths) {
        Copy-Item -LiteralPath $packagePath -Destination $bundleStaging
    }
    & $makeAppx bundle /d $bundleStaging /p $bundlePath /o
    if ($LASTEXITCODE -ne 0) { throw "makeappx bundle failed with exit code $LASTEXITCODE" }
    Write-Host "Created Store-ready bundle: $bundlePath"
    Write-Host 'Upload the .msixbundle to the CursorShake submission in Partner Center. The Microsoft Store signs it after certification.'
}
else {
    Write-Host 'Upload the MSIX package to the CursorShake submission in Partner Center. The Microsoft Store signs it after certification.'
}
