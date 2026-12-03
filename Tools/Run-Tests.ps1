param([ValidateSet('EditMode', 'PlayMode', 'All')][string]$Mode = 'All', [string]$EditorPath)
. (Join-Path $PSScriptRoot 'Unity.Common.ps1')
$modes = if ($Mode -eq 'All') { @('EditMode', 'PlayMode') } else { @($Mode) }
foreach ($testMode in $modes) {
    $resultPath = New-UnityLogPath "test-$testMode" 'xml'
    $arguments = @('-runTests', '-testPlatform', $testMode, '-testResults', $resultPath)
    $result = & (Join-Path $PSScriptRoot 'Invoke-UnityBatch.ps1') -EditorPath $EditorPath -KeepOpen -LogLabel "test-$testMode" -UnityArguments $arguments
    if (-not (Test-Path -LiteralPath $resultPath -PathType Leaf)) { throw "Missing $testMode results. Log: $($result.Log)" }
    [xml]$report = Get-Content -LiteralPath $resultPath -Raw
    $run = $report.'test-run'
    if (-not $run -or [int]$run.passed -lt 1 -or [int]$run.failed -ne 0 -or $run.result -ne 'Passed') {
        throw "$testMode tests failed or no tests passed. Results: $resultPath"
    }
    [pscustomobject]@{ Mode = $testMode; Passed = [int]$run.passed; Failed = [int]$run.failed
        Total = [int]$run.total; Results = $resultPath; Log = $result.Log }
}
