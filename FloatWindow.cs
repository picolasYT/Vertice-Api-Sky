using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using Forms=System.Windows.Forms;
namespace VerticeSky;
public sealed class FloatWindow : Window {
    readonly TextBlock state,task,subtitle; readonly Button mic,pause,approve;
    readonly Rectangle[] bars=new Rectangle[5]; bool animating;
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr insert,int x,int y,int cx,int cy,uint flags);
    public FloatWindow(Action listen,Action togglePause,Action stop,Action open,Action allow) {
        Width=438;Height=102;WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;Background=Brushes.Transparent;ShowInTaskbar=false;Topmost=true;ShowActivated=false;
        var surface=new Border{Background=new SolidColorBrush(Color.FromRgb(18,24,37)),BorderBrush=new SolidColorBrush(Color.FromRgb(56,74,96)),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(25),Padding=new Thickness(12,9,12,9),Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=20,Opacity=.35,ShadowDepth=4}};
        var layout=new Grid();layout.RowDefinitions.Add(new RowDefinition{Height=new GridLength(43)});layout.RowDefinitions.Add(new RowDefinition{Height=new GridLength(34)});
        var top=new DockPanel();var icon=new Border{Width=42,Height=42,CornerRadius=new CornerRadius(14),Background=new LinearGradientBrush(Color.FromRgb(46,76,105),Color.FromRgb(28,43,62),45),Margin=new Thickness(0,0,10,0)};
        var glyph=new Path{Data=Geometry.Parse("M 4,4 L 15,24 L 27,4 M 15,24 L 27,28"),Stroke=new SolidColorBrush(Color.FromRgb(143,231,248)),StrokeThickness=3.5,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round,Stretch=Stretch.Uniform,Margin=new Thickness(10)};icon.Child=glyph;DockPanel.SetDock(icon,Dock.Left);top.Children.Add(icon);
        var actions=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};DockPanel.SetDock(actions,Dock.Right);top.Children.Add(actions);
        Button Btn(string s,string tip,Action a){var b=new Button{Content=s,ToolTip=tip,Padding=new Thickness(9,7,9,7),Margin=new Thickness(3,0,0,0),FontSize=13,MinWidth=32};b.Click+=(_,_)=>a();actions.Children.Add(b);return b;}
        mic=Btn("MIC","Activar o detener escucha",listen);pause=Btn("Ⅱ","Pausar o retomar",togglePause);Btn("■","Detener tarea",stop);Btn("↗","Abrir control",open);
        var title=new StackPanel{VerticalAlignment=VerticalAlignment.Center};state=new TextBlock{Text="Disponible",Foreground=new SolidColorBrush(Color.FromRgb(151,231,247)),FontSize=12,FontWeight=FontWeights.SemiBold};task=new TextBlock{Text="Vértice Sky",FontSize=14,TextTrimming=TextTrimming.CharacterEllipsis,TextWrapping=TextWrapping.NoWrap,MaxWidth=175};title.Children.Add(state);title.Children.Add(task);top.Children.Add(title);layout.Children.Add(top);
        var lower=new DockPanel{Margin=new Thickness(1,6,0,0)};Grid.SetRow(lower,1);approve=new Button{Content="Autorizar",Padding=new Thickness(10,4,10,4),Visibility=Visibility.Collapsed};approve.Click+=(_,_)=>allow();DockPanel.SetDock(approve,Dock.Right);lower.Children.Add(approve);
        var wave=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,9,0)};DockPanel.SetDock(wave,Dock.Left);lower.Children.Add(wave);
        for(int i=0;i<bars.Length;i++){var b=new Rectangle{Width=3,Height=5+i%3*4,RadiusX=2,RadiusY=2,Fill=new SolidColorBrush(Color.FromRgb(134,222,239)),Margin=new Thickness(2,0,0,0)};bars[i]=b;wave.Children.Add(b);}
        subtitle=new TextBlock{Text="Alt+Shift+Espacio para hablar",Foreground=new SolidColorBrush(Color.FromRgb(159,176,197)),VerticalAlignment=VerticalAlignment.Center,FontSize=12,TextWrapping=TextWrapping.NoWrap,TextTrimming=TextTrimming.CharacterEllipsis};lower.Children.Add(subtitle);layout.Children.Add(lower);surface.Child=layout;Content=surface;
        Loaded+=(_,_)=>MoveTo(Forms.Screen.PrimaryScreen!);surface.MouseLeftButtonDown+=(_,e)=>{if(e.OriginalSource is not Button)try{DragMove();}catch{}};
    }
    public void MoveTo(Forms.Screen screen){var h=new WindowInteropHelper(this).Handle;if(h==IntPtr.Zero)return;var dpi=VisualTreeHelper.GetDpi(this);var w=(int)(Width*dpi.DpiScaleX);SetWindowPos(h,new IntPtr(-1),screen.WorkingArea.Left+(screen.WorkingArea.Width-w)/2,screen.WorkingArea.Top+12,0,0,0x0001|0x0010);}
    public void Update(string status,string current,string detail,bool listening,bool paused,bool waiting){
        state.Text=status;task.Text=string.IsNullOrWhiteSpace(current)?"Vértice Sky":current;subtitle.Text=detail;mic.Content=listening?"MIC ●":"MIC";pause.Content=paused?"▶":"Ⅱ";approve.Visibility=waiting?Visibility.Visible:Visibility.Collapsed;
        if(animating==listening)return;animating=listening;for(int i=0;i<bars.Length;i++){bars[i].BeginAnimation(HeightProperty,null);bars[i].Height=5+i%3*3;if(listening){var a=new DoubleAnimation(5,19-i%3*3,TimeSpan.FromMilliseconds(250+i*70)){AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever};bars[i].BeginAnimation(HeightProperty,a);}}
    }
}