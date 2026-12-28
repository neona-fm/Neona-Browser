// Neona Browser owner-only shared credential vault. No bridge/API access or automatic form capture.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;

internal static class NeonaVault678
{
    internal sealed class Entry {
        public string Origin {get;set;}
        public string Login {get;set;}
        public string Secret {get;set;}
    }
    private static readonly byte[] Entropy=Encoding.UTF8.GetBytes("Neona Browser / owner shared vault / v1");
    private static JavaScriptSerializer Serializer(){return new JavaScriptSerializer{MaxJsonLength=2*1024*1024};}
    internal static string Origin(string address) {
        Uri u;
        if(!Uri.TryCreate(address,UriKind.Absolute,out u)||u.Scheme!="https"||!u.IsDefaultPort||u.UserInfo.Length!=0||String.IsNullOrEmpty(u.IdnHost)||u.HostNameType!=UriHostNameType.Dns)return null;
        return "https://"+u.IdnHost.ToLowerInvariant();
    }
    internal static string OwnerPath() {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NeonaBrowser","PublicOwnerVault-v1.bin");
    }
    private static bool Valid(Entry e) {
        return e!=null&&e.Origin!=null&&Origin(e.Origin)==e.Origin
            &&!String.IsNullOrWhiteSpace(e.Login)&&e.Login.Length<=512&&!String.IsNullOrEmpty(e.Secret)&&e.Secret.Length<=4096;
    }
    internal static List<Entry> Load(string path) {
        if(!File.Exists(path))return new List<Entry>();
        if(new FileInfo(path).Length>4*1024*1024)throw new IOException("vault_size");
        byte[] cipher=File.ReadAllBytes(path),plain=null;
        try{
            plain=ProtectedData.Unprotect(cipher,Entropy,DataProtectionScope.CurrentUser);
            var list=Serializer().Deserialize<List<Entry>>(new UTF8Encoding(false,true).GetString(plain));
            if(list==null||list.Count>1000||list.Any(e=>!Valid(e))||list.GroupBy(e=>e.Origin+"\n"+e.Login,StringComparer.Ordinal).Any(g=>g.Count()!=1))throw new IOException("vault_invalid");
            return list;
        }finally{if(plain!=null)Array.Clear(plain,0,plain.Length);Array.Clear(cipher,0,cipher.Length);}
    }
    internal static void Save(string path,List<Entry> values) {
        if(values==null||values.Count>1000||values.Any(e=>!Valid(e)))throw new IOException("vault_invalid");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        byte[] plain=Encoding.UTF8.GetBytes(Serializer().Serialize(values)),cipher=null;
        string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            cipher=ProtectedData.Protect(plain,Entropy,DataProtectionScope.CurrentUser);
            using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Write(cipher,0,cipher.Length);f.Flush(true);}
            if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
        }finally{
            Array.Clear(plain,0,plain.Length);if(cipher!=null)Array.Clear(cipher,0,cipher.Length);
            try{if(File.Exists(tmp))File.Delete(tmp);}catch{}
        }
    }
    internal static List<Entry> ForOrigin(List<Entry> entries,string origin) {
        if(Origin(origin)!=origin||origin==null)return new List<Entry>();
        return entries.Where(e=>String.Equals(e.Origin,origin,StringComparison.Ordinal)).OrderBy(e=>e.Login,StringComparer.OrdinalIgnoreCase).ToList();
    }
    internal static void Upsert(List<Entry> entries,string origin,string login,string secret) {
        var next=new Entry{Origin=origin,Login=login,Secret=secret};
        if(!Valid(next))throw new ArgumentException("invalid_credential");
        entries.RemoveAll(e=>e.Origin==origin&&e.Login==login);
        entries.Add(next);
    }
    internal static void Remove(List<Entry> entries,string origin,string login) {
        entries.RemoveAll(e=>e.Origin==origin&&e.Login==login);
    }
    // Only public fixture values may be used here; no production vault read.
    private static string SelfTest678() {
        string path=Path.Combine(Path.GetTempPath(),"NeonaVault678-QA-"+Guid.NewGuid().ToString("N"),"fixture.bin");
        try{
            const string o="https://login.example.test",other="https://other.example.test";
            const string p="QA_ONLY_678_SECRET_a3b17";
            if(Origin(o+"/login?q=1")!=o||Origin("https://LOGIN.example.test:443/login")!=o||Origin("http://login.example.test")!=null||Origin("https://login.example.test:444")!=null||Origin("https://login.example.test@evil.example.test")!=null)return "origin";
            var a=Load(path);Upsert(a,o,"QA_ONE",p);Upsert(a,o,"QA_TWO","QA2");Upsert(a,other,"QA_ONE","OTHER");Save(path,a);
            if(Encoding.UTF8.GetString(File.ReadAllBytes(path)).Contains(p))return "plaintext";
            var b=Load(path);var group1=ForOrigin(b,o);var group2=ForOrigin(Load(path),o);
            if(group1.Count!=2||group2.Count!=2||group1[0].Secret!=p||group2[0].Secret!=p||ForOrigin(b,"https://login.example.test.evil.test").Count!=0)return "group_or_domain";
            Upsert(b,o,"QA_ONE","UPDATED");Remove(b,o,"QA_TWO");Save(path,b);
            var c=Load(path);if(ForOrigin(c,o).Count!=1||ForOrigin(c,o)[0].Secret!="UPDATED"||ForOrigin(c,other).Count!=1)return "update_or_delete";
            var damaged=File.ReadAllBytes(path);damaged[damaged.Length/2]^=127;File.WriteAllBytes(path,damaged);
            bool rejected=false;try{Load(path);}catch{rejected=true;}if(!rejected)return "tamper";
            return "PASS";
        }catch{return "exception";}
        finally{try{Directory.Delete(Path.GetDirectoryName(path),true);}catch{}}
    }
    internal const string FillJs=@"(a=>{
      if(window.top!==window||location.protocol!=='https:'||location.origin!==a.origin||location.href!==a.url)return 'wrong_origin';
      const visible=e=>e&&e.isConnected&&!e.disabled&&!e.readOnly&&e.getClientRects().length&&getComputedStyle(e).visibility==='visible'&&!e.closest('[hidden],[aria-hidden=true]');
      const all=[...document.querySelectorAll('input')].filter(visible);
      const anyPass=all.filter(e=>e.type==='password');
      if(anyPass.some(e=>e.autocomplete==='new-password')||anyPass.length>1)return 'ambiguous_password';
      const pass=anyPass.length===1?anyPass[0]:null;
      const users=all.filter(e=>['text','email','tel'].includes(e.type)&&(
        ['username','email'].includes(e.autocomplete)||e.type==='email'||/^(email|username|user_name|login|loginfmt|identifier|account|phone|phoneNumber)$/i.test(e.name||e.id)));
      const candidates=pass&&pass.form?users.filter(e=>e.form===pass.form):users;
      const user=candidates.length===1?candidates[0]:null;
      if(candidates.length>1||(!pass&&!user))return 'ambiguous_form';
      if(pass&&pass.value)return 'password_already_present';
      if(pass&&!a.secret)return 'missing_password';
      for(const field of [user,pass].filter(Boolean)){
        if(field.form&&field.form.getAttribute('action')){
          let u;try{u=new URL(field.form.getAttribute('action'),location.href)}catch{return 'unsafe_form'}
          if(u.origin!==location.origin||u.protocol!=='https:')return 'unsafe_form';
        }
      }
      const set=Object.getOwnPropertyDescriptor(HTMLInputElement.prototype,'value').set;
      if(location.href!==a.url||!visible(user||pass)||pass&&!visible(pass))return 'changed';
      if(user)set.call(user,a.login);
      if(pass){pass.setAttribute('data-neona-vault-protected','1');set.call(pass,a.secret);}
      const matched=(!user||user.value===a.login)&&(!pass||pass.value===a.secret);
      if(!matched)return 'not_filled';
      for(const field of [user,pass].filter(Boolean)){
        if(location.href!==a.url||!field.isConnected)return 'changed';
        field.dispatchEvent(new Event('input',{bubbles:true,composed:true}));
        field.dispatchEvent(new Event('change',{bubbles:true}));
      }
      return pass?'password_filled':'login_filled';
    })(__ARGS__)";
    // Deliberately never returns field contents.
    internal const string NoAuthJs=@"(()=>document.readyState==='complete'&&![...document.querySelectorAll('input[data-neona-vault-protected],input[type=password],input[autocomplete*=password i],input[name*=password i],input[id*=password i],input[name*=passwd i]')].some(e=>typeof e.value==='string'&&e.value.length>0))()";
}

public sealed partial class NeonaCommunicationHost
{
    private bool vaultModal678;
    private string vaultModalTab678;
    private int vaultBridgeActive678;
    private readonly Dictionary<string,string> vaultProtected678=new Dictionary<string,string>(StringComparer.Ordinal);
    private Button vaultButton678;
    private void SetupOwnerVault678(StackPanel panel){
        vaultButton678=new NeonaButton617{Content="🔑 Общие пароли",Margin=new Thickness(1,2,1,1),ToolTip="Общее защищённое хранилище для обычных групп. Выберите страницу входа и аккаунт. Авторизации групп остаются раздельными."};
        System.Windows.Automation.AutomationProperties.SetAutomationId(vaultButton678,"NeonaSharedVault678");
        vaultButton678.Click+=async (o,e)=>await RunUiWork(async()=>await ShowOwnerVault678());
        panel.Children.Add(vaultButton678);
    }
    private bool VaultTabValid678(PublicAgentTab t,CoreWebView2 core,long epoch,string address){
        AgentWorkspace w;
        return PasswordProduction677()&&OwnerUiAllowed()&&t!=null&&core!=null&&OwnerTabStillPresent(t)&&SelectedOrdinaryTab()==t
          &&t.Manual&&t.OwnerPersistent&&!t.PopupPending&&!t.PopupBlankAllowed&&t.State=="loaded"&&!t.View.CoreWebView2.Profile.IsInPrivateModeEnabled
          &&t.View.CoreWebView2==core&&core.Profile.ProfileName==OwnerGroupProfile(t.Workspace)
          &&t.NavigationEpoch==epoch&&core.Source==address&&NeonaVault678.Origin(address)!=null
          &&agentWorkspaces.TryGetValue(t.Workspace,out w)&&!w.Busy&&!w.Closed&&!agentRunning.Contains(t.Key)&&!agentQuarantined.Contains(t.Key)
          &&(!agentQueues.ContainsKey(t.Key)||agentQueues[t.Key].Count==0);
    }
    private void VaultNotice678(string msg){if(ownerAddressStatus!=null)ownerAddressStatus.Text=msg;}
    private async Task<Dictionary<string,object>> VaultBridgeGuard678(string id,string op,Dictionary<string,object> cmd){
        foreach(var stale in vaultProtected678.Keys.Where(id2=>!publicAgentTabs.Values.Any(t=>t.Id==id2)).ToArray())vaultProtected678.Remove(stale);
        string tid=AgentString(cmd,"tab_id");
        if(String.IsNullOrEmpty(tid))return null;
        bool ownerEntering=vaultModal678&&vaultModalTab678==tid;
        if(!ownerEntering&&!vaultProtected678.ContainsKey(tid))return null;
        if(!ownerEntering){
            var t=publicAgentTabs.Values.FirstOrDefault(x=>x.Id==tid);
            if(t!=null&&t.View!=null&&t.View.CoreWebView2!=null){
                var core=t.View.CoreWebView2;string address=core.Source;long epoch=t.NavigationEpoch;
                try{
                    var check=core.ExecuteScriptAsync(NeonaVault678.NoAuthJs);
                    if(await Task.WhenAny(check,Task.Delay(1000))==check&&await check=="true"&&OwnerTabStillPresent(t)&&t.View.CoreWebView2==core&&core.Source==address&&t.NavigationEpoch==epoch){
                        vaultProtected678.Remove(tid);return null;
                    }
                }catch{}
            }
        }
        // Only the specific tab with a credential dialog or a nonempty password field is protected.
        return new Dictionary<string,object>{{"id",id},{"ok",false},{"error","owner_login_protected"},{"action_performed",false},{"retry_safe",false},{"hint","Владелец вводит пароль в этой вкладке. Дождитесь окончания входа; доступ возобновится автоматически. Остальные вкладки доступны."}};
    }
    private void VaultProtect678(PublicAgentTab t, CoreWebView2 core){
        if(vaultProtected678.ContainsKey(t.Id))return;
        vaultProtected678[t.Id]=t.Workspace;
        // Release automatically on completed navigation or a later guarded read when no credential remains in the document.
        core.NavigationCompleted+=async(o,e)=>{
            if(!vaultProtected678.ContainsKey(t.Id)||!e.IsSuccess||stopping||!OwnerTabStillPresent(t)||t.View.CoreWebView2!=core )return;
            string addr=core.Source;long epoch=t.NavigationEpoch;
            try{
                if(NeonaVault678.Origin(addr)!=null&&await core.ExecuteScriptAsync(NeonaVault678.NoAuthJs)=="true"&&core.Source==addr&&t.NavigationEpoch==epoch){
                    vaultProtected678.Remove(t.Id);
                    VaultNotice678("Вход завершён; агент может продолжать работу.");
                }
            }catch{}
        };
    }
    private async Task ShowOwnerVault678(){
        if(vaultModal678||!PasswordProduction677()||!OwnerUiAllowed())return;
        if(vaultBridgeActive678!=0){VaultNotice678("Дождитесь завершения текущего действия агента.");return;}
        var tab=SelectedOrdinaryTab();
        if(tab==null||tab.View==null||tab.View.CoreWebView2==null){VaultNotice678("Откройте страницу входа в обычной группе вкладок.");return;}
        var core=tab.View.CoreWebView2;long epoch=tab.NavigationEpoch;string address=core.Source,origin=NeonaVault678.Origin(address);
        if(!VaultTabValid678(tab,core,epoch,address)){VaultNotice678("Выберите готовую вкладку с защищённым HTTPS-сайтом.");return;}
        vaultModalTab678=tab.Id;vaultModal678=true;
        List<NeonaVault678.Entry> selectedEntries=null;NeonaVault678.Entry chosen=null;
        try{
            List<NeonaVault678.Entry> values;
            try{values=NeonaVault678.Load(NeonaVault678.OwnerPath());}catch{MessageBox.Show(window,"Хранилище не удалось открыть. Ничего не перезаписывается.","Общие пароли",MessageBoxButton.OK,MessageBoxImage.Warning);return;}
            selectedEntries=values;
            var dlg=new Window{Title="Общие пароли — Neona Browser",Owner=window,WindowStartupLocation=WindowStartupLocation.CenterOwner,Width=480,Height=440,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false};
            var p=new StackPanel{Margin=new Thickness(18)};
            p.Children.Add(new TextBlock{Text="Сайт: "+origin,FontWeight=FontWeights.Bold,TextWrapping=TextWrapping.Wrap});
            p.Children.Add(new TextBlock{Text="Выберите аккаунт для этого сайта или добавьте его вручную. Пароли не показываются и не передаются агентам.",Margin=new Thickness(0,8,0,8),TextWrapping=TextWrapping.Wrap});
            var list=new ComboBox{DisplayMemberPath="Login",Margin=new Thickness(0,0,0,8),MinHeight=28};
            p.Children.Add(list);
            var fill=new Button{Content="Подставить выбранный аккаунт",Margin=new Thickness(0,0,0,8),MinHeight=30};p.Children.Add(fill);
            p.Children.Add(new TextBlock{Text="Логин для добавления / обновления"});
            var login=new TextBox{MaxLength=512,Margin=new Thickness(0,3,0,8)};p.Children.Add(login);
            p.Children.Add(new TextBlock{Text="Пароль (введите самостоятельно)"});
            var password=new PasswordBox{MaxLength=4096,Margin=new Thickness(0,3,0,8)};p.Children.Add(password);
            var status=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,0)};p.Children.Add(status);
            var actions=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,7,0,0)};p.Children.Add(actions);
            var save=new Button{Content="Сохранить",MinWidth=95,Margin=new Thickness(0,0,7,0)};
            var delete=new Button{Content="Удалить выбранный",MinWidth=130,Margin=new Thickness(0,0,7,0)};
            var close=new Button{Content="Закрыть",IsCancel=true,MinWidth=85};
            actions.Children.Add(save);actions.Children.Add(delete);actions.Children.Add(close);
            Action<string> refresh=s=>{
                var items=NeonaVault678.ForOrigin(values,origin);
                list.ItemsSource=items;list.SelectedItem=items.FirstOrDefault(x=>x.Login==s)??items.FirstOrDefault();
                fill.IsEnabled=list.SelectedItem!=null;delete.IsEnabled=list.SelectedItem!=null;
            };
            list.SelectionChanged+=(o,e)=>{var x=list.SelectedItem as NeonaVault678.Entry;if(x!=null)login.Text=x.Login;password.Clear();fill.IsEnabled=x!=null;delete.IsEnabled=x!=null;};
            save.Click+=(o,e)=>{
                string name=login.Text.Trim(),secret=password.Password;
                try{
                    if(String.IsNullOrEmpty(name)||String.IsNullOrEmpty(secret)){status.Text="Введите логин и пароль.";return;}
                    if(values.Any(x=>x.Origin==origin&&x.Login==name)&&MessageBox.Show(dlg,"Заменить сохранённый пароль этого аккаунта?","Подтвердите",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
                    var copy=values.ToList();NeonaVault678.Upsert(copy,origin,name,secret);NeonaVault678.Save(NeonaVault678.OwnerPath(),copy);
                    values=copy;selectedEntries=values;password.Clear();refresh(name);status.Text="Сохранено в общем защищённом хранилище.";
                }catch{status.Text="Не удалось сохранить. Прежняя запись не изменена.";}
                finally{secret=null;}
            };
            delete.Click+=(o,e)=>{
                var entry=list.SelectedItem as NeonaVault678.Entry;
                if(entry==null||MessageBox.Show(dlg,"Удалить выбранную запись из общего менеджера?","Подтвердите",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
                try{var copy=values.ToList();NeonaVault678.Remove(copy,origin,entry.Login);NeonaVault678.Save(NeonaVault678.OwnerPath(),copy);values=copy;selectedEntries=values;refresh(null);status.Text="Запись удалена.";}
                catch{status.Text="Не удалось удалить; прежнее хранилище сохранено.";}
            };
            fill.Click+=(o,e)=>{chosen=list.SelectedItem as NeonaVault678.Entry;if(chosen!=null){password.Clear();dlg.DialogResult=true;}};
            dlg.Closed+=(o,e)=>password.Clear();
            dlg.Content=p;refresh(null);
            if(dlg.ShowDialog()!=true||chosen==null)return;
            await Task.Delay(100);
            if(!VaultTabValid678(tab,core,epoch,address)||chosen.Origin!=origin){VaultNotice678("Страница изменилась, подстановка отменена.");return;}
            bool priorProtection=vaultProtected678.ContainsKey(tab.Id);VaultProtect678(tab,core);
            string script=NeonaVault678.FillJs.Replace("__ARGS__",json.Serialize(new{origin=origin,url=address,login=chosen.Login,secret=chosen.Secret}));
            string raw;
            try{raw=await core.ExecuteScriptAsync(script);}finally{script=null;}
            string outcome=json.Deserialize<string>(raw);
            if(outcome=="password_filled"||outcome=="login_filled"){
                if(outcome=="login_filled"&&!priorProtection)vaultProtected678.Remove(tab.Id);
                VaultNotice678("Данные подставлены. Завершите вход самостоятельно.");
            }
            else{
                // Failed form detection before any mutation can unlock. An ambiguous change remains guarded.
                if(!priorProtection&&new[]{"wrong_origin","ambiguous_password","ambiguous_form","password_already_present","unsafe_form"}.Contains(outcome))vaultProtected678.Remove(tab.Id);
                VaultNotice678("Подстановка не подтверждена. Проверьте форму входа; автоматической отправки не было.");
            }
        }catch{VaultNotice678("Менеджер паролей: операция не подтверждена.");}
        finally{chosen=null;if(selectedEntries!=null)selectedEntries.Clear();vaultModal678=false;vaultModalTab678=null;}
    }
}
