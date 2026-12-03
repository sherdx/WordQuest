param([string]$EditorPath, [string[]]$UnityArguments = @(), [switch]$Graphics, [switch]$KeepOpen, [string]$LogLabel = 'batch')
. (Join-Path $PSScriptRoot 'Unity.Common.ps1')
if ($LogLabel -notmatch '^[a-zA-Z0-9-]+$') { throw 'Log labels must contain only alphanumeric characters and dashes.' }
$editor = Find-UnityEditor $EditorPath
$log = New-UnityLogPath $LogLabel
$arguments = @('-batchmode', '-projectPath', $script:ProjectRoot, '-logFile', $log)
if (-not $Graphics) { $arguments += '-nographics' }
if (-not $KeepOpen) { $arguments += '-quit' }
$arguments += $UnityArguments
$process = Start-UnityProcess -Editor $editor -Arguments $arguments -Batch
Assert-UnityLog -Log $log -ExitCode $process.ExitCode
[pscustomobject]@{ ExitCode = $process.ExitCode; Log = $log }
