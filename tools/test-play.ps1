param(
    [Parameter(Mandatory=$true)][string]$TestProject,
    [string]$Editor = "$env:ProgramFiles\Unity\Hub\Editor\6000.3.12f1\Editor\Unity.exe",
    [switch]$SyncSources
)
$ErrorActionPreference='Stop'
Push-Location (Split-Path $PSScriptRoot)
try {
    $project=(Resolve-Path -LiteralPath $TestProject).Path
    if ($project -eq $PWD.Path -or !(Test-Path "$project/Assets/Game/Editor/GardenChecks.cs") -or
        !(Test-Path "$project/Library") -or (Test-Path "$project/Temp/UnityLockfile")) {
        throw 'Use a separate, imported and closed Garden test project.'
    }
    if ($SyncSources) {
        foreach ($dir in 'Assets/Game/Scripts','Assets/Game/Resources','Assets/Resources') {
            robocopy $dir "$project/$dir" *.cs *.cs.meta *.png *.png.meta *.ttf *.ttf.meta *.txt GameConfig.json /S /R:1 /W:1 /NFL /NDL /NJH /NJS /NP
            if ($LASTEXITCODE -ge 8) { throw 'Source sync failed' }
        }
    }
    foreach ($dir in 'Assets/Game','Assets/Resources','Assets/Scenes') {
        git -c core.autocrlf=false diff --no-index --name-only -- $dir "$project/$dir"
        if ($LASTEXITCODE) { throw "Differences in $dir; check the test project before running Unity." }
    }
    $log=Join-Path $env:TEMP "Garden-Play-$PID.log"
    Write-Host $log
    $p=Start-Process $Editor -ArgumentList "-batchmode -projectPath `"$project`" -executeMethod GardenChecks.Play -logFile `"$log`"" -PassThru -Wait
    if ($p.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -Pattern 'GARDEN PLAY PASS' -Quiet)) {
        throw "Play Mode failed: $log"
    }
    Write-Host 'GARDEN PLAY PASS'
}
finally { Pop-Location }
