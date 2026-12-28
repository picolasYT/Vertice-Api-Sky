using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

static class Setup {
    static readonly string Target = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "VerticeSky");
    static readonly string StartLink = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"Vértice Sky.lnk");
    static readonly string DesktopLink = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"Vértice Sky.lnk");
    const string UninstallKey=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\VerticeSky";
    [STAThread] static int Main(string[] args) {
        if(args.Contains("--self-test")) {
            using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("VerticeSky.exe")) { return s!=null && s.ReadByte()==77 && s.ReadByte()==90 ? 0 : 1; }
        }
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        if(args.Contains("--uninstall")) { Uninstall(); return 0; }
        using(var form=new Form {Text="Instalar Vértice Sky",ClientSize=new Size(510,310),FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,StartPosition=FormStartPosition.CenterScreen,Font=new Font("Segoe UI",10),BackColor=Color.FromArgb(25,28,35),ForeColor=Color.White}) {
            var title=new Label {Text="Vértice Sky",Font=new Font("Segoe UI",26,FontStyle.Bold),AutoSize=true,Location=new Point(24,24)};
            var description=new Label {Text="Tu asistente de escritorio con Vértice API.\r\nInstalación para el usuario actual, sin consola.",Location=new Point(28,82),Size=new Size(450,52)};
            var path=new Label {Text=Target,Location=new Point(28,137),Size=new Size(460,44),ForeColor=Color.Silver};
            var shortcut=new CheckBox {Text="Crear acceso directo en el escritorio",Checked=true,AutoSize=true,Location=new Point(28,183)};
            var launch=new CheckBox {Text="Abrir Vértice Sky al finalizar",Checked=true,AutoSize=true,Location=new Point(28,215)};
            var install=new Button {Text="Instalar",Location=new Point(320,257),Size=new Size(160,38),BackColor=Color.FromArgb(91,115,220),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
            install.Click+=(s,e)=>{install.Enabled=false;try{Install(shortcut.Checked);form.Hide();MessageBox.Show("Vértice Sky se instaló correctamente.","Instalación lista",MessageBoxButtons.OK,MessageBoxIcon.Information);if(launch.Checked)Process.Start(Path.Combine(Target,"VerticeSky.exe"));form.Close();}catch(Exception ex){MessageBox.Show(ex.Message,"No se pudo instalar",MessageBoxButtons.OK,MessageBoxIcon.Error);form.Show();install.Enabled=true;}};
            form.Controls.AddRange(new Control[]{title,description,path,shortcut,launch,install});Application.Run(form);
        }return 0;
    }
    static void Link(string path,string target) {
        Type t=Type.GetTypeFromProgID("WScript.Shell"); if(t==null)throw new InvalidOperationException("Windows no permite crear accesos directos.");
        dynamic shell=Activator.CreateInstance(t);dynamic link=shell.CreateShortcut(path);link.TargetPath=target;link.WorkingDirectory=Target;link.Description="Vértice Sky";link.Save();
    }
    static void Install(bool desktop) {
        Directory.CreateDirectory(Target);
        string app=Path.Combine(Target,"VerticeSky.exe"), setup=Path.Combine(Target,"VerticeSky-Uninstall.exe");
        using(var source=Assembly.GetExecutingAssembly().GetManifestResourceStream("VerticeSky.exe")) {
            if(source==null)throw new InvalidOperationException("El instalador no contiene la aplicación.");
            using(var output=File.Create(app))source.CopyTo(output);
        }
        string current=Assembly.GetExecutingAssembly().Location;if(!String.Equals(current,setup,StringComparison.OrdinalIgnoreCase))File.Copy(current,setup,true);
        Link(StartLink,app);if(desktop)Link(DesktopLink,app);
        using(var k=Registry.CurrentUser.CreateSubKey(UninstallKey)) {
            k.SetValue("DisplayName","Vértice Sky");k.SetValue("DisplayVersion","0.1.0");k.SetValue("Publisher","Picolas");k.SetValue("InstallLocation",Target);k.SetValue("DisplayIcon",app);
            k.SetValue("UninstallString","\""+setup+"\" --uninstall");k.SetValue("NoModify",1,RegistryValueKind.DWord);k.SetValue("NoRepair",1,RegistryValueKind.DWord);
        }
    }
    static void Uninstall() {
        if(MessageBox.Show("¿Desinstalar Vértice Sky? Se conservará tu configuración local.","Desinstalar",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
        try{foreach(var file in new[]{Path.Combine(Target,"VerticeSky.exe"),StartLink,DesktopLink})if(File.Exists(file))File.Delete(file);
            Registry.CurrentUser.DeleteSubKeyTree(UninstallKey,false);
            MessageBox.Show("Aplicación desinstalada. El pequeño archivo de desinstalación puede eliminarse manualmente al cerrar esta ventana.","Vértice Sky",MessageBoxButtons.OK,MessageBoxIcon.Information);
        }catch(Exception ex){MessageBox.Show("Cerrá la aplicación y volvé a intentar. "+ex.Message);}
    }
}
