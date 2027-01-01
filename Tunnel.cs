using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Threading.Tasks;
using System.Text.RegularExpressions;

public sealed partial class NeonaCommunicationHost
{
    static string Bundle(string file) { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,file); }
    static bool EnsureWebView(){
        try {if(!String.IsNullOrEmpty(Microsoft.Web.WebView2.Core.CoreWebView2Environment.GetAvailableBrowserVersionString())) return true;}catch{}
        if(MessageBox.Show("Для Neona нужен Microsoft WebView2. Запустить установщик Microsoft? Потребуется интернет.","Neona",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return false;
        try{
            var file=Bundle("WebView2Setup.exe");
            using(var sha=SHA256.Create())
                if(BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(file))).Replace("-","").ToLowerInvariant()!="8d44f412d5e751fa5b8c894c4454897f575a9be2872d6a50a50df41bf9639309")throw new IOException();
            using(var proc=Process.Start(file,"/install"))proc.WaitForExit();
            if(!String.IsNullOrEmpty(Microsoft.Web.WebView2.Core.CoreWebView2Environment.GetAvailableBrowserVersionString())) return true;
        }catch{}
        MessageBox.Show("Установите Microsoft Edge WebView2 Runtime и заново откройте Neona.");return false;
    }
    sealed class TunnelPanel {
        readonly string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NeonaBrowserControl","OpenAI");
        string Profile {get{return Path.Combine(dir,"profile.dpapi");}}
        readonly DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(5)};
        readonly Button toggle=new Button{Margin=new Thickness(9,0,0,0),Padding=new Thickness(5,3,5,3)};
        readonly TextBlock status=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,5)};
        Process server,client;
        bool active,busy;
        string id="",nonce;
        int failures;
        DateTime started,retry;
        void Show(string label,string message){toggle.Content="● Туннель · "+label;toggle.Foreground=label=="онлайн"?System.Windows.Media.Brushes.DarkGreen:(label=="повтор"||label=="ошибка"||label=="выкл.")?System.Windows.Media.Brushes.DarkRed:System.Windows.Media.Brushes.DarkGoldenrod;status.Text=message;}
        string[] Read(){return Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(Profile),null,DataProtectionScope.CurrentUser)).Split('\n');}
        public TunnelPanel(Window owner,StackPanel row){
            row.Children.Add(toggle);
            toggle.Click+=(s,e)=>Settings(owner);
            owner.Closed+=(s,e)=>{timer.Stop();Stop();};
            timer.Tick+=(s,e)=>Check();
            Show("настроить","Укажите ID туннеля и ключ OpenAI. MCP выключен.");
            if(File.Exists(Profile))try{
                var a=Read();id=a[0];active=a[2]=="on";
                Show("выкл.","Настройки сохранены. Автозапуск выключен.");
            }catch{Show("ошибка","Не удалось расшифровать профиль. Введите ID и ключ заново.");}
            timer.Start();Check();
        }
        void Settings(Window owner){
            var box=new StackPanel{Margin=new Thickness(22)};
            var dlg=new Window{Owner=owner,Title="Neona • Туннель OpenAI",Width=470,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=box,FontSize=15};
            var input=new TextBox{Text=id,Padding=new Thickness(6)};
            var key=new PasswordBox{Padding=new Thickness(6)};
            var auto=new CheckBox{Content="Подключать при запуске Neona",IsChecked=active,Margin=new Thickness(0,12,0,0)};
            Action<string,Action> button=(title,fn)=>{
                var b=new Button{Content=title,Padding=new Thickness(7),Margin=new Thickness(0,6,0,0)};
                b.Click+=(s,e)=>{try{fn();}catch{MessageBox.Show(dlg,"Операция не удалась. Проверьте доступ к профилю Windows и настройки.");}};
                box.Children.Add(b);
            };
            box.Children.Add(new TextBlock{Text="Разрешённые группы вкладок станут доступны через MCP. Используйте свой туннель. Ключ хранится в зашифрованном виде в вашем профиле Windows.",TextWrapping=TextWrapping.Wrap});
            button("1. Создать туннель в OpenAI ↗",()=>Process.Start("https://platform.openai.com/settings/organization/tunnels"));
            box.Children.Add(new TextBlock{Text="Tunnel ID (tunnel_…)"});
            box.Children.Add(input);
            button("2. Получить Runtime API key ↗",()=>Process.Start("https://platform.openai.com/settings/organization/api-keys"));
            box.Children.Add(new TextBlock{Text="Ключ (оставьте пустым, чтобы сохранить прежний)"});
            box.Children.Add(key);box.Children.Add(auto);box.Children.Add(status);
            button("Сохранить и подключить",()=>{
                string name=input.Text.Trim(),secret=key.Password.Trim();
                if(secret==""&&name==id&&File.Exists(Profile))secret=Read()[1];
                if(!Regex.IsMatch(name,@"^tunnel_[a-zA-Z0-9_-]+$")||secret.Length==0||Regex.IsMatch(secret,@"\s")){
                    MessageBox.Show(dlg,"Проверьте Tunnel ID и Runtime API key.");return;
                }
                Save(name,secret,auto.IsChecked==true);key.Clear();Stop();id=name;active=true;retry=DateTime.MinValue;Check();
            });
            button("Отключить и выключить автозапуск",()=>{
                if(File.Exists(Profile))Save(id,Read()[1],false);
                auto.IsChecked=false;Stop();Show("выкл.","Подключение остановлено.");
            });
            button("Удалить настройки с этого компьютера",()=>{
                Stop();File.Delete(Profile);input.Clear();key.Clear();id="";auto.IsChecked=false;Show("настроить","Профиль удалён.");
            });
            dlg.Closed+=(s,e)=>{box.Children.Remove(status);key.Clear();};
            dlg.ShowDialog();
        }
        void Save(string name,string secret,bool auto){
            Directory.CreateDirectory(dir);
            var temp=Profile+".new";
            File.WriteAllBytes(temp,ProtectedData.Protect(Encoding.UTF8.GetBytes(name+"\n"+secret+"\n"+(auto?"on":"off")),null,DataProtectionScope.CurrentUser));
            if(File.Exists(Profile))File.Replace(temp,Profile,null);else File.Move(temp,Profile);
        }
        static void End(Process proc){
            if(proc==null)return;
            try{if(!proc.HasExited){proc.Kill();proc.WaitForExit(1500);}}catch{}
            proc.Dispose();
        }
        void Reset(){End(client);client=null;End(server);server=null;failures=0;}
        void Stop(){active=false;Reset();}
        // Подтверждаем владельца IPv4 listener, не обращаясь к чужому приложению.
        [System.Runtime.InteropServices.DllImport("iphlpapi.dll")]
        static extern uint GetExtendedTcpTable(IntPtr table, ref int size, bool sort, int family, int kind, uint reserved);
        internal static bool OwnsListener(int pid,int port){
            int size=0;IntPtr p=IntPtr.Zero;
            try{
                if(pid<=0||GetExtendedTcpTable(p,ref size,false,2,3,0)!=122||size<4||size>16777216)return false;
                p=System.Runtime.InteropServices.Marshal.AllocHGlobal(size);
                if(GetExtendedTcpTable(p,ref size,false,2,3,0)!=0)return false;
                int count=System.Runtime.InteropServices.Marshal.ReadInt32(p);
                if(count<0||count>(size-4)/24)return false;
                for(int i=0;i<count;i++){
                    int off=4+i*24;
                    if(System.Runtime.InteropServices.Marshal.ReadInt32(p,off+4)==0x0100007f&&
                        (System.Runtime.InteropServices.Marshal.ReadByte(p,off+8)*256+System.Runtime.InteropServices.Marshal.ReadByte(p,off+9))==port&&
                        System.Runtime.InteropServices.Marshal.ReadInt32(p,off+20)==pid)return true;
                }
            }catch{}finally{if(p!=IntPtr.Zero)System.Runtime.InteropServices.Marshal.FreeHGlobal(p);}
            return false;
        }
        internal static Process localServer;
        internal static bool Local(int port){
            try{var p=localServer;return p!=null&&!p.HasExited&&OwnsListener(p.Id,port);}catch{return false;}
        }
        static bool Ready(int pid){
            try{
                if(!Local(18787)||!OwnsListener(pid,18083))return false;
                Func<string,string> get=path=>{
                    var req=System.Net.WebRequest.Create("http://127.0.0.1:18083/"+path);
                    req.Proxy=null;req.Timeout=2000;((System.Net.HttpWebRequest)req).AllowAutoRedirect=false;
                    using(var res=req.GetResponse())
                    {if(((System.Net.HttpWebResponse)res).StatusCode!=System.Net.HttpStatusCode.OK)throw new IOException();using(var reader=new StreamReader(res.GetResponseStream()))return reader.ReadToEnd();}
                };
                get("readyz");
                var m=Regex.Match(get("metrics"),@"(?m)^\w*commands_poll_last_successful_timestamp_seconds(?:\{[^}]*\})?\s+([0-9.eE+-]+)");
                double ts=double.Parse(m.Groups[1].Value,System.Globalization.CultureInfo.InvariantCulture);
                return Math.Abs((DateTime.UtcNow-new DateTime(1970,1,1)).TotalSeconds-ts)<150;
            }catch{return false;}
        }
        async void Check(){
            if(busy||!active||DateTime.UtcNow<retry)return;
            busy=true;
            try{
                if(server==null){
                    nonce=Guid.NewGuid().ToString("N");
                    var si=new ProcessStartInfo(Bundle(@"runtime\python.exe"),"-I -B server.py "+nonce){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Bundle("."),RedirectStandardInput=true};
                    server=Process.Start(si);localServer=server;started=DateTime.UtcNow;
                    Show("запуск","Запускаю локальный MCP на 127.0.0.1:18787…");return;
                }
                if(server.HasExited)throw new IOException();
                if(client==null){
                    var flag=Path.Combine(dir,nonce);
                    if(!File.Exists(flag)){if((DateTime.UtcNow-started).TotalSeconds>25)throw new IOException();return;}
                    File.Delete(flag);
                    var info=new ProcessStartInfo(Bundle(@"tunnel\tunnel-client-runtime.exe"),"run --control-plane.api-key env:CONTROL_PLANE_API_KEY --control-plane.tunnel-id "+id+" --mcp.server-url http://127.0.0.1:18787/mcp --health.listen-addr 127.0.0.1:18083"){WorkingDirectory=dir,UseShellExecute=false,CreateNoWindow=true};
                    info.EnvironmentVariables.Clear();
                    foreach(var name in new[]{"SystemRoot","TEMP","TMP","USERPROFILE","LOCALAPPDATA","APPDATA","PATH"})info.EnvironmentVariables[name]=Environment.GetEnvironmentVariable(name);
                    info.EnvironmentVariables["CONTROL_PLANE_API_KEY"]=Read()[1];
                    client=Process.Start(info);started=DateTime.UtcNow;Show("ждём","MCP запущен. Жду ответа OpenAI…");return;
                }
                if(client.HasExited)throw new IOException();
                var current=client;int pid=current.Id;
                bool ok=await Task.Run(()=>Ready(pid));
                if(current!=client)return;if(current.HasExited||server.HasExited)throw new IOException();
                if(ok){failures=0;Show("онлайн","OpenAI отвечает. MCP работает на 127.0.0.1:18787.");}
                else{
                    Show("ждём","Нет подтверждения от OpenAI. Проверьте сеть, ID и ключ.");
                    if((DateTime.UtcNow-started).TotalSeconds>70&&++failures>=3)throw new IOException();
                }
            }catch{
                Reset();retry=DateTime.UtcNow.AddSeconds(20);
                Show("повтор","Проверьте ID, ключ, файлы и порты 18787 и 18083. Повтор через 20 секунд.");
            }finally{busy=false;}
        }
    }
}
