param([string]$Title = 'Uyghur font', [string]$Out = 'win.png')
Add-Type -AssemblyName System.Drawing
$code = @'
using System; using System.Drawing; using System.Runtime.InteropServices; using System.Text;
public class WinCap2 {
 [DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc cb, IntPtr l);
 public delegate bool EnumWindowsProc(IntPtr h, IntPtr l);
 [DllImport("user32.dll")] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
 [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
 [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr dc, uint f);
 [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
 [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L,T,R,B; }
 public static IntPtr Find(string sub){
   IntPtr found = IntPtr.Zero;
   EnumWindows(delegate(IntPtr h, IntPtr l){
     if(!IsWindowVisible(h)) return true;
     StringBuilder sb = new StringBuilder(256); GetWindowText(h, sb, 256);
     if(sb.ToString().IndexOf(sub, StringComparison.OrdinalIgnoreCase) >= 0){ found = h; return false; }
     return true;
   }, IntPtr.Zero);
   return found;
 }
 public static string Cap(IntPtr h, string path){
   RECT r; GetWindowRect(h, out r);
   int w = r.R - r.L, hh = r.B - r.T;
   using(Bitmap b = new Bitmap(w, hh)){ using(Graphics g = Graphics.FromImage(b)){ IntPtr dc = g.GetHdc(); PrintWindow(h, dc, 2); g.ReleaseHdc(dc); } b.Save(path, System.Drawing.Imaging.ImageFormat.Png); }
   return w + "x" + hh;
 }
}
'@
Add-Type -TypeDefinition $code -ReferencedAssemblies System.Drawing
$h = [WinCap2]::Find($Title)
if ($h -eq [IntPtr]::Zero) { Write-Output "WINDOW NOT FOUND: $Title" } else { Write-Output ("size=" + [WinCap2]::Cap($h, $Out)) }
