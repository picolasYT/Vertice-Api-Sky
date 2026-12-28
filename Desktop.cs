using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Forms=System.Windows.Forms;

namespace VerticeSky;
public record ScreenFrame(Rectangle Bounds,string DataUrl,int Index,string Device,IntPtr Foreground);
public static class Desktop {
    public static Forms.Screen[] Screens()=>Forms.Screen.AllScreens;
    public static ScreenFrame Capture(int index) {
        var screens=Screens(); var bounds=screens[Math.Clamp(index,0,screens.Length-1)].Bounds;
        using var bmp=new Bitmap(bounds.Width,bounds.Height,System.Drawing.Imaging.PixelFormat.Format24bppRgb);
        using(var g=Graphics.FromImage(bmp))g.CopyFromScreen(bounds.Location,System.Drawing.Point.Empty,bounds.Size);
        var ratio=Math.Min(1d,1600d/Math.Max(bmp.Width,bmp.Height));
        using var scaled=new Bitmap(bmp,Math.Max(1,(int)(bmp.Width*ratio)),Math.Max(1,(int)(bmp.Height*ratio)));
        using var ms=new MemoryStream();scaled.Save(ms,ImageFormat.Jpeg);
        return new(bounds,"data:image/jpeg;base64,"+Convert.ToBase64String(ms.ToArray()),index,screens[index].DeviceName,GetForegroundWindow());
    }
    public static System.Drawing.Point PointAt(Rectangle b,int x,int y)=>new(b.Left+(int)Math.Round((b.Width-1)*x/1000d),b.Top+(int)Math.Round((b.Height-1)*y/1000d));
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    public static bool SameForeground(ScreenFrame f)=>f.Foreground!=IntPtr.Zero&&GetForegroundWindow()==f.Foreground;
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x,int y);
    [DllImport("user32.dll")] static extern void mouse_event(uint flags,uint dx,uint dy,uint data,UIntPtr extra);
    public static void Click(System.Drawing.Point p,bool twice=false){if(!SetCursorPos(p.X,p.Y))throw new InvalidOperationException("No se pudo posicionar el cursor.");mouse_event(2,0,0,0,UIntPtr.Zero);mouse_event(4,0,0,0,UIntPtr.Zero);if(twice){Thread.Sleep(100);mouse_event(2,0,0,0,UIntPtr.Zero);mouse_event(4,0,0,0,UIntPtr.Zero);}}
    public static void Scroll(System.Drawing.Point p,bool up){if(!SetCursorPos(p.X,p.Y))throw new InvalidOperationException("No se pudo posicionar el cursor.");mouse_event(0x800,0,0,unchecked((uint)(up?360:-360)),UIntPtr.Zero);}
    [DllImport("user32.dll")] static extern void keybd_event(byte vk,byte scan,uint flags,UIntPtr extra);
    [StructLayout(LayoutKind.Sequential)] struct INPUT {public uint type;public InputUnion data;}
    [StructLayout(LayoutKind.Explicit)] struct InputUnion {[FieldOffset(0)]public KEYBDINPUT keyboard;[FieldOffset(0)]public MOUSEINPUT mouse;}
    [StructLayout(LayoutKind.Sequential)] struct KEYBDINPUT {public ushort vk,scan;public uint flags,time;public UIntPtr extra;}
    [StructLayout(LayoutKind.Sequential)] struct MOUSEINPUT {public int dx,dy;public uint mouseData,flags,time;public UIntPtr extra;}
    [DllImport("user32.dll",SetLastError=true)] static extern uint SendInput(uint count,INPUT[] input,int size);
    public static void TypeText(string text){if(text.Length>500)throw new InvalidOperationException("Texto demasiado largo.");var inputs=new INPUT[text.Length*2];for(int i=0;i<text.Length;i++){inputs[2*i]=new(){type=1,data=new(){keyboard=new(){scan=text[i],flags=4}}};inputs[2*i+1]=new(){type=1,data=new(){keyboard=new(){scan=text[i],flags=6}}};}if(SendInput((uint)inputs.Length,inputs,Marshal.SizeOf<INPUT>())!=inputs.Length)throw new InvalidOperationException("Windows bloqueó la escritura en esta ventana.");}
    static readonly System.Collections.Generic.Dictionary<string,byte> Keys=new(StringComparer.OrdinalIgnoreCase){{"Enter",13},{"Tab",9},{"Escape",27},{"Backspace",8},{"Ctrl+A",65},{"Ctrl+C",67},{"Ctrl+V",86},{"Ctrl+F",70},{"Ctrl+L",76}};
    public static bool AllowedKey(string key)=>Keys.ContainsKey(key);
    public static void Key(string key){if(!Keys.TryGetValue(key,out var vk))throw new InvalidOperationException("Tecla no permitida.");bool ctrl=key.StartsWith("Ctrl+",StringComparison.OrdinalIgnoreCase);if(ctrl)keybd_event(17,0,0,UIntPtr.Zero);try{keybd_event(vk,0,0,UIntPtr.Zero);keybd_event(vk,0,2,UIntPtr.Zero);}finally{if(ctrl)keybd_event(17,0,2,UIntPtr.Zero);}}
    public static bool AllowedTarget(string target)=>target.ToLowerInvariant() is "calculator" or "notepad" or "explorer" or "settings" || Uri.TryCreate(target,UriKind.Absolute,out var u)&&u.Scheme is "https" or "http" && string.IsNullOrEmpty(u.UserInfo);
    public static void Open(string target) {
        if(!AllowedTarget(target))throw new InvalidOperationException("Destino no permitido.");
        var file=target.ToLowerInvariant() switch {"calculator"=>"calc.exe","notepad"=>"notepad.exe","explorer"=>"explorer.exe","settings"=>"ms-settings:",_=>target};
        Process.Start(new ProcessStartInfo(file){UseShellExecute=true});
    }
}
public sealed class Marker : Window {
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h,int index,int value);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr insert,int x,int y,int cx,int cy,uint flags);
    public Marker(System.Drawing.Point p,string label,System.Drawing.Point? end=null) {
        Width=end.HasValue?Math.Max(240,Math.Abs(end.Value.X-p.X)+72):240;Height=end.HasValue?Math.Max(88,Math.Abs(end.Value.Y-p.Y)+72):88;WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=System.Windows.Media.Brushes.Transparent;ShowInTaskbar=false;ShowActivated=false;Topmost=true;IsHitTestVisible=false;
        var canvas=new System.Windows.Controls.Canvas();
        var circle=new System.Windows.Shapes.Ellipse{Width=48,Height=48,Stroke=System.Windows.Media.Brushes.MediumAquamarine,StrokeThickness=4,Fill=new SolidColorBrush(System.Windows.Media.Color.FromArgb(32,30,230,180))};canvas.Children.Add(circle);
        var tag=new System.Windows.Controls.Border{CornerRadius=new CornerRadius(8),Background=new SolidColorBrush(System.Windows.Media.Color.FromRgb(12,33,39)),Padding=new Thickness(9,5,9,5),Child=new System.Windows.Controls.TextBlock{Text=string.IsNullOrWhiteSpace(label)?"Acá":label,Foreground=System.Windows.Media.Brushes.White,MaxWidth=160,TextWrapping=TextWrapping.Wrap}};
        System.Windows.Controls.Canvas.SetLeft(tag,53);System.Windows.Controls.Canvas.SetTop(tag,8);canvas.Children.Add(tag);Content=canvas;
        SourceInitialized+=(_,_)=>{var h=new WindowInteropHelper(this).Handle;SetWindowLong(h,-20,GetWindowLong(h,-20)|0x20|0x08000000|0x80);};
        Loaded+=(_,_)=>{var h=new WindowInteropHelper(this).Handle;var dpi=VisualTreeHelper.GetDpi(this);if(end.HasValue){var q=end.Value;var left=Math.Min(p.X,q.X)-24;var top=Math.Min(p.Y,q.Y)-24;var width=Math.Max(240,Math.Abs(p.X-q.X)+72);var height=Math.Max(88,Math.Abs(p.Y-q.Y)+72);SetWindowPos(h,new IntPtr(-1),left,top,width,height,0x0010);canvas.Children.Clear();canvas.Children.Add(new System.Windows.Shapes.Line{X1=(p.X-left)/dpi.DpiScaleX,Y1=(p.Y-top)/dpi.DpiScaleY,X2=(q.X-left)/dpi.DpiScaleX,Y2=(q.Y-top)/dpi.DpiScaleY,Stroke=System.Windows.Media.Brushes.MediumAquamarine,StrokeThickness=4,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round});}else SetWindowPos(h,new IntPtr(-1),p.X-(int)(24*dpi.DpiScaleX),p.Y-(int)(24*dpi.DpiScaleY),0,0,0x0001|0x0010);};
        var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(9)};timer.Tick+=(_,_)=>{timer.Stop();Close();};Closed+=(_,_)=>timer.Stop();timer.Start();
    }
}
public static class Voice {
    public static async Task ListenContinuous(Action<bool,string> transcript,CancellationToken ct){
        var script=Path.Combine(AppContext.BaseDirectory,"voice.ps1");
        var start=new ProcessStartInfo("powershell.exe"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
        foreach(var a in new[]{"-NoProfile","-ExecutionPolicy","RemoteSigned","-File",script,"-Mode","continuous"})start.ArgumentList.Add(a);
        using var p=Process.Start(start)??throw new InvalidOperationException("No se pudo iniciar el micrófono.");
        using var cancel=ct.Register(()=>{try{if(!p.HasExited)p.Kill(true);}catch{}});
        var error=p.StandardError.ReadToEndAsync(ct);
        while(await p.StandardOutput.ReadLineAsync(ct) is string line){if(line.StartsWith("P:")||line.StartsWith("F:"))transcript(line[0]=='F',line[2..]);}
        await p.WaitForExitAsync(ct);if(p.ExitCode!=0)throw new InvalidOperationException(await error);ct.ThrowIfCancellationRequested();
    }
    public static async Task<string> Run(string mode,string? text,CancellationToken ct) {
        var script=Path.Combine(AppContext.BaseDirectory,"voice.ps1");
        var start=new ProcessStartInfo("powershell.exe"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,RedirectStandardInput=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8,StandardInputEncoding=new UTF8Encoding(false)};
        foreach(var a in new[]{"-NoProfile","-ExecutionPolicy","RemoteSigned","-File",script,"-Mode",mode})start.ArgumentList.Add(a);
        using var p=Process.Start(start)??throw new InvalidOperationException("No se pudo abrir Windows Speech.");
        using var cancel=ct.Register(()=>{try{if(!p.HasExited)p.Kill(true);}catch{}});
        var stdout=p.StandardOutput.ReadToEndAsync(ct);var stderr=p.StandardError.ReadToEndAsync(ct);
        if(text!=null)await p.StandardInput.WriteAsync(text);p.StandardInput.Close();
        await p.WaitForExitAsync(ct);var result=await stdout;var error=await stderr;
        if(p.ExitCode!=0)throw new InvalidOperationException(error.Trim());return result.Trim();
    }
}