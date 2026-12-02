param([string]$Out = 'menu.png', [string]$Class = '#32768')
Add-Type -AssemblyName System.Drawing
$code = @'
using System; using System.Drawing; using System.Runtime.InteropServices; using System.Text;
public class MenuCap {
 [DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc cb, IntPtr l);
 public delegate bool EnumWindowsProc(IntPtr h, IntPtr l);
 [DllImport("user32.dll")] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
 [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
 [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr dc, uint f);
 [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L,T,R,B; }

 public static IntPtr Find(string cls){
   IntPtr best = IntPtr.Zero; int bestArea = 0;
   EnumWindows(delegate(IntPtr h, IntPtr l){
     if(!IsWindowVisible(h)) return true;
     StringBuilder sb = new StringBuilder(128); GetClassName(h, sb, 128);
     if(sb.ToString() == cls){
       RECT r; if(GetWindowRect(h, out r)){
         int area = (r.R-r.L)*(r.B-r.T);
         if(area > bestArea){ bestArea = area; best = h; }
       }
     }
     return true;
   }, IntPtr.Zero);
   return best;
 }

 public static string Cap(IntPtr h, string path){
   RECT r; GetWindowRect(h, out r);
   int w = r.R-r.L, hh = r.B-r.T;
   using(Bitmap b = new Bitmap(w, hh)){
     using(Graphics g = Graphics.FromImage(b)){ g.CopyFromScreen(r.L, r.T, 0, 0, new Size(w, hh)); }
     b.Save(path, System.Drawing.Imaging.ImageFormat.Png);
   }
   return w + "x" + hh;
 }
}
'@
Add-Type -TypeDefinition $code -ReferencedAssemblies System.Drawing
$h = [MenuCap]::Find($Class)
if ($h -eq [IntPtr]::Zero) { Write-Output "MENU NOT FOUND" } else { Write-Output ("size=" + [MenuCap]::Cap($h, $Out)) }
