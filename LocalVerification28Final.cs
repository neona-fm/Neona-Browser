// Narrow local verification transport, same existing browser instance.
// Local Windows account boundary + explicit provisioned capability. NOT OAuth.
using System;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using System.Web.Script.Serialization;

public sealed partial class NeonaCommunicationHost {
    private volatile bool localVerificationStopping;
    private NamedPipeServerStream localVerificationPipe;
    private readonly object localPipeLock=new object();
    private byte[] localPolicyDigest;
    private string localPolicyPath,localGroup,localTab,localUrl,localPipe,localSecretDigest,localGrantId;
    private long localExpires;
    private PublicAgentTab localBoundTab;
    private long localBoundEpoch,localBoundGrantEpoch=-1;
    private volatile bool localRevoked;
    private bool localBusy;
    private readonly HashSet<string> localSeen=new HashSet<string>();
    private static long LocalUnix(){return (long)(DateTime.UtcNow-new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc)).TotalSeconds;}
    private static string LocalHex(byte[] x){return BitConverter.ToString(x).Replace("-","").ToLowerInvariant();}
    private static byte[] LocalHash(byte[] x){using(var h=SHA256.Create())return h.ComputeHash(x);}
    private static bool LocalEqual(string a,string b){
        if(a==null||b==null||a.Length!=b.Length)return false;
        int n=0;for(int i=0;i<a.Length;i++)n|=a[i]^b[i];return n==0;
    }
    private static bool LocalId(string s,int n){return s!=null&&s.Length==n&&s.All(c=>(c>='a'&&c<='f')||(c>='0'&&c<='9'));}
    private byte[] LocalPolicyBytes(){
        var f=new FileInfo(localPolicyPath);
        if(!f.Exists||f.Length>8192||(f.Attributes&FileAttributes.ReparsePoint)!=0)throw new InvalidOperationException();
        for(var p=f.Directory;p!=null;p=p.Parent)if((p.Attributes&FileAttributes.ReparsePoint)!=0)throw new InvalidOperationException();
        return File.ReadAllBytes(localPolicyPath);
    }
    private bool LocalPolicyCurrent(){
        try{return !localVerificationStopping&&!localRevoked&&!stopping&&LocalUnix()<localExpires&&LocalEqual(LocalHex(LocalHash(LocalPolicyBytes())),LocalHex(localPolicyDigest));}
        catch{return false;}
    }
    private async Task StartLocalVerification(){
        if(!working||readonlyConnector||agentParallelTest||stopping)return;
        try{
            localPolicyPath=Path.Combine(root,"local-verification.json");
            if(!File.Exists(localPolicyPath))return; // deny by default
            byte[] data=LocalPolicyBytes();
            var p=json.Deserialize<Dictionary<string,object>>(new UTF8Encoding(false,true).GetString(data));
            if(p==null||p.Count!=8||!p.ContainsKey("approved")||!(p["approved"] is bool)||!(bool)p["approved"])return;
            localGroup=AgentString(p,"group");localTab=AgentString(p,"tab");localUrl=AgentString(p,"url");localPipe=AgentString(p,"pipe");localSecretDigest=AgentString(p,"secret_sha256");localGrantId=AgentString(p,"grant_id");
            if(!LocalId(localGrantId,32)||!LocalId(localGroup,32)||localTab==null||!localTab.StartsWith("ordinary:"+localGroup+":",StringComparison.Ordinal)||
               !LocalId(localTab.Substring(localTab.LastIndexOf(':')+1),32)||!LocalId(localPipe,32)||!LocalId(localSecretDigest,64))return;
            if(!p.ContainsKey("expires")||!(p["expires"] is int||p["expires"] is long))return;
            localExpires=Convert.ToInt64(p["expires"]);long now=LocalUnix();
            if(localExpires<=now||localExpires>now+1800)return;
            Uri u;
            if(!Uri.TryCreate(localUrl,UriKind.Absolute,out u)||u.Scheme!="http"||u.Host!="127.0.0.1"||u.Port<1024||u.UserInfo!=""||u.Query!=""||u.Fragment!=""||u.AbsolutePath!="/")return;
            if(u.AbsoluteUri!=localUrl)return;
            localPolicyDigest=LocalHash(data);
            // Startup never selects or creates a tab for the requester.
            var group=agentWorkspaces.ContainsKey(localGroup)?agentWorkspaces[localGroup]:null;
            localBoundTab=publicAgentTabs.Values.SingleOrDefault(t=>t.Id==localTab&&t.Workspace==localGroup&&t.OwnerPersistent&&t.Manual&&t.Url==localUrl);
            if(group==null||localBoundTab==null)return;
            // Bind once to this existing object; a later move/navigation invalidates access.
            var deadline=DateTime.UtcNow.AddSeconds(15);
            while(!stopping&&localBoundTab.State=="loading"&&DateTime.UtcNow<deadline)await Task.Delay(50);
            if(localBoundTab.State!="loaded"||localBoundTab.View==null||localBoundTab.View.CoreWebView2==null||localBoundTab.View.CoreWebView2.Source!=localUrl||localBoundTab.Workspace!=localGroup||!LocalPolicyCurrent())return;
            localBoundEpoch=localBoundTab.NavigationEpoch;
            localBoundGrantEpoch=localBoundTab.LocalGrantEpoch;
            // Each grant may start only one browser generation. A fresh grant
            // and capability are required on restart, even if the tab returns.
            if(!ConsumeLocalGrant(root,localGrantId,localSecretDigest))return;
            var thread=new Thread(LocalPipeLoop){IsBackground=true,Name="Neona local verification"};
            thread.Start();
        }catch{/* no listener on malformed consent */}
    }
    private static bool ConsumeLocalGrant(string folder,string grantId,string capabilityDigest){
        if(!LocalId(grantId,32)||!LocalId(capabilityDigest,64))return false;
        try{
            for(var p=new DirectoryInfo(folder);p!=null;p=p.Parent)if((p.Attributes&FileAttributes.ReparsePoint)!=0)return false;
            string marker=Path.Combine(folder,"local-grant-used-"+grantId);
            using(var f=new FileStream(marker,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Flush(true);}
            // Burn the capability independently of the grant ID. If this fails,
            // the new grant ID remains consumed (fail closed).
            string capMarker=Path.Combine(folder,"local-cap-used-"+capabilityDigest);
            using(var f=new FileStream(capMarker,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Flush(true);}
            return true;
        }catch{return false;}
    }
    private void RevokeLocalGrant(PublicAgentTab tab){
        if(tab==null)return;
        // All owner moves, navigation and close paths call RevokeManual before
        // changing membership. Even a failed/rolled-back move revokes safely.
        if(tab.LocalGrantEpoch<long.MaxValue)tab.LocalGrantEpoch++;
        if(ReferenceEquals(tab,localBoundTab)&&localBoundGrantEpoch>=0)localRevoked=true;
    }
    private void StopLocalVerification(){
        localVerificationStopping=true;
        lock(localPipeLock){try{if(localVerificationPipe!=null)localVerificationPipe.Dispose();}catch{}}
    }
    private static byte[] PipeRead(NamedPipeServerStream pipe,int count){
        var b=new byte[count];int pos=0;
        var end=DateTime.UtcNow.AddSeconds(4);
        while(pos<count){
            var ar=pipe.BeginRead(b,pos,count-pos,null,null);
            int ms=(int)Math.Max(0,(end-DateTime.UtcNow).TotalMilliseconds);
            if(!ar.AsyncWaitHandle.WaitOne(ms))throw new TimeoutException();
            int n=pipe.EndRead(ar);if(n==0)throw new EndOfStreamException();pos+=n;
        }
        return b;
    }
    private static void PipeWrite(NamedPipeServerStream pipe,byte[] b){
        var len=BitConverter.GetBytes(b.Length);
        var all=new byte[4+b.Length];Buffer.BlockCopy(len,0,all,0,4);Buffer.BlockCopy(b,0,all,4,b.Length);
        var ar=pipe.BeginWrite(all,0,all.Length,null,null);
        if(!ar.AsyncWaitHandle.WaitOne(4000))throw new TimeoutException();
        pipe.EndWrite(ar);
    }
    private void LocalPipeLoop(){
        var sid=WindowsIdentity.GetCurrent().User;
        var acl=new PipeSecurity();acl.SetAccessRuleProtection(true,false);
        acl.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid,null),PipeAccessRights.FullControl,AccessControlType.Deny));
        acl.AddAccessRule(new PipeAccessRule(sid,PipeAccessRights.FullControl,AccessControlType.Allow));
        while(!localVerificationStopping&&LocalPolicyCurrent()){
            try{
                using(var pipe=new NamedPipeServerStream("Neona.Verify."+localPipe,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,4096,4096,acl)){
                    lock(localPipeLock){if(localVerificationStopping)return;localVerificationPipe=pipe;}
                    var wait=pipe.BeginWaitForConnection(null,null);
                    while(!wait.AsyncWaitHandle.WaitOne(250))if(!LocalPolicyCurrent())return;
                    pipe.EndWaitForConnection(wait);
                    int n=BitConverter.ToInt32(PipeRead(pipe,4),0);
                    if(n<1||n>4096)continue;
                    var raw=new UTF8Encoding(false,true).GetString(PipeRead(pipe,n));
                    var serializer=new JavaScriptSerializer{MaxJsonLength=4096,RecursionLimit=8};
                    var q=serializer.Deserialize<Dictionary<string,object>>(raw);
                    var reply=new Dictionary<string,object>{{"ok",false},{"error","denied"}};
                    if(q!=null&&q.Count==4&&LocalId(AgentString(q,"id"),32)&&LocalId(AgentString(q,"capability"),64)&&
                       LocalEqual(LocalHex(LocalHash(Encoding.ASCII.GetBytes(AgentString(q,"capability")))),localSecretDigest)&&
                       AgentString(q,"group")==localGroup&&LocalPolicyCurrent()){
                        string id=AgentString(q,"id"),op=AgentString(q,"op");
                        if((op=="overview"||op=="verify_neutral")&&localSeen.Count<1024&&localSeen.Add(id)){
                            // No UI input, navigation, focus, selection, or arbitrary script.
                            var pending=window.Dispatcher.InvokeAsync(()=>LocalVerify(op,id)).Task.Unwrap();
                            if(pending.Wait(6000)&&LocalPolicyCurrent())reply=pending.Result;
                        }
                    }
                    if(!LocalPolicyCurrent())reply=new Dictionary<string,object>{{"ok",false},{"error","denied"}};
                    PipeWrite(pipe,Encoding.UTF8.GetBytes(serializer.Serialize(reply)));
                }
            }catch{/* fixed denial or closed pipe, never log caller data */}
            finally{lock(localPipeLock){localVerificationPipe=null;}}
        }
    }
    private bool LocalTabCurrent(){
        if(localRevoked||!LocalPolicyCurrent()||localBoundTab==null)return false;
        var t=localBoundTab;PublicAgentTab current;AgentWorkspace w;
        if(!publicAgentTabs.TryGetValue(t.Key,out current)||!ReferenceEquals(t,current)||t.Workspace!=localGroup||
           !agentWorkspaces.TryGetValue(localGroup,out w)||w.Closed||w.Busy||t.Url!=localUrl||
           !t.Manual||!t.OwnerPersistent||t.PopupPending||t.PopupBlankAllowed){localRevoked=true;return false;}
        // Initial startup navigation may finish after policy registration.
        if(t.NavigationEpoch!=localBoundEpoch||t.LocalGrantEpoch!=localBoundGrantEpoch){localRevoked=true;return false;}
        if(t.State!="loaded"||t.View==null||t.View.CoreWebView2==null)return false;
        if(t.View.CoreWebView2.Source!=localUrl){localRevoked=true;return false;}
        return true;
    }
    private async Task<Dictionary<string,object>> LocalVerify(string op,string id){
        var denied=new Dictionary<string,object>{{"ok",false},{"error","denied"}};
        if(localBusy||!LocalTabCurrent())return denied;
        localBusy=true;activeUiWork++;
        try{
            var t=localBoundTab;var core=t.View.CoreWebView2;
            if(op=="overview")return new Dictionary<string,object>{{"ok",true},{"id",id},{"group",localGroup},{"tab",localTab},{"state","loaded"}};
            // No page text or arbitrary selectors are returned. This fixed probe
            // only checks the neutral fixture marker and navigation capability.
            var probe=core.ExecuteScriptAsync("(()=>document.getElementById('neona-neutral-proof')?.textContent==='Neona neutral verification')()");
            if(await Task.WhenAny(probe,Task.Delay(3000))!=probe){localRevoked=true;return denied;}
            bool confirmed=await probe=="true";
            if(!LocalTabCurrent()||t.View.CoreWebView2!=core)return denied;
            return new Dictionary<string,object>{{"ok",true},{"id",id},{"group",localGroup},{"tab",localTab},{"confirmed",confirmed},{"can_back",core.CanGoBack},{"can_forward",core.CanGoForward}};
        }catch{return denied;}
        finally{localBusy=false;activeUiWork--;if(stopping)QueueCloseWhenDrained();}
    }
}