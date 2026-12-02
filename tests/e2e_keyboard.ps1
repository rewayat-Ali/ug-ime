# E2E: click a key on the on-screen keyboard and read what landed in Notepad.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms

Add-Type -TypeDefinition @'
using System; using System.Runtime.InteropServices; using System.Text;
public class KbdTest {
  [DllImport("user32.dll")] public static extern IntPtr FindWindow(string cls, string title);
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern void mouse_event(uint f, uint dx, uint dy, uint d, IntPtr e);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L,T,R,B; }
  public static void Click(int x, int y) {
    SetCursorPos(x, y);
    System.Threading.Thread.Sleep(120);
    mouse_event(0x0002, 0, 0, 0, IntPtr.Zero);
    System.Threading.Thread.Sleep(60);
    mouse_event(0x0004, 0, 0, 0, IntPtr.Zero);
  }
}
'@

Get-Process UgIME, notepad -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 600

Start-Process 'C:\Program Files\UgIME\UgIME.exe'
Start-Sleep -Seconds 3
Start-Process notepad
Start-Sleep -Seconds 2

$np = [KbdTest]::FindWindow('Notepad', $null)
if ($np -eq [IntPtr]::Zero) { $np = [KbdTest]::FindWindow('Notepad++', $null) }
[KbdTest]::SetForegroundWindow($np) | Out-Null
Start-Sleep -Milliseconds 400

# Ctrl+Alt+K opens the on-screen keyboard
[System.Windows.Forms.SendKeys]::SendWait('^%k')
Start-Sleep -Seconds 2

$kbd = [KbdTest]::FindWindow($null, 'UgIME keyboard')
if ($kbd -eq [IntPtr]::Zero) { Write-Output 'KEYBOARD NOT FOUND'; exit 1 }
$r = New-Object KbdTest+RECT
[KbdTest]::GetWindowRect($kbd, [ref]$r) | Out-Null
Write-Output ("keyboard at " + $r.L + "," + $r.T + " size " + ($r.R-$r.L) + "x" + ($r.B-$r.T))

$w = $r.R - $r.L
$keyH = [Math]::Max(38, [int]($w / 14))
$pad = 10
$gap = 6
$unitW = ($w - $pad*2 - $gap*9) / 10.0
$x = $r.L + $pad + [int]($unitW / 2)
$y = $r.T + $pad + 18 + [int]($keyH / 2)

# click Q (چ), W (ۋ), E (ې)
for ($i = 0; $i -lt 3; $i++) {
    [KbdTest]::Click($x + [int]($i * ($unitW + $gap)), $y)
    Start-Sleep -Milliseconds 350
}

Start-Sleep -Milliseconds 500
[KbdTest]::SetForegroundWindow($np) | Out-Null
Start-Sleep -Milliseconds 400
[System.Windows.Forms.SendKeys]::SendWait('^a')
Start-Sleep -Milliseconds 200
[System.Windows.Forms.SendKeys]::SendWait('^c')
Start-Sleep -Milliseconds 400
$txt = Get-Clipboard
Write-Output ('notepad got: ' + $txt)
$codes = ($txt.ToCharArray() | ForEach-Object { '{0:X4}' -f [int]$_ }) -join ' '
Write-Output ('codes: ' + $codes)
if ($txt.Trim().Length -ge 3) { Write-Output 'KEYBOARD E2E PASS' } else { Write-Output 'KEYBOARD E2E FAIL' }
