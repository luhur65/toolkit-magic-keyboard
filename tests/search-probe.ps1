Add-Type -AssemblyName System.Windows.Forms, System.Drawing
Add-Type @"
using System; using System.Text; using System.Runtime.InteropServices;
public static class W {
 [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] public static extern bool GetWindowBand(IntPtr h, out uint b);
 [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
 [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string t);
 [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint p);
 [StructLayout(LayoutKind.Sequential)] public struct R { public int l,t,r,b; }
 [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out R r);
 [DllImport("user32.dll")] public static extern void keybd_event(byte v, byte s, uint f, IntPtr e);
 public static void Tap(byte v){ keybd_event(v,0,0,IntPtr.Zero); System.Threading.Thread.Sleep(40); keybd_event(v,0,2,IntPtr.Zero); System.Threading.Thread.Sleep(120); }
 public static string Info(IntPtr h){ var s=new StringBuilder(99); GetClassName(h,s,99); uint b=0,p; bool ok=GetWindowBand(h,out b); GetWindowThreadProcessId(h,out p); R r; GetWindowRect(h,out r); string n=""; try{n=System.Diagnostics.Process.GetProcessById((int)p).ProcessName;}catch{} return n+" kelas="+s+" band="+ok+":"+b+" rect="+r.l+","+r.t+","+r.r+","+r.b+" tampil="+IsWindowVisible(h); }
}
"@
function Shot($n) { $b=[Windows.Forms.Screen]::PrimaryScreen.Bounds; $i=New-Object Drawing.Bitmap $b.Width,$b.Height; $g=[Drawing.Graphics]::FromImage($i); $g.CopyFromScreen(0,0,0,0,$i.Size); $i.Save("$pwd\shots\$n.png"); $g.Dispose() }
function Say($n) { "$n -> depan: " + [W]::Info([W]::GetForegroundWindow()); $h=[W]::FindWindow([NullString]::Value,'Saran'); "   saran: " + $(if($h -ne [IntPtr]::Zero){[W]::Info($h)}else{'tidak ada'}); Shot $n }
mkdir shots -Force | Out-Null
"OS " + [Environment]::OSVersion.Version + " layar " + [Windows.Forms.Screen]::PrimaryScreen.Bounds
Get-Process | Where-Object { $_.Name -match 'explorer|Search|StartMenu' } | Select-Object Name, SessionId | Format-Table | Out-String
if (-not (Get-Process explorer -ErrorAction SilentlyContinue)) { Start-Process explorer; Start-Sleep 15 }
$f = Join-Path $env:APPDATA 'KeyboardMelayang.txt'
"mini`t324`t93`r`nfull`t720`t288`r`nmode`t0`t100`r`nsaran`t1`t0`r`ncorner`t0`t0`r`nmark`ts`t119`r`nmark`td`t120" | Set-Content $f -Encoding ascii
Start-Process dist\KeyboardMelayang.exe; Start-Sleep 6; Say 'awal'
[W]::keybd_event(0x5B,0,0,[IntPtr]::Zero); [W]::Tap(0x53); [W]::keybd_event(0x5B,0,2,[IntPtr]::Zero); Start-Sleep 6; Say 'cari-terbuka'
foreach($c in 'ETING'.ToCharArray()){ [W]::Tap([byte]$c) }; Start-Sleep 2; Say 'cari-eting'
[W]::Tap(9); Start-Sleep 2; Say 'cari-tab'
[W]::Tap(27); [W]::Tap(27); Start-Sleep 1
[W]::Tap(0x5B); Start-Sleep 4; Say 'start-terbuka'
foreach($c in 'ETING'.ToCharArray()){ [W]::Tap([byte]$c) }; Start-Sleep 2; Say 'start-eting'
Get-Content (Join-Path $env:APPDATA 'KeyboardMelayang-log.txt')
