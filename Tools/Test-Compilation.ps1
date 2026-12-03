param([string]$EditorPath)
$ErrorActionPreference = 'Stop'
$result = & (Join-Path $PSScriptRoot 'Invoke-UnityBatch.ps1') -EditorPath $EditorPath -LogLabel compile -UnityArguments @('-buildTarget', 'Win64', '-executeMethod', 'WordQuest.Editor.EnvironmentValidation.CheckCompilation')
if (-not (Select-String -LiteralPath $result.Log -SimpleMatch 'WORDQUEST_COMPILATION_OK' -Quiet)) {
    throw "The verification command did not reach its completion marker: $($result.Log)"
}
$result
