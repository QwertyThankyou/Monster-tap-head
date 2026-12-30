param([string]$Editor = "")
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot)
$binary = Join-Path ([System.IO.Path]::GetTempPath()) ("GardenTests-" + [guid]::NewGuid().ToString("N") + ".exe")
try {
    if (!$Editor) {
        $version = ((Get-Content ProjectSettings/ProjectVersion.txt -First 1) -split ': ')[1]
        $Editor = Join-Path $env:ProgramFiles "Unity/Hub/Editor/$version/Editor"
    }
    node tools/check.js
    if ($LASTEXITCODE) { throw 'Config tests failed' }
    node -e "require('node:assert/strict').deepEqual(require('./src/config'),require('./Assets/Resources/GameConfig.json'))"
    if ($LASTEXITCODE) { throw 'Run node tools/export-config.js --write first' }
    $mono = Join-Path $Editor "Data/MonoBleedingEdge"
    $files = (Get-ChildItem Assets/Game/Scripts/Domain/*.cs).FullName
    & "$mono/bin/mono.exe" "$mono/lib/mono/4.5/mcs.exe" -langversion:latest -r:System.Web.Extensions -out:$binary $files tools/PrototypeTests.cs
    if ($LASTEXITCODE) { throw 'C# compile failed' }
    & "$mono/bin/mono.exe" $binary
    if ($LASTEXITCODE) { throw 'Prototype tests failed' }
}
finally {
    if (Test-Path -LiteralPath $binary) { Remove-Item -LiteralPath $binary }
    Pop-Location
}
