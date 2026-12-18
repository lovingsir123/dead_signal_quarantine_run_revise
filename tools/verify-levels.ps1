param(
    [string]$BuildLog = "Logs/level-build.log"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root
$script:failures = 0

function Check([bool]$condition, [string]$message) {
    if ($condition) {
        Write-Output "PASS  $message"
    } else {
        Write-Output "FAIL  $message"
        $script:failures++
    }
}

$levels = @(
    @{ Scene = "QuarantineLevel";    Title = "QUARANTINE RUN"; Zombies = 8;  Intro = "MAINTENANCE ENTRANCE"; Tag = "SIGNAL RELAY" },
    @{ Scene = "Level2_TriageWard";  Title = "TRIAGE WARD";    Zombies = 7;  Intro = "TRIAGE WARD";        Tag = "TRIAGE WARD" },
    @{ Scene = "Level3_DeadMarket";  Title = "DEAD MARKET";    Zombies = 9;  Intro = "DEAD MARKET";        Tag = "DEAD MARKET" },
    @{ Scene = "Level4_TransitHub";  Title = "TRANSIT HUB";    Zombies = 9;  Intro = "TRANSIT HUB";        Tag = "TRANSIT HUB" },
    @{ Scene = "Level5_BlackArchive"; Title = "BLACK ARCHIVE"; Zombies = 10; Intro = "BLACK ARCHIVE";     Tag = "BLACK ARCHIVE" }
)

$sceneDir = "Assets/_Project/Scenes"
foreach ($level in $levels) {
    $path = Join-Path $sceneDir ($level.Scene + ".unity")
    Check (Test-Path $path) "scene exists: $($level.Scene)"
    if (-not (Test-Path $path)) { continue }

    $yaml = Get-Content $path -Raw
    $zombieCount = ([regex]::Matches($yaml, "value: Zombie_Z-\d+")).Count
    Check ($zombieCount -eq $level.Zombies) "$($level.Scene) has $($level.Zombies) zombies (found $zombieCount)"
    Check ($yaml -match ("introMessage: " + [regex]::Escape($level.Intro))) "$($level.Scene) sets intro banner '$($level.Intro)'"
    Check ($yaml -match ("signalTag: .*" + [regex]::Escape($level.Tag))) "$($level.Scene) sets HUD tag '$($level.Tag)'"
    Check ($yaml -match ("gameplayScene: " + [regex]::Escape($level.Scene))) "$($level.Scene) restart target points to itself"
    Check ($yaml -match "m_Name: LevelGrid") "$($level.Scene) contains LevelGrid"
}

$menuPath = Join-Path $sceneDir "MainMenu.unity"
$menuYaml = Get-Content $menuPath -Raw
foreach ($level in $levels) {
    Check ($menuYaml -match ("m_Text: " + [regex]::Escape($level.Title) + "\s")) "main menu lists level title: $($level.Title)"
}
Check ($menuYaml -match "m_Text: LEVEL SELECT") "main menu has LEVEL SELECT heading"
Check (([regex]::Matches($menuYaml, "m_Text: LEVEL SELECT")).Count -ge 2) "main menu has LEVEL SELECT button and modal heading"
Check ($menuYaml -match "m_Name: LevelSelectButton") "main menu has the LEVEL SELECT button object"

$entryMeta = "Assets/_Project/Scripts/UI/LevelSelectEntry.cs.meta"
Check (Test-Path $entryMeta) "LevelSelectEntry script exists"
if (Test-Path $entryMeta) {
    $guid = (Select-String -Path $entryMeta -Pattern '^guid: ([0-9a-f]+)').Matches[0].Groups[1].Value
    $bindings = ([regex]::Matches($menuYaml, [regex]::Escape($guid))).Count
    Check ($bindings -eq $levels.Count) "main menu has $($levels.Count) level-select row bindings (found $bindings)"
    foreach ($level in $levels) {
        Check ($menuYaml -match ("sceneName: " + [regex]::Escape($level.Scene))) "level-select rows bind $($level.Scene)"
    }
}

$buildSettings = Get-Content "ProjectSettings/EditorBuildSettings.asset" -Raw
Check ($buildSettings -match "path: Assets/_Project/Scenes/MainMenu\.unity") "build settings include MainMenu"
foreach ($level in $levels) {
    Check ($buildSettings -match ("path: Assets/_Project/Scenes/" + [regex]::Escape($level.Scene) + "\.unity")) "build settings include $($level.Scene)"
}

$exe = "Builds/Windows/DeadSignal.exe"
Check (Test-Path $exe) "Windows player exists: $exe"
Check (Test-Path "Builds/Windows/DeadSignal_Data") "Windows player data exists"

if (Test-Path $BuildLog) {
    $log = Get-Content $BuildLog -Raw
    Check ($log -match "Scene build complete\. Navigation validation: PASS") "builder log reports navigation PASS"
    foreach ($level in $levels) {
        $pattern = "Nav OK: " + [regex]::Escape($level.Scene) + " spawn -> (security keycard|evacuation relay|extraction gate)"
        $navCount = ([regex]::Matches($log, $pattern)).Count
        Check ($navCount -eq 3) "$($level.Scene) has 3 nav checks in log (found $navCount)"
    }
    Check ($log -match "Build Succeeded:") "builder log reports Build Succeeded"
} else {
    Check $false "builder log exists at $BuildLog"
}

if ($script:failures -gt 0) {
    Write-Output "VERIFY FAILED: $($script:failures) check(s) failed."
    exit 1
}

Write-Output "VERIFY PASSED: five levels, menu bindings, build settings and player present."
