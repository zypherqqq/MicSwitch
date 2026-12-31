using System;
using System.IO;
using System.Windows.Forms;
using System.Security.Principal;
using System.Diagnostics;
using Microsoft.Win32;

partial class App {
    const string Preferences=@"Software\MicSwitchRU";
    static string Sid {get{return WindowsIdentity.GetCurrent().User.Value;}}
    static string TaskName {get{return "MicSwitch-"+Sid;}}
    static string Installed {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"MicSwitch",Sid,"MicSwitch.exe");}}
    static bool Elevated {get{return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);}}
    static bool AdminMode {get{return Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\"+Preferences,"Admin",0))==1;}}
    static bool AdminStart {get{return Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\"+Preferences,"Startup",0))==1;}}
    static bool IsInstalled {get{return String.Equals(Application.ExecutablePath,Installed,StringComparison.OrdinalIgnoreCase);}}

    static void ConfigureTask(bool enable){
        if(!Elevated)throw new UnauthorizedAccessException();
        dynamic service=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
        service.Connect();
        dynamic root=service.GetFolder(@"\");
        if(!enable){
            try{root.DeleteTask(TaskName,0);}catch(FileNotFoundException){}
            return;
        }
        dynamic task=service.NewTask(0);
        task.RegistrationInfo.Description="MicSwitch — запуск при входе текущего пользователя";
        task.Principal.UserId=Sid;
        task.Principal.LogonType=3;
        task.Principal.RunLevel=1;
        task.Settings.DisallowStartIfOnBatteries=false;
        task.Settings.StopIfGoingOnBatteries=false;
        task.Settings.ExecutionTimeLimit="PT0S";
        task.Settings.MultipleInstances=2;
        dynamic trigger=task.Triggers.Create(9);
        trigger.UserId=Sid;
        dynamic action=task.Actions.Create(0);
        action.Path=Installed;
        action.WorkingDirectory=Path.GetDirectoryName(Installed);
        action.Arguments="/tray";
        root.RegisterTaskDefinition(TaskName,task,6,Sid,null,3);
    }
    static void ConfigureAdmin(bool enable,bool startup){
        if(enable&&!IsInstalled){
            string dir=Path.GetDirectoryName(Installed);
            Directory.CreateDirectory(dir);
            string temp=Path.Combine(dir,Guid.NewGuid().ToString("N")+".tmp");
            File.Copy(Application.ExecutablePath,temp);
            if(File.Exists(Installed))File.Replace(temp,Installed,null);else File.Move(temp,Installed);
        }
        if(enable&&startup)ConfigureTask(true);
        else if(AdminMode&&AdminStart)ConfigureTask(false);
        using(var k=Registry.CurrentUser.CreateSubKey(Preferences)){
            if(!IsInstalled)k.SetValue("Original",Application.ExecutablePath);
            string original=(string)k.GetValue("Original",Application.ExecutablePath);
            using(var run=Registry.CurrentUser.CreateSubKey(RunPath)){
                if(!enable&&startup)run.SetValue("MicSwitch","\""+original+"\" /tray");
                else run.DeleteValue("MicSwitch",false);
            }
            k.SetValue("Startup",startup?1:0);
            k.SetValue("Admin",enable?1:0);
        }
    }
    static Process StartAdmin(string path,string args){
        return Process.Start(new ProcessStartInfo(path,args){UseShellExecute=true,Verb="runas",WorkingDirectory=Path.GetDirectoryName(path)});
    }
    static bool AdminEntry(string[] args){
        if(args.Length==5&&args[0]=="/configure"){
            Environment.ExitCode=1;
            try{
                if(!Elevated||Sid!=args[3])throw new Exception("Нужна учётная запись текущего администратора.");
                ConfigureAdmin(args[1]=="1",args[2]=="1");
                int parent;
                if(args[1]=="1"&&!IsInstalled&&int.TryParse(args[4],out parent))StartAdmin(Installed,"/updated "+parent);
                Environment.ExitCode=0;
            }catch(Exception e){MessageBox.Show(e.Message,"MicSwitch");}
            return true;
        }
        if(AdminMode&&!IsInstalled&&File.Exists(Installed)){
            try{
                if(!background&&System.Reflection.AssemblyName.GetAssemblyName(Installed).Version<typeof(App).Assembly.GetName().Version){
                    if(!Elevated){StartAdmin(Application.ExecutablePath,"/local");return true;}
                    using(var existing=System.Threading.EventWaitHandle.OpenExisting("Local\\MicSwitchRUOpen")){
                        existing.Set();
                        MessageBox.Show("В предыдущей версии нажмите «Выход», затем снова откройте новый файл.","MicSwitch");
                        return true;
                    }
                }
                StartAdmin(Installed,background?"/tray":"");return true;
            }catch(System.Threading.WaitHandleCannotBeOpenedException){
                try{
                    if(MessageBox.Show("Обновить установленный MicSwitch до "+VersionText+"? Настройки сохранятся.","MicSwitch",MessageBoxButtons.YesNo)!=DialogResult.Yes)return true;
                    string temp=Path.Combine(Path.GetDirectoryName(Installed),Guid.NewGuid().ToString("N")+".tmp");
                    File.Copy(Application.ExecutablePath,temp);
                    File.Replace(temp,Installed,null);
                    StartAdmin(Installed,"");
                }catch(Exception ex){MessageBox.Show(ex.Message,"MicSwitch");}
                return true;
            }
            catch(System.ComponentModel.Win32Exception){return true;}
        }
        if(AdminMode&&!Elevated){
            try{StartAdmin(Application.ExecutablePath,background?"/tray":"");}catch(System.ComponentModel.Win32Exception){}
            return true;
        }
        return false;
    }
    Ui.Switch adminSwitch;
    bool changing;
    void ChangeOptions(){
        if(changing)return;
        changing=true;
        bool enable=adminSwitch.Checked,startup=autoSwitch.Checked;
        try{
            if(!enable&&!AdminMode){SetStartup(startup);return;}
            if(!Elevated){
                using(var p=StartAdmin(Application.ExecutablePath,"/configure "+(enable?"1":"0")+" "+(startup?"1":"0")+" "+Sid+" "+Process.GetCurrentProcess().Id)){
                    p.WaitForExit();if(p.ExitCode!=0)return;
                }
            }else ConfigureAdmin(enable,startup);
            if(enable&&!IsInstalled){
                if(Elevated)using(var me=Process.GetCurrentProcess())StartAdmin(Installed,"/updated "+me.Id);
                ExitThread();
            }else if(!enable)MessageBox.Show(main,"Обычные права вступят в силу после выхода и повторного запуска исходного файла.","MicSwitch");
        }catch(Exception e){MessageBox.Show(main,"Не удалось применить параметры. "+e.Message,"MicSwitch");}
        finally{
            if(!quitting){adminSwitch.Checked=AdminMode;autoSwitch.Checked=Startup();}
            changing=false;
        }
    }
}



