param([string]$Executable, [switch]$ManualInput, [ValidateRange(640, 3840)][int]$Width = 1280, [ValidateRange(480, 2160)][int]$Height = 720)
. (Join-Path $PSScriptRoot 'Unity.Common.ps1')
if (-not $Executable) { $Executable = Join-Path $script:ProjectRoot 'Builds\Validation\WordQuest.exe' }
$Executable = (Resolve-Path -LiteralPath $Executable).Path
$playerLog = New-UnityLogPath 'player'
$evidence = Join-Path (Split-Path -Parent $playerLog) ([IO.Path]::GetFileNameWithoutExtension($playerLog))
New-Item -ItemType Directory -Path $evidence | Out-Null
$arguments = "-screen-fullscreen 0 -screen-width $Width -screen-height $Height -logFile `"$playerLog`" -wordQuestEvidence `"$evidence`""
$player = Start-Process -FilePath $Executable -ArgumentList $arguments -WorkingDirectory (Split-Path $Executable) -PassThru

try {
    $readyBy = (Get-Date).AddSeconds(35)
    $frame = Join-Path $evidence 'frame.png'
    while (-not (Test-Path -LiteralPath $frame) -and -not $player.HasExited -and (Get-Date) -lt $readyBy) {
        Start-Sleep -Milliseconds 200
    }

    if (-not $ManualInput -and -not $player.HasExited -and (Test-Path -LiteralPath $frame)) {
        if (-not ('WordQuest.WindowInput' -as [type])) {
            Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;

namespace WordQuest {
    public static class WindowInput {
        [StructLayout(LayoutKind.Sequential)]
        private struct Rect { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)]
        private struct Point { public int X, Y; }

        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr hwnd, out Rect rect);
        [DllImport("user32.dll")]
        private static extern bool ClientToScreen(IntPtr hwnd, ref Point point);
        [DllImport("user32.dll")]
        private static extern bool SetCursorPos(int x, int y);
        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out Point point);
        [DllImport("user32.dll")]
        private static extern void mouse_event(uint flags, uint x, uint y, uint data, UIntPtr extraInfo);
        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hwnd);

        public static bool ClickValidationButton(IntPtr target) {
            Rect rect;
            Point original;
            if (target == IntPtr.Zero || GetForegroundWindow() != target || !GetClientRect(target, out rect))
                return false;
            var point = new Point { X = rect.Right / 2, Y = (int)(rect.Bottom * 0.77) };
            if (!ClientToScreen(target, ref point) || !GetCursorPos(out original))
                return false;
            try {
                if (!SetCursorPos(point.X, point.Y) || GetForegroundWindow() != target)
                    return false;
                mouse_event(2, 0, 0, 0, UIntPtr.Zero);
                mouse_event(4, 0, 0, 0, UIntPtr.Zero);
                return true;
            }
            finally { SetCursorPos(original.X, original.Y); }
        }
    }
}
'@
        }
        $shell = New-Object -ComObject WScript.Shell
        $focusDeadline = (Get-Date).AddSeconds(4)
        do {
            $player.Refresh()
            $window = $player.MainWindowHandle
            if ($window -ne [IntPtr]::Zero) {
                if ([WordQuest.WindowInput]::GetForegroundWindow() -eq $window) { break }
                [void]$shell.AppActivate($player.Id)
                [void][WordQuest.WindowInput]::SetForegroundWindow($window)
            }
            Start-Sleep -Milliseconds 200
        } while ((Get-Date) -lt $focusDeadline -and -not $player.HasExited)
        if (-not [WordQuest.WindowInput]::ClickValidationButton($window)) {
            throw "Could not send input to the validation window (window $window, foreground $([WordQuest.WindowInput]::GetForegroundWindow())). Run with -ManualInput on the interactive desktop. Evidence: $evidence"
        }
        Start-Sleep -Milliseconds 300
        if ([WordQuest.WindowInput]::GetForegroundWindow() -ne $window) { throw 'The validation window lost focus.' }
        $shell.SendKeys(' ')
    }

    if (-not $player.WaitForExit(55000)) { throw "The validation executable timed out. Log: $playerLog" }
    if ($player.ExitCode -ne 0 -or
        -not (Select-String -LiteralPath $playerLog -SimpleMatch 'WORDQUEST_RENDER_OK' -Quiet) -or
        -not (Select-String -LiteralPath $playerLog -SimpleMatch 'WORDQUEST_UI_BUTTON_OK' -Quiet)) {
        throw "The executable failed startup, rendering, or input verification (exit $($player.ExitCode)). Log: $playerLog"
    }
    [pscustomobject]@{ ExitCode = $player.ExitCode; Executable = $Executable; Log = $playerLog; Evidence = $evidence }
}
finally {
    if (-not $player.HasExited) { Stop-Process -Id $player.Id }
}
