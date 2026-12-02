# Verify TextInjector's SendInput path into a real window (Notepad).
# Guarded: if we cannot confirm Notepad is foreground, nothing is sent.

$ErrorActionPreference = 'Stop'

Add-Type @"
using System;
using System.Text;
using System.Runtime.InteropServices;

public class Inj {
  [StructLayout(LayoutKind.Sequential)] public struct KEYBDINPUT {
    public ushort wVk; public ushort wScan; public uint dwFlags; public uint time; public IntPtr dwExtraInfo;
  }
  [StructLayout(LayoutKind.Explicit, Size=40)] public struct INPUT {
    [FieldOffset(0)] public uint type;
    [FieldOffset(8)] public KEYBDINPUT ki;
  }
  [DllImport("user32.dll", SetLastError=true)] public static extern uint SendInput(uint n, INPUT[] p, int cb);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll")] public static extern bool AttachThreadInput(uint a, uint b, bool f);
  [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();

  public static int Size() { return Marshal.SizeOf(typeof(INPUT)); }

  public static uint Send(string text) {
    INPUT[] a = new INPUT[text.Length * 2];
    for (int i = 0; i < text.Length; i++) {
      a[i*2].type = 1; a[i*2].ki.wScan = (ushort)text[i]; a[i*2].ki.dwFlags = 4;
      a[i*2+1].type = 1; a[i*2+1].ki.wScan = (ushort)text[i]; a[i*2+1].ki.dwFlags = 4 | 2;
    }
    return SendInput((uint)a.Length, a, Marshal.SizeOf(typeof(INPUT)));
  }

  public static bool ForceForeground(IntPtr target) {
    IntPtr fg = GetForegroundWindow();
    uint pid;
    uint fgThread = GetWindowThreadProcessId(fg, out pid);
    uint me = GetCurrentThreadId();
    AttachThreadInput(me, fgThread, true);
    bool ok = SetForegroundWindow(target);
    AttachThreadInput(me, fgThread, false);
    return ok;
  }
}
"@

Write-Output ("INPUT size = " + [Inj]::Size() + " (expect 40 on x64)")

Get-Process notepad -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 400

$np = Start-Process notepad -PassThru
Start-Sleep -Milliseconds 1800
$h = $np.MainWindowHandle
if ($h -eq [IntPtr]::Zero) { Start-Sleep -Milliseconds 1000; $h = $np.MainWindowHandle }

[void][Inj]::ForceForeground($h)
Start-Sleep -Milliseconds 600

if ([Inj]::GetForegroundWindow() -ne $h) {
  Write-Output 'SKIP: could not bring notepad to foreground (nothing sent)'
  Get-Process notepad -ErrorAction SilentlyContinue | Stop-Process -Force
  exit 0
}

$sent = [Inj]::Send('TEST123')
Start-Sleep -Milliseconds 500
Write-Output ("sent events = " + $sent + " (expect 14)")

Add-Type -AssemblyName System.Windows.Forms
[System.Windows.Forms.SendKeys]::SendWait("^a^c")
Start-Sleep -Milliseconds 500
$t = Get-Clipboard -Raw
Write-Output ("notepad text = [" + $t + "]")
if ($t -eq 'TEST123') { Write-Output 'INJECT PASS' } else { Write-Output 'INJECT FAIL' }

Get-Process notepad -ErrorAction SilentlyContinue | Stop-Process -Force

