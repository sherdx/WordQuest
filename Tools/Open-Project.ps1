param([string]$EditorPath)
. (Join-Path $PSScriptRoot 'Unity.Common.ps1')
$editor = Find-UnityEditor $EditorPath
$log = New-UnityLogPath 'open'
$process = Start-UnityProcess -Editor $editor -Arguments @('-projectPath', $script:ProjectRoot, '-logFile', $log)
[pscustomobject]@{ ProcessId = $process.Id; Editor = $editor; Log = $log }
