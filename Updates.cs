using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly:System.Reflection.AssemblyVersion("1.3.0.0")]
partial class App {
    const string VersionText="1.3.0";
    const string Repo="https://github.com/zypherqqq/MicSwitch";
    const string LatestApi="https://api.github.com/repos/zypherqqq/MicSwitch/releases/latest";
    class Release {
        public string version,url,digest;
        public int size;
    }
    class Client:WebClient {
        public Client(){ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;Headers["User-Agent"]="MicSwitch/"+VersionText;Encoding=System.Text.Encoding.UTF8;}
        protected override WebRequest GetWebRequest(Uri uri){
            var request=base.GetWebRequest(uri);request.Timeout=20000;return request;
        }
    }
    static Release ParseRelease(string json){
        var root=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Dictionary<string,object>>(json);
        if((bool)root["draft"]||(bool)root["prerelease"])return null;
        string tag=(string)root["tag_name"];
        if(!System.Text.RegularExpressions.Regex.IsMatch(tag,@"^v[0-9]+\.[0-9]+\.[0-9]+$"))throw new InvalidDataException();
        var version=new Version(tag.Substring(1));
        if(version<=new Version(VersionText))return null;
        string url=Repo+"/releases/download/"+tag+"/MicSwitch.exe";
        foreach(Dictionary<string,object> asset in (System.Collections.IEnumerable)root["assets"]){
            if((string)asset["name"]!="MicSwitch.exe"||(string)asset["browser_download_url"]!=url)continue;
            string hash=(string)asset["digest"];
            int size=Convert.ToInt32(asset["size"]);
            if(size<=0||size>33554432||hash==null||!System.Text.RegularExpressions.Regex.IsMatch(hash,"^sha256:[a-fA-F0-9]{64}$"))break;
            return new Release{version=version.ToString(),url=url,digest=hash.Substring(7),size=size};
        }
        throw new InvalidDataException("В релизе нет проверяемого MicSwitch.exe.");
    }
    static Release Latest(){
        using(var c=new Client())return ParseRelease(c.DownloadString(LatestApi));
    }
    static void Verify(byte[] bytes,Release r){
        using(var sha=SHA256.Create()){
            var hash=BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
            if(bytes.Length!=r.size||!string.Equals(hash,r.digest,StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Контрольная сумма файла не совпала.");
        }
    }
    static byte[] Download(Release r){
        using(var c=new Client()){
            byte[] bytes=c.DownloadData(r.url);Verify(bytes,r);return bytes;
        }
    }
    static void Install(string target,byte[] bytes,Release r,Action restart){
        Verify(bytes,r);
        string prefix=target+"."+Guid.NewGuid().ToString("N");
        string stage=prefix+".tmp",backup=prefix+".bak";
        try{
            using(var f=new FileStream(stage,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                f.Write(bytes,0,bytes.Length);f.Flush(true);
            }
            Verify(File.ReadAllBytes(stage),r);
            File.Move(target,backup);
            try{
                File.Move(stage,target);
                Verify(File.ReadAllBytes(target),r);
                restart();
            }catch{
                if(File.Exists(target)&&!File.Exists(stage))File.Move(target,stage);
                File.Move(backup,target);
                throw;
            }
            try{File.Delete(backup);}catch(IOException){}catch(UnauthorizedAccessException){}
        }finally{try{File.Delete(stage);}catch(IOException){}catch(UnauthorizedAccessException){}}
    }
    Ui.Btn updateButton;
    bool checking;
    Timer updateTimer=new Timer{Interval=6*60*60*1000};
    async void CheckUpdates(bool manual){
        if(checking||quitting)return;
        checking=true;
        string label=updateButton.Text;
        updateButton.Enabled=false;updateButton.Text="Проверяю…";
        try{
            var result=await Task.Run(()=>Latest());
            if(quitting)return;
            label=result==null?"Проверить обновления":"Обновить до "+result.version;
            updateButton.fill=result==null?Ui.soft:Ui.accent;
            if(result!=null&&!manual)Info("Доступна версия "+result.version+". Откройте MicSwitch для установки.");
            if(manual&&result==null)MessageBox.Show(main,"Установлена актуальная версия "+VersionText+".","MicSwitch");
            if(manual&&result!=null&&MessageBox.Show(main,"Скачать MicSwitch "+result.version+" с GitHub и перезапустить приложение? Настройки сохранятся.","Обновление MicSwitch",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes){
                updateButton.Text="Загружаю…";
                byte[] data=await Task.Run(()=>Download(result));
                if(quitting)return;
                string exe=Application.ExecutablePath;
                Install(exe,data,result,delegate{
                    using(var me=Process.GetCurrentProcess())
                    using(var child=Process.Start(new ProcessStartInfo(exe,"/updated "+me.Id){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(exe)})){
                        if(child==null)throw new IOException("Не удалось запустить новую версию.");
                    }
                });
                ExitThread();
            }
        }catch(Exception e){
            if(manual&&!quitting)MessageBox.Show(main,"Обновление не выполнено. "+e.Message,"MicSwitch",MessageBoxButtons.OK,MessageBoxIcon.Warning);
        }finally{
            checking=false;
            if(!quitting){updateButton.Enabled=true;updateButton.Text=label;updateButton.Invalidate();}
        }
    }
}







