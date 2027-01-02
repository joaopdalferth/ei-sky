# No UI, task registration or microphone access. Each tick represents one second.
if (-not ('EiSky.Startup' -as [type])) { Add-Type -Path 'src\EiSky\Startup.cs' }
function Test-StartupSequence {
    param([string]$Name,[int]$UnlockedAt,[int]$RunningAt,[int]$SetupUntil,[int]$CancelAt,[string]$Expected)
    $state=[EiSky.Startup]::new()
    $trace=foreach($i in 0..160) {
        $step=$state.Tick(($i -ge $CancelAt),($i -ge $UnlockedAt),($i -ge $RunningAt),($i -lt $SetupUntil)).ToString()
        if($step -ne 'Wait'){ "$step@$i" }
        if($step -in 'Stop','Ready','Failed','Setup'){break}
    }
    if(($trace -join ',') -ne $Expected){throw "$Name failed ($trace)"}
}
Test-StartupSequence normal 0 3 0 200 'Launch@0,Ready@7'
Test-StartupSequence existing 0 0 0 200 'Ready@4'
Test-StartupSequence locked 70 75 0 200 'Launch@70,Ready@79'
Test-StartupSequence delayed 0 25 0 200 'Launch@0,Launch@20,Ready@29'
Test-StartupSequence missing 0 200 0 200 'Launch@0,Launch@20,Launch@40,Failed@60'
Test-StartupSequence cancelled 0 200 0 1 'Launch@0,Stop@1'
Test-StartupSequence paused 0 0 0 0 'Stop@0'
Test-StartupSequence tutorial 0 0 7 200 'Show@4,Ready@9'
Test-StartupSequence needsSetup 0 3 200 200 'Launch@0,Show@7,Setup@12'
Test-StartupSequence transient 0 3 6 200 'Launch@0,Ready@7'
Write-Output 'Passed 10 isolated sign-in checks.'
