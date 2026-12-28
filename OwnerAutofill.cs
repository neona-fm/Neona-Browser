// Owner-only common password UI. No MCP operation exposes the vault, suggestions or captured values.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;

internal static class NeonaAutofill682 {
    // Shared form recognition matches the narrow manual fill policy. Password values
    // are never returned by Probe. The optional login hint is held only in the owner UI process.
    private const string Form682=@"const visible=e=>e&&e.isConnected&&!e.disabled&&!e.readOnly&&e.getClientRects().length&&getComputedStyle(e).visibility==='visible'&&!e.closest('[hidden],[aria-hidden=true]');
const all=[...document.querySelectorAll('input')].filter(visible);
const ps=all.filter(e=>e.type==='password');
if(ps.length>1||ps.some(e=>e.autocomplete==='new-password'||e.autocomplete==='one-time-code')||/(?:^|\/)(?:signup|sign-up|register|reset-password|new-password)(?:\/|$)/i.test(location.pathname))return null;
const p=ps.length===1?ps[0]:null;
const us=all.filter(e=>['text','email','tel'].includes(e.type)&&(['username','email'].includes(e.autocomplete)||e.type==='email'||/^(email|username|user_name|login|loginfmt|identifier|account|phone|phoneNumber)$/i.test(e.name||e.id)));
const candidates=p&&p.form?us.filter(e=>e.form===p.form):us;
if(candidates.length>1)return null;
const u=candidates.length===1?candidates[0]:null;
if(!p&&(!u||!(u.autocomplete==='username'||/^(login|loginfmt|identifier|username|user_name)$/i.test(u.name||u.id)||/(?:^|\/)(?:auth|oauth|login|log-in|signin|sign-in|authorize|identifier|challenge)(?:[\/_-]|$)/i.test(location.pathname))))return null;
if(!p&&!u)return null;
for(const f of [u,p].filter(Boolean)){
 if(f.form&&f.form.getAttribute('action')){let a;try{a=new URL(f.form.getAttribute('action'),location.href)}catch{return null}
 if(a.origin!==location.origin||a.protocol!=='https:')return null;}
}";
    internal static readonly string ProbeJs="(()=>{if(window.top!==window||location.protocol!=='https:'||document.readyState==='loading')return null;"+Form682+@"
const a=document.activeElement,kind=a===u&&u?'login':a===p&&p?'password':'none';
const rect=(kind==='login'?u:kind==='password'?p:null)?.getBoundingClientRect();
return {kind,hasPassword:!!p,passwordSet:!!p&&p.value.length>0,loginHint:kind==='login'&&document.hasFocus()&&u.value.length<=512?u.value:'',focused:document.hasFocus(),x:rect?rect.left:0,y:rect?rect.bottom:0};
})()";
    // Called only by the explicit owner native 'Save' button. No clipboard or page callback.
    internal static readonly string CaptureJs="(a=>{if(window.top!==window||location.protocol!=='https:'||location.origin!==a.origin||location.href!==a.url)return null;"+Form682+@"
if(!p||!p.value||p.value.length>4096)return null;
return {login:u&&u.value.length<=512?u.value:'',secret:p.value};
})(__ARGS__)";
}
public sealed partial class NeonaCommunicationHost {
    private DispatcherTimer vaultTimer682;
    private Popup vaultPopup682;
    private StackPanel vaultPopupList682;
    private bool vaultProbeBusy682;
    private string vaultPopupKey682="",vaultDismissed682="";
    private sealed class VaultHint682 {public string Origin,Login;public DateTime Until;}
    private readonly Dictionary<string,VaultHint682> vaultHints682=new Dictionary<string,VaultHint682>();
    private readonly Dictionary<string,VaultHint682> vaultNext682=new Dictionary<string,VaultHint682>();
    private void SetupOwnerAutofill682(StackPanel panel) {
        vaultPopupList682=new StackPanel{Margin=new Thickness(7)};
        var box=new Border{Child=vaultPopupList682,Background=Brushes.White,BorderBrush=new SolidColorBrush(Color.FromRgb(46,102,157)),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(5),Padding=new Thickness(3),MinWidth=248,MaxWidth=340};
        vaultPopup682=new Popup{AllowsTransparency=true,StaysOpen=true,Placement=PlacementMode.RelativePoint,Child=box};
        System.Windows.Automation.AutomationProperties.SetAutomationId(box,"NeonaCommonPasswordPopup682");
        vaultTimer682=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(500)};
        vaultTimer682.Tick+=async(o,e)=>{if(vaultProbeBusy682)return;vaultProbeBusy682=true;try{await PollVault682();}catch{HideVaultPopup682(false);}finally{vaultProbeBusy682=false;}};
        window.Closed+=(o,e)=>{vaultTimer682.Stop();HideVaultPopup682(false);vaultHints682.Clear();vaultNext682.Clear();};
        vaultTimer682.Start();
    }
    private void HideVaultPopup682(bool dismiss){
        if(dismiss)vaultDismissed682=vaultPopupKey682;
        if(vaultPopup682!=null)vaultPopup682.IsOpen=false;
        if(vaultPopupList682!=null)vaultPopupList682.Children.Clear();
        vaultPopupKey682="";
    }
    private static bool Flag682(Dictionary<string,object> d,string key){object v;return d!=null&&d.TryGetValue(key,out v)&&v is bool&&(bool)v;}
    private static double Coord682(Dictionary<string,object> d,string key){object v;try{if(d.TryGetValue(key,out v))return Convert.ToDouble(v);}catch{}return 0;}
    private static string Str682(Dictionary<string,object> d,string key){object v;return d!=null&&d.TryGetValue(key,out v)?v as string??"":"";}
    private void PruneVaultHints682(){
        foreach(var map in new[]{vaultHints682,vaultNext682})foreach(var tid in map.Keys.Where(x=>map[x].Until<DateTime.UtcNow||!publicAgentTabs.Values.Any(t=>t.Id==x)).ToArray())map.Remove(tid);
    }
    private async Task PollVault682(){
        if(stopping||vaultPopup682==null||vaultModal678||!OwnerUiAllowed()){HideVaultPopup682(false);return;}
        if(vaultPopup682.IsOpen&&vaultPopup682.Child.IsMouseOver)return;
        if(vaultBridgeActive678!=0)return;
        var tab=SelectedOrdinaryTab();if(tab==null||tab.View==null||tab.View.CoreWebView2==null){HideVaultPopup682(false);return;}
        var core=tab.View.CoreWebView2;long epoch=tab.NavigationEpoch;string uri=core.Source,origin=NeonaVault678.Origin(uri);
        if(!VaultTabValid678(tab,core,epoch,uri)){HideVaultPopup682(false);return;}
        PruneVaultHints682();
        foreach(var map in new[]{vaultHints682,vaultNext682}){VaultHint682 hint;if(map.TryGetValue(tab.Id,out hint)&&hint.Origin!=origin)map.Remove(tab.Id);}
        var probe=core.ExecuteScriptAsync(NeonaAutofill682.ProbeJs);
        if(await Task.WhenAny(probe,Task.Delay(900))!=probe){HideVaultPopup682(false);return;}
        if(!VaultTabValid678(tab,core,epoch,uri)){HideVaultPopup682(false);return;}
        Dictionary<string,object>d=null;
        try{d=json.Deserialize<Dictionary<string,object>>(await probe);}catch{}
        if(d==null||!Flag682(d,"focused")){HideVaultPopup682(false);vaultDismissed682="";return;}
        string kind=Str682(d,"kind"),loginHint=Str682(d,"loginHint");
        bool hasPassword=Flag682(d,"hasPassword"),passwordSet=Flag682(d,"passwordSet");
        if(kind=="login"&&!String.IsNullOrWhiteSpace(loginHint))vaultHints682[tab.Id]=new VaultHint682{Origin=origin,Login=loginHint.Trim(),Until=DateTime.UtcNow.AddMinutes(5)};
        VaultHint682 next;
        if(hasPassword&&!passwordSet&&vaultNext682.TryGetValue(tab.Id,out next)&&next.Origin==origin&&next.Until>DateTime.UtcNow){
            vaultNext682.Remove(tab.Id);HideVaultPopup682(false);
            await FillOwnerAccount682(tab,core,epoch,uri,origin,next.Login,true);return;
        }
        if(kind!="login"&&kind!="password"){HideVaultPopup682(false);vaultDismissed682="";return;}
        // Stable key: do not reopen on every poll/keystroke.
        string key=tab.Id+"|"+epoch+"|"+kind+"|"+passwordSet;
        if(vaultPopup682.IsOpen&&vaultPopupKey682==key||vaultDismissed682==key)return;
        List<string> accounts;
        try{accounts=NeonaVault678.ForOrigin(NeonaVault678.Load(NeonaVault678.OwnerPath()),origin).Select(x=>x.Login).ToList();}
        catch{HideVaultPopup682(false);return;}
        bool offerSave=nativePasswordSave677&&passwordSet&&hasPassword;
        if(accounts.Count==0&&!offerSave){HideVaultPopup682(false);return;}
        HideVaultPopup682(false);vaultPopupKey682=key;
        vaultPopupList682.Children.Add(new TextBlock{Text="Общие пароли · "+new Uri(origin).Host,FontWeight=FontWeights.SemiBold,Foreground=Brushes.Black,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(3,2,3,7)});
        foreach(string account in accounts.Take(8)){
            string picked=account;
            var button=new Button{Content=new TextBlock{Text=picked,TextTrimming=TextTrimming.CharacterEllipsis,MaxWidth=290},HorizontalContentAlignment=HorizontalAlignment.Left,Margin=new Thickness(1,2,1,2),Padding=new Thickness(7,4,7,4)};
            button.Click+=async(o,e)=>{HideVaultPopup682(true);await RunUiWork(()=>FillOwnerAccount682(tab,core,epoch,uri,origin,picked,false));};
            vaultPopupList682.Children.Add(button);
        }
        if(offerSave){
            var save=new Button{Content="Сохранить в общие пароли",Margin=new Thickness(1,5,1,2),Padding=new Thickness(7,4,7,4)};
            save.Click+=async(o,e)=>{HideVaultPopup682(true);await RunUiWork(()=>SaveOwnerAccount682(tab,core,epoch,uri,origin));};
            vaultPopupList682.Children.Add(save);
        }
        var dismiss=new Button{Content="Не сейчас",HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(1,4,1,1)};
        dismiss.Click+=(o,e)=>HideVaultPopup682(true);vaultPopupList682.Children.Add(dismiss);
        vaultPopup682.PlacementTarget=tab.View;
        double zoom=tab.View.ZoomFactor;
        vaultPopup682.HorizontalOffset=Math.Max(0,Math.Min(Coord682(d,"x")*zoom,tab.View.ActualWidth-255));
        vaultPopup682.VerticalOffset=Math.Max(0,Coord682(d,"y")*zoom+2);
        vaultPopup682.IsOpen=true;
    }
    private async Task FillOwnerAccount682(PublicAgentTab tab,CoreWebView2 core,long epoch,string uri,string origin,string login,bool passwordStage){
        if(vaultBridgeActive678!=0||vaultModal678||!VaultTabValid678(tab,core,epoch,uri)||NeonaVault678.Origin(uri)!=origin)return;
        vaultModalTab678=tab.Id;vaultModal678=true;bool prior=vaultProtected678.ContainsKey(tab.Id);
        try{
            var entry=NeonaVault678.ForOrigin(NeonaVault678.Load(NeonaVault678.OwnerPath()),origin).SingleOrDefault(x=>x.Login==login);
            if(entry==null)return;
            VaultProtect678(tab,core);
            var p=core.ExecuteScriptAsync(NeonaAutofill682.ProbeJs);
            if(await Task.WhenAny(p,Task.Delay(900))!=p)return;
            var metadata=json.Deserialize<Dictionary<string,object>>(await p);
            if(metadata==null||!VaultTabValid678(tab,core,epoch,uri))return;
            bool needPassword=Flag682(metadata,"hasPassword");
            if(passwordStage&&!needPassword)return;
            string raw=await core.ExecuteScriptAsync(NeonaVault678.FillJs.Replace("__ARGS__",json.Serialize(new{origin,url=uri,login=entry.Login,secret=needPassword?entry.Secret:""})));
            string result=json.Deserialize<string>(raw);
            if(result=="login_filled"){
                if(!prior)vaultProtected678.Remove(tab.Id);
                vaultHints682[tab.Id]=new VaultHint682{Origin=origin,Login=login,Until=DateTime.UtcNow.AddMinutes(5)};
                if(!passwordStage)vaultNext682[tab.Id]=new VaultHint682{Origin=origin,Login=login,Until=DateTime.UtcNow.AddMinutes(5)};
            }else if(result=="password_filled"){
                vaultNext682.Remove(tab.Id);VaultNotice678("Пароль подставлен. Подтвердите вход.");
            }else{
                if(!prior&&new[]{"wrong_origin","ambiguous_password","ambiguous_form","password_already_present","unsafe_form"}.Contains(result))vaultProtected678.Remove(tab.Id);
                VaultNotice678("Подстановка не подтверждена; можно открыть «Общие пароли».");
            }
        }catch{VaultNotice678("Подстановка не подтверждена.");}
        finally{vaultModal678=false;vaultModalTab678=null;}
    }
    private string AskLogin682(string origin,string suggested){
        var box=new Window{Owner=window,Title="Сохранить общий пароль",Width=430,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false};
        var p=new StackPanel{Margin=new Thickness(15)};
        p.Children.Add(new TextBlock{Text="Логин для сайта "+origin,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,8)});
        var input=new TextBox{Text=suggested??"",MaxLength=512,Margin=new Thickness(0,0,0,8),Padding=new Thickness(5)};p.Children.Add(input);
        var row=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
        var save=new Button{Content="Сохранить",MinWidth=90,IsDefault=true,Margin=new Thickness(0,0,6,0)};
        save.Click+=(o,e)=>{if(!String.IsNullOrWhiteSpace(input.Text))box.DialogResult=true;};
        row.Children.Add(save);row.Children.Add(new Button{Content="Отмена",MinWidth=80,IsCancel=true});
        p.Children.Add(row);box.Content=p;box.Loaded+=(o,e)=>input.Focus();
        return box.ShowDialog()==true?input.Text.Trim():null;
    }
    private async Task SaveOwnerAccount682(PublicAgentTab tab,CoreWebView2 core,long epoch,string uri,string origin){
        if(!nativePasswordSave677||vaultBridgeActive678!=0||vaultModal678||!VaultTabValid678(tab,core,epoch,uri)||NeonaVault678.Origin(uri)!=origin)return;
        vaultModalTab678=tab.Id;vaultModal678=true;
        try{
            // The owner clicked the native Save suggestion; only now read the exact form.
            VaultProtect678(tab,core);
            var capture=core.ExecuteScriptAsync(NeonaAutofill682.CaptureJs.Replace("__ARGS__",json.Serialize(new{origin,url=uri})));
            if(await Task.WhenAny(capture,Task.Delay(1800))!=capture)return;
            string raw=await capture;
            var data=json.Deserialize<Dictionary<string,object>>(raw);raw=null;
            if(data==null||!VaultTabValid678(tab,core,epoch,uri))return;
            string login=Str682(data,"login").Trim(),secret=Str682(data,"secret");data.Clear();
            if(String.IsNullOrWhiteSpace(login)){
                VaultHint682 hint;
                string suggestion=vaultHints682.TryGetValue(tab.Id,out hint)&&hint.Origin==origin?hint.Login:"";
                login=AskLogin682(origin,suggestion);
                if(String.IsNullOrWhiteSpace(login)||!VaultTabValid678(tab,core,epoch,uri))return;
            }
            if(String.IsNullOrEmpty(secret))return;
            var path=NeonaVault678.OwnerPath();var entries=NeonaVault678.Load(path);var previous=NeonaVault678.ForOrigin(entries,origin).FirstOrDefault(x=>x.Login==login);
            if(previous!=null&&previous.Secret!=secret&&MessageBox.Show(window,"Обновить общий пароль выбранного аккаунта?","Общие пароли",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
            if(!VaultTabValid678(tab,core,epoch,uri))return;
            NeonaVault678.Upsert(entries,origin,login,secret);NeonaVault678.Save(path,entries);secret=null;
            VaultNotice678("Пароль сохранён в общем менеджере.");vaultNext682.Remove(tab.Id);
        }catch{VaultNotice678("Общий пароль не сохранён. Прежние записи не изменены.");}
        finally{vaultModal678=false;vaultModalTab678=null;}
    }
}
