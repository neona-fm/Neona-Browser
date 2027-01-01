import subprocess,tempfile,json
from pathlib import Path
h=Path('Browser.cs').read_text('utf-8-sig')
b=Path('Bridge.cs').read_text('utf-8-sig')
assert 'HistoryChanged+=(o,e)=>{SaveChat694(active,core)' in h and 'SaveChat694(active,core)' in h.split('core.SourceChanged+=')[-1].split('core.FrameNavigationStarting')[0]
assert 'SaveWorkspaceTabs()' in h.split('private void DisposeBeforeClose')[1].split('shutdownDisposalStarted=true')[0]
assert 'OwnerUrl(Stored694(t),' in h and 'Restore41(u,id,' in h
code="""using System;using System.IO;using System.Collections.Generic;using System.Web.Script.Serialization;using System.Linq;using System.Text;
public class Test{
bool agentParallelTest=false,ownerAcceptance=false;string baseUrl="";
"""+h[h.index('    private bool OwnerUrl('):h.index('    private PublicAgentTab SelectedOrdinaryTab()')]+b[b.index('    static string Protect41'):b.index('    private const string AgentBridgePipeName')]+h[h.index('    static string Chat694'):h.index('    private void LoadOwnerTabs()')]+"""
class CoreWebView2 {public string Source;}
class ViewMock { public CoreWebView2 CoreWebView2=new CoreWebView2();}
class PublicAgentTab {
 public bool ErrorPage619=false,OwnerPersistent=true,PopupPending=false,AgentTemporary692=false;
 public string State="loaded",Url="https://chatgpt.com/",Id="ordinary:group:0123456789abcdef0123456789abcdef",Workspace="group";
 public ViewMock View=new ViewMock();
}
class Group{ public string Id="group",SelectedId; }
Dictionary<string,Group> agentWorkspaces=new Dictionary<string,Group>();
Dictionary<string,PublicAgentTab> publicAgentTabs=new Dictionary<string,PublicAgentTab>();
string activeWorkspace="group",lastOwnerGroup="group",ownerManifestPath;
JavaScriptSerializer json=new JavaScriptSerializer();
bool stopping=false,workspaceTabsReady=true;
bool OwnerTabStillPresent(PublicAgentTab t){return publicAgentTabs[t.Id]==t;}
void SaveWorkspaceTabs(){SaveOwnerTabs();}
void OwnerDiagnostic(string s){throw new Exception(s);}
public static void Main(string[] a){
 var test=new Test();test.ownerManifestPath=a[0];var t=new PublicAgentTab();
 if(a.Length==1){
  var doc=test.json.Deserialize<Dictionary<string,object>>(File.ReadAllText(a[0]));
  var row=(Dictionary<string,object>)((System.Collections.IList)doc["groups"])[0];
  var tab=(Dictionary<string,object>)((System.Collections.IList)row["tabs"])[0];
  if((string)tab["id"]!=t.Id||(bool)tab["agent_temporary"])throw new Exception();
  Console.Write(test.Restore41(new Uri((string)tab["origin"]),t.Id,(string)tab["protected_address"]).AbsoluteUri);return;}
 test.agentWorkspaces.Add("group",new Group{SelectedId=t.Id});test.publicAgentTabs.Add(t.Id,t);
 if(a.Length>3)t.Url=a[3];var core=t.View.CoreWebView2;core.Source=t.Url;test.SaveWorkspaceTabs();
 core.Source=a[1];if(a[2]=="history")test.SaveChat694(t,core);else test.SaveWorkspaceTabs();
}
}"""
with tempfile.TemporaryDirectory() as d:
 p=Path(d)/'test.cs';p.write_text(code);exe=p.with_suffix('.exe')
 subprocess.run([r'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe','/nologo','/r:System.Security.dll','/r:System.Web.Extensions.dll','/out:'+str(exe),str(p)],check=True)
 chat='https://chatgpt.com/c/11111111-2222-4333-8444-555555555555'
 def run(*args):return subprocess.check_output([str(exe),*args],text=True)
 for url,expected in [(chat+'?x=private#secret',chat),('https://example.org/c/abc','https://chatgpt.com/'),('https://chatgpt.com/c/not-a-uuid','https://chatgpt.com/')]:
  for mode in ['history','shutdown']:
   manifest=Path(d)/'manifest.json';run(str(manifest),url,mode)
   assert 'private' not in manifest.read_text() and chat not in manifest.read_text()
   assert run(str(manifest))==expected
 wp='https://example.org/wp-admin/edit.php?post_type=page#editor'
 run(str(manifest),wp,'shutdown',wp)
 assert run(str(manifest))==wp and 'post_type' not in manifest.read_text()
 print('WP exact query + fragment PASS')
print('SPA SaveOwnerTabs + Restore41 separate processes 6 PASS')
