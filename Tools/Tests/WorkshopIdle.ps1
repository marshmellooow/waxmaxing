function Confirm-FreeWorkshop {
    param([int]$Seconds=300)
    # A running game, editor or render belongs to someone else. Never
    # terminate it. Require two free samples so a short gap between
    # an external render and the next one is not mistaken for idle time.
    $free=$false
    $timer=[Diagnostics.Stopwatch]::StartNew()
    while($timer.Elapsed.TotalSeconds -lt $Seconds) {
        $busy=@(Get-Process -Name WaxMaxing,Unity,blender -ErrorAction SilentlyContinue)
        if(!$busy.Count) {
            if($free) { return }
            $free=$true
            Start-Sleep -Milliseconds 1100
            continue
        }
        $free=$false
        foreach($task in $busy) {
            $remaining=[int][Math]::Max(0,1000*$Seconds-$timer.ElapsedMilliseconds)
            try {
                if(!$task.WaitForExit($remaining)) {throw 'Spiel, Unity oder Blender ist noch aktiv.'}
            } catch [System.InvalidOperationException] {
                if(Get-Process -Id $task.Id -ErrorAction SilentlyContinue) {throw}
            } finally { $task.Dispose() }
        }
    }
    throw 'Spiel, Unity oder Blender war noch aktiv.'
}
