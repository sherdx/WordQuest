param([string]$EditorPath, [switch]$Validation)
. (Join-Path $PSScriptRoot 'Unity.Common.ps1')
$relative = if ($Validation) { 'Builds\Validation\WordQuest.exe' } else { 'Builds\Windows\WordQuest.exe' }
$output = Join-Path $script:ProjectRoot $relative
$arguments = @('-buildTarget', 'Win64', '-executeMethod', 'WordQuest.Editor.EnvironmentValidation.BuildWindows', '-wordQuestOutput', $output)
if ($Validation) { $arguments += '-wordQuestValidation' }
$result = & (Join-Path $PSScriptRoot 'Invoke-UnityBatch.ps1') -EditorPath $EditorPath -LogLabel build-win64 -UnityArguments $arguments
if (-not (Test-Path -LiteralPath $output -PathType Leaf) -or
    -not (Select-String -LiteralPath $result.Log -SimpleMatch 'WORDQUEST_WINDOWS_BUILD_OK' -Quiet)) {
    throw "Unity did not verify the executable: $($result.Log)"
}
[pscustomobject]@{ Executable = $output; Log = $result.Log }
