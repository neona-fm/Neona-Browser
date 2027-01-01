// Neona Browser real owner-launched MCP bridge (local same-user named pipe).
// Only this WebView2 process owns tabs and WebView2 APIs. No OS input/focus.
using System;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

public sealed partial class NeonaCommunicationHost {
    
    // Рабочие группы и безопасные фоновые действия Neona 4
    readonly HashSet<string> temporary4=new HashSet<string>(), groups4=new HashSet<string>();
    const string script4=@"(a=>{
function buffer631(root){
 const e=root.querySelector('textarea.inputarea')||root.querySelector('textarea');
 if(!e||e.disabled||e.closest('[hidden]'))return null;
 const prev=document.activeElement;
 function select(){
 e.focus({preventScroll:true});if(document.activeElement!==e)return null;
 const key=(type)=>new KeyboardEvent(type,{bubbles:true,cancelable:true,ctrlKey:true,key:'a',code:'KeyA',keyCode:65,which:65});
 const accepted=!e.dispatchEvent(key('keydown'));e.dispatchEvent(key('keyup'));
 const dt=new DataTransfer(),ev=new ClipboardEvent('copy',{clipboardData:dt,bubbles:true,cancelable:true});
 e.dispatchEvent(ev);
 const val=dt.getData('text/plain');
 if(!accepted||!ev.defaultPrevented||!dt.types.includes('text/plain'))return null;
 return val.replace(/\r\n/g,'\n');
 }
 const val=select();
 if(val!==null){
 const undo=new KeyboardEvent('keydown',{bubbles:true,cancelable:true,ctrlKey:true,key:'u',code:'KeyU',keyCode:85,which:85});
 if(e.dispatchEvent(undo))e.dispatchEvent(new KeyboardEvent('keydown',{bubbles:true,cancelable:true,key:'ArrowLeft',code:'ArrowLeft',keyCode:37,which:37}));
 }
 if(prev&&prev!==e)prev.focus({preventScroll:true});
 if(val==null)return null;
 return {root,mode:'selection',ro:e.readOnly||e.getAttribute('aria-readonly')==='true',m:{getValue:()=>val,getLineCount:()=>val.split('\n').length,getVersionId:()=>val},apply(v){
 if(select()!==val||document.activeElement!==e)return false;
 const dt=new DataTransfer();dt.setData('text/plain',v);
 e.dispatchEvent(new ClipboardEvent('paste',{clipboardData:dt,bubbles:true,cancelable:true}));
 return true;
 }};
}
// Monaco: только видимый редактор, без фоновых документов.
function mon631(d=document){
 const roots=[...d.querySelectorAll('.monaco-editor')].filter(e=>e.getClientRects().length&&e.offsetWidth&&e.offsetHeight&&getComputedStyle(e).visibility==='visible'&&!e.closest('[hidden],[aria-hidden=true]'));
 if(roots.length!==1)return null;
 const root=roots[0],w=d.defaultView;
 let api=w.monaco?.editor;
 try{if(!api&&w.require?.defined?.('vs/editor/editor.api'))api=w.require('vs/editor/editor.api').editor}catch{}
 const ed=api?.getEditors?.().find(e=>e.getDomNode()===root||root.contains(e.getDomNode()));
 let m=ed?.getModel();
 if(!m&&api?.getModels){const models=api.getModels().filter(m=>m.isAttachedToEditor?.());if(models.length===1&&d.querySelectorAll('.monaco-editor').length===1)m=models[0]}
 if(!m)return buffer631(root)||{root,mode:'unavailable'};
 const ro=!ed||ed.getRawOptions().readOnly===true||ed.getRawOptions().domReadOnly===true||root.querySelector('textarea')?.readOnly===true;
 return {root,mode:'model',ed,m,ro};
}
function set631(o,v){
 if(!o?.m||o.ro)return {found:false,error:'editor_read_only'};
 const {ed,m,root}=o;
 if((!o.apply&&root.__n631m!==m)||root.__n631v!==m.getVersionId())return {found:false,error:'editor_changed_refind'};
 if(o.apply)return {found:true,matched:v===m.getValue()||o.apply(v),saved:false};if(v!==m.getValue()){
 ed.pushUndoStop();ed.executeEdits('neona',[{range:m.getFullModelRange(),text:v,forceMoveMarkers:true}]);ed.pushUndoStop();
 }
 return {found:true,matched:m.getValue()===v.replace(/\r\n?|\n/g,m.getEOL()),length:m.getValueLength(),saved:false};
}


const action=a.action, q=a.query||'',off=a.offset||0, lim=a.limit||5000;

const cut=(x,n=120)=>String(x||'').trim().slice(0,n),visible=e=>e.getClientRects().length&&e.ownerDocument.defaultView.getComputedStyle(e).visibility==='visible';

const block='input,textarea,[contenteditable]:not([contenteditable=false]),[role=textbox],[hidden],[aria-hidden=true],script,style,noscript';

const docs=[document];let unavailable=0;

for(let d of docs)for(let f of d.querySelectorAll('iframe,frame')){try{if(f.contentDocument?.body&&docs.length<12&&visible(f))docs.push(f.contentDocument);else unavailable++}catch{unavailable++}}

const roots=[...docs];for(let d of roots)for(let el of d.querySelectorAll('*'))if(el.shadowRoot&&roots.length<90&&visible(el))roots.push(el.shadowRoot);
function read(e){if(!e)return '';let out=[],w=e.ownerDocument.createTreeWalker(e,4);for(let n;n=w.nextNode();){let p=n.parentElement;if(!p||p.closest(block)||!n.data.trim()||!visible(p))continue;out.push(n.data.trim())}return out.join('\n')}

const all=s=>roots.flatMap(d=>[...d.querySelectorAll(s)].filter(visible));

const fail=error=>({ok:false,error}),ok=x=>({ok:true,...x});

if(action==='feed'){let v=a.ref&&/^[a-f0-9-]{36}$/.test(a.ref)?roots.map(d=>d.querySelector('[data-neona-v4=""'+a.ref+'""]')).find(Boolean):document.scrollingElement;if(!v)return fail('stale_element');let before=v.scrollTop,height=v.scrollHeight;v.scrollBy(0,a.delta||Math.max(300,v.clientHeight-85));return ok({before,height,y:v.scrollTop,end:v.scrollTop+v.clientHeight>=v.scrollHeight-2})}
if(['read','search','wait_text','wait_gone'].includes(action)){

 let mo=q==='@page'?null:mon631();if(q==='@monaco'&&!mo?.m)return fail('monaco_not_ready');let t=q==='@main693'?read(document.querySelector('main,[role=main]')||document.body):mo?.m?mo.m.getValue():roots.map(d=>read(d.body||d)).join('\n');const needle631=['@monaco','@page','@main693'].includes(q)?'':q;let pos=needle631?t.toLowerCase().indexOf(needle631.toLowerCase(),off):off;

 if(action.startsWith('wait'))return ok({ready:action==='wait_text'?pos>=0:pos<0});

 if(pos<0)return fail('not_found');

 let start=needle631?Math.max(0,pos-Math.min(120,lim-1)):pos,end=Math.min(t.length,start+lim);

 return ok({editor:mo?.mode,text:t.slice(start,end),offset:start,total:t.length,match:needle631?pos:null,next:end<t.length?end:null,frames:docs.length-1,unavailable})

}

const selectors={controls:'a[href],button,input:not([type=hidden]),textarea,select,summary,[role],[contenteditable]:not([contenteditable=false]),[tabindex],dialog,canvas,[draggable=true]',images:'img',links:'a[href]',headings:'h1,h2,h3,h4,h5,h6,[role=heading]',tables:'tr',errors:'[role=alert],[aria-invalid=true],:invalid:not(form):not(fieldset)'};

const safe=u=>{try{let v=new URL(u);return /^https?:$/.test(v.protocol)&&!v.username&&!v.password?v.origin+v.pathname.slice(0,250):null}catch{return null}};

// Название, назначение и контекст DOM-элемента для агента
const norm69=x=>cut(x,350).replace(/\s+/g,' ').toLowerCase().replace(/ё/g,'е');
const action69=e=>e.matches(':disabled,[aria-disabled=true],[readonly]')||sensitive(e)?'read':e.matches('input[type=file]')?'browser_tab_file_upload':e.matches('select')?'select':e.matches('input[type=checkbox],input[type=radio]')?'check':e.isContentEditable||e.matches('textarea,input:is([type=text],[type=search],[type=email],[type=tel],[type=url],[type=date],[type=time],[type=number],:not([type]))')?'fill':e.matches('a,button,summary,[role=button],[role=link],[role=tab],[role=menuitem],[role=checkbox],input,[onclick]')?'click':'read';
const names69=new WeakMap();
const desc=e=>{
 if(names69.has(e))return names69.get(e);
 const attr=k=>e.getAttribute(k);
 const labelled=(attr('aria-labelledby')||'').split(/\s+/).filter(Boolean).map(id=>read(e.getRootNode().getElementById(id))).join(' ').trim();
 const img=e.querySelector('img[alt],svg[aria-label],svg title');
 const title=labelled||attr('aria-label')||e.labels?.[0]?.innerText||e.placeholder||attr('aria-placeholder')||attr('data-placeholder')||e.alt||e.title||(!e.matches(block)&&!e.isContentEditable&&read(e))||img?.alt||img?.getAttribute('aria-label')||img?.textContent||attr('data-testid')||attr('data-test-id')||attr('data-icon')||e.querySelector('[data-test-id],[data-testid],[data-icon]')?.getAttribute('data-test-id')||e.querySelector('[data-testid]')?.dataset.testid||e.querySelector('[data-icon]')?.dataset.icon||e.closest('[data-test-id]')?.getAttribute('data-test-id')||e.name||e.id||(e.matches('input[type=checkbox],input[type=radio]')&&e.nextSibling?.nodeType===3&&e.nextSibling.textContent.trim())||(e.matches('a[href]')&&safe(e.href))||'';
 const label=cut(title,110).replace(/\s+/g,' ');names69.set(e,label);return label
};
const area69=e=>{let n=e.closest('[role=dialog],dialog,[aria-modal=true],form,nav,header,footer,article,aside,main,[role=toolbar],[role=navigation]');return n?cut(n.getAttribute('aria-label')||n.getAttribute('role')||n.localName,48):''};

const sensitive=e=>e.matches('input[type=password],input[autocomplete*=password],input[autocomplete*=cc-],input[autocomplete=one-time-code]')||e.closest('[data-sensitive]');

if(Object.hasOwn(selectors,action)){

 const needle=norm69(q),terms=needle.split(' ').filter(Boolean);
 const ranked=all(selectors[action]).map((e,i)=>{
 let name=norm69(desc(e)),op=action69(e),role=e.getAttribute('role')||e.type||e.localName;
 let hay=norm69([name,role,e.localName,op,area69(e),e.placeholder,e.title,op==='fill'?'поле ввод редактор textbox':op==='check'?'флажок':op==='select'?'список':e.matches('button,[role=button]')?'кнопка button':''].join(' '));
 let score=!needle?0:name===needle?1000:name.includes(needle)?500:terms.every(t=>name.includes(t)||hay.split(/\s+/).includes(t))?200:-1;
 if(score>=0&&action==='controls')score+=(e.closest('[role=dialog],dialog,[aria-modal=true]')?70:0)+(op==='fill'?40:op==='select'||op==='check'?32:op==='click'?15:0)+(name?5:0);
 return {e,i,score}
 }).filter(r=>r.score>=0);
 if(action==='controls'||needle)ranked.sort((x,y)=>y.score-x.score||x.i-y.i);
 let es=ranked.map(x=>x.e),items=[],i=off;

 for(;i<es.length&&i<off+Math.min(lim,30);i++){

 let e=es[i],ref=e.getAttribute('data-neona-v4');if(!ref||!/^[-a-f0-9]{36}$/.test(ref)){ref=crypto.randomUUID();e.setAttribute('data-neona-v4',ref)}

 let r={ref,frame:docs.indexOf(e.ownerDocument),role:e.getAttribute('role')||e.type||e.localName,label:desc(e),disabled:e.matches(':disabled,[aria-disabled=true]'),required:!!e.required};
 if(action==='controls'){r.action=action69(e);r.area=area69(e);if(!r.label)r.unnamed=true;
 for(let k of ['expanded','pressed','selected','invalid'])if(e.hasAttribute('aria-'+k))r[k]=e.getAttribute('aria-'+k);
 if(e.matches('input,textarea')&&!sensitive(e))r.empty=!e.value;
 if(e.isContentEditable&&!sensitive(e))r.empty=!e.textContent.trim()}


 if(e.matches('input[type=checkbox],input[type=radio]'))r.checked=e.checked;else if(e.hasAttribute('aria-checked'))r.checked=e.getAttribute('aria-checked');

 if(e.matches('select')){r.selected=e.selectedIndex;r.disabled_options=[...e.options].slice(0,20).map((o,i)=>o.disabled?i:-1).filter(i=>i>=0);r.options=[...e.options].slice(0,20).map(o=>cut(o.text,50))}

 if(e.matches('a,img'))r.url=safe(e.currentSrc||e.href);

 if(e.matches('img')){r.width=e.naturalWidth;r.height=e.naturalHeight}

 if(e.matches('tr'))r.cells=[...e.cells].map(x=>cut(read(x),150)).slice(0,16);

 if(e.validity&&!sensitive(e))r.valid=e.validity.valid;

 if(items.length&&new TextEncoder().encode(JSON.stringify([...items,r])).length>20500)break;

 items.push(r)}

 return ok({title:cut(document.title,120),hint:action==='controls'?'browser_action(tab_id,action,ref). Filter controls by query: role + label. For upload use browser_tab_file_upload inspect_only.':undefined,shadow_roots:roots.length-docs.length,items,total:es.length,next:i<es.length?i:null,unavailable})

}

const by=id=>id&&/^[a-f0-9-]{36}$/.test(id)&&roots.map(d=>d.querySelector('[data-neona-v4=""'+id+'""]')).find(Boolean);

let e=by(a.ref);

if(action==='wait_element'||action==='wait_enabled')return ok({ready:!!(a.ref?e&&visible(e)&&!e.matches(':disabled,[aria-disabled=true]'):all(selectors.controls).find(x=>desc(x).includes(q)&&(action==='wait_element'||!x.matches(':disabled,[aria-disabled=true]'))))});

if(action==='scroll'&&!a.ref){scrollBy(0,a.delta||650);return ok({y:scrollY,height:document.documentElement.scrollHeight})}

if(!e||!visible(e)||roots.reduce((n,d)=>n+d.querySelectorAll('[data-neona-v4=""'+a.ref+'""]').length,0)!==1)return fail('stale_element');

if(sensitive(e)||e.matches(':disabled,[aria-disabled=true]'))return fail('protected_or_disabled');

if(e.closest('.monaco-editor')&&['fill','clear','insert'].includes(action))return fail('use_browser_tab_find_monaco_then_tab_paste_text');
if(action==='scroll'){if(a.delta)e.scrollBy(0,a.delta);else e.scrollIntoView({block:'center'});return ok({y:e.scrollTop})}

if(action==='download_click'){
 if(e.matches('a[href]')&&new URL(e.href).origin===location.origin&&!e.hasAttribute('download')){let clone=e.ownerDocument.createElement('a');clone.href=e.href;clone.download='';clone.click()}
 else {let before693=e.getAttribute('aria-expanded');if(before693!==null&&!e.ownerDocument.hasFocus())return fail('activation_required');e.click();let after693=e.getAttribute('aria-expanded');return ok({dispatched:true,verified:false,expanded:after693,effect:after693!==before693?'aria_changed':'unconfirmed'})}}
if(action==='format'||action==='insert'){
 if(!e.isContentEditable)return fail('not_rich_editor');
 let d=e.ownerDocument;e.focus();let sel=d.getSelection();
 if(action==='format'){if(!['bold','italic','underline','strikeThrough','insertUnorderedList','insertOrderedList','removeFormat','undo','redo'].includes(a.value))return fail('invalid_format');
 if(sel.isCollapsed&&!['undo','redo'].includes(a.value)){let r=d.createRange();r.selectNodeContents(e);sel.removeAllRanges();sel.addRange(r)}
 return {ok:d.execCommand(a.value,false,null)}}
 return {ok:d.execCommand('insertText',false,a.value||'')}}
if(action==='document'){if(!e.matches('a[href]'))return fail('not_link');let u=new URL(e.href);if(u.origin!==location.origin||u.protocol!=='https:'||u.username||u.password)return fail('same_origin_only');return ok({source:u.href})}

if(action==='resource')return e.matches('img')&&/^https:/.test(e.currentSrc)?ok({source:e.currentSrc}):fail('not_image');

if(action==='check'){if(!e.matches('input[type=checkbox],input[type=radio]')||typeof a.checked!=='boolean')return fail('not_checkbox');if(e.checked!==a.checked)e.click();return {ok:e.checked===a.checked,checked:e.checked}}

if(action==='select'){if(!e.matches('select'))return fail('not_select');let o=[...e.options].find(x=>x.text.trim()===a.value&&!x.disabled);if(!o)return fail('option_missing');e.selectedIndex=o.index}

else if(['fill','clear'].includes(action)){let v=action==='clear'?'':a.value||'';

 if(e.matches('textarea,input:is([type=text],[type=search],[type=email],[type=tel],[type=url],[type=date],[type=time],[type=number],:not([type]))')&&!e.readOnly){Object.getOwnPropertyDescriptor(Object.getPrototypeOf(e),'value').set.call(e,v)}

 else if(e.isContentEditable){e.focus();let r=e.ownerDocument.createRange();r.selectNodeContents(e);let s=e.ownerDocument.getSelection();s.removeAllRanges();s.addRange(r);e.ownerDocument.execCommand(v?'insertText':'delete',false,v);if(!v&&!e.textContent.trim())e.replaceChildren()}

 else return fail('not_editable')}

else if(action==='verify')return ok({matches:(e.isContentEditable?(e.innerText==='\n'?'':e.innerText):e.value)===a.value,valid:e.validity?.valid});

else if(action==='click'){if(e.matches(""input[type=file]""))return fail(""use_file_upload"");{let before693=e.getAttribute('aria-expanded');if(before693!==null&&!e.ownerDocument.hasFocus())return fail('activation_required');e.click();let after693=e.getAttribute('aria-expanded');return ok({dispatched:true,verified:false,expanded:after693,effect:after693!==before693?'aria_changed':'unconfirmed'})}}

else if(action==='key'){e.focus();if(a.key==='SelectAll'){if(!e.select)return fail('not_editable');e.select()}return ok({focused:e.ownerDocument.activeElement===e})}

else if(['hover','double','drag','crop'].includes(action)){let point=x=>{let b=x.getBoundingClientRect(),w=x.ownerDocument.defaultView,l=b.left,t=b.top;while(w!==top){let f=w.frameElement,z=f.getBoundingClientRect();l+=z.left+f.clientLeft;t+=z.top+f.clientTop;w=w.parent}return {x:l+b.width/2,y:t+b.height/2,width:b.width,height:b.height}};

e.scrollIntoView({block:'center'});let end=by(a.target);return ok({from:point(e),to:end?point(end):null})}

else return fail('unsupported');

for(let type of ['input','change'])e.dispatchEvent(new Event(type,{bubbles:true,composed:true}));e.blur();

return ok({valid:e.validity?.valid,selected:e.selectedIndex,matches:action==='select'?e.selectedOptions[0]?.text.trim()===a.value:(e.isContentEditable?(e.innerText==='\n'?'':e.innerText):e.value)===(action==='clear'?'':a.value||'')})

})";

    // Управление вкладкой и штатными загрузками WebView2
    sealed class Job5{
        public string id,tab,group,path,name,state="waiting",error;
        public long bytes,total=-1;
        public DateTime until=DateTime.UtcNow.AddSeconds(45);
        public CoreWebView2DownloadOperation transfer;
    }
    readonly List<Job5> jobs5=new List<Job5>();
    readonly Dictionary<string,CoreWebView2Frame> frames5=new Dictionary<string,CoreWebView2Frame>();
    readonly Dictionary<string,DateTime> popup5=new Dictionary<string,DateTime>();
    readonly Dictionary<string,string> opened5=new Dictionary<string,string>();
    readonly Dictionary<string,Dictionary<string,object>> shots5=new Dictionary<string,Dictionary<string,object>>();
    readonly Dictionary<string,CoreWebView2ScriptDialogOpeningEventArgs> dialogs5=new Dictionary<string,CoreWebView2ScriptDialogOpeningEventArgs>();
    readonly Dictionary<string,CoreWebView2Deferral> defer5=new Dictionary<string,CoreWebView2Deferral>();
    string Folder5(string group){
        string f=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NeonaBrowserControl",group+".folder");
        return File.Exists(f)?File.ReadAllText(f):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads","NeonaPublicExchange");
    }
    void FolderButton5(StackPanel row,string group){
        var b=new Button{Content=" Папка обмена ",ToolTip=Folder5(group)};
        b.Click+=(sender,args)=>{
            using(var pick=new System.Windows.Forms.FolderBrowserDialog{Description="Выбери отдельную папку обмена для этой группы",SelectedPath=Folder5(group)}){
                if(pick.ShowDialog()!=System.Windows.Forms.DialogResult.OK)return;
                var dir=new DirectoryInfo(pick.SelectedPath);
                if(dir.Parent==null||dir.FullName.StartsWith(@"\\")||(dir.Attributes&FileAttributes.ReparsePoint)!=0)return;
                File.WriteAllText(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NeonaBrowserControl",group+".folder"),dir.FullName);
                b.ToolTip=dir.FullName;b.Content=" Папка ✓ ";
            }
        };
        row.Children.Add(b);
    }
    void Register5(PublicAgentTab t,CoreWebView2 c){
        if(!t.OwnerPersistent||t.Workspace==OwnerWorkspace)return;
        c.FrameCreated+=(s,e)=>{
            var frame=e.Frame;string k=t.Id+"|"+Guid.NewGuid().ToString("N");frames5[k]=frame;
            frame.Destroyed+=(u,v)=>frames5.Remove(k);
        };
        c.NavigationStarting+=(s,e)=>{shots5.Remove(t.Id);};
        
        c.ScriptDialogOpening+=(s,e)=>{
            if(dialogs5.ContainsKey(t.Id))return;
            if(!AgentWindow5(t))return;
            dialogs5[t.Id]=e;defer5[t.Id]=e.GetDeferral();Expire5(t.Id,e);
        };
    }
    async void Expire5(string id,CoreWebView2ScriptDialogOpeningEventArgs e){
        await Task.Delay(45000);CoreWebView2ScriptDialogOpeningEventArgs actual;
        if(dialogs5.TryGetValue(id,out actual)&&actual==e)Finish5(id,false,null);
    }
    void Finish5(string id,bool accept,string value){
        var e=dialogs5[id];var d=defer5[id];dialogs5.Remove(id);defer5.Remove(id);
        try{if(accept){if(e.Kind==CoreWebView2ScriptDialogKind.Prompt)e.ResultText=value??"";e.Accept();}}catch{}finally{try{d.Complete();}catch{}}
    }
    bool AgentWindow5(PublicAgentTab tab){DateTime until;return popup5.TryGetValue(tab.Id,out until)&&DateTime.UtcNow<until;}
    async Task<Dictionary<string,object>> Start5(PublicAgentTab t,CoreWebView2 core,Dictionary<string,object> a,string id){
        string op=AgentString(a,"action");
        if(op=="download"){
            if(jobs5.Any(j=>j.tab==t.Id&&j.state=="waiting"&&j.until>DateTime.UtcNow))return BridgeError(id,"download_pending");
            var job=new Job5{id=Guid.NewGuid().ToString("N"),tab=t.Id,group=t.Workspace};
            jobs5.Add(job);
            if(jobs5.Count>120)jobs5.RemoveAll(j=>j.transfer==null&&j.until<DateTime.UtcNow);
            var cmd=new Dictionary<string,object>(a);cmd["action"]="download_click";
            var js=script4+"("+json.Serialize(cmd)+")";
            var pending=Gesture5(core,js);
            if(await Task.WhenAny(pending,Task.Delay(900))==pending){
                var x=json.Deserialize<Dictionary<string,object>>(await pending);
                if(x!=null&&false.Equals(x["ok"])){job.state="failed";return BridgeError(id,AgentString(x,"error"));}
            }
            return new Dictionary<string,object>{{"ok",job.state!="failed"},{"id",id},{"job",job.id},{"state",job.state},{"error",job.error}};
        }
        foreach(var j in jobs5.Where(j=>j.state=="waiting"&&j.until<DateTime.UtcNow))j.state="not_started";
        if(op=="cancel_download"){
            var job=jobs5.FirstOrDefault(x=>x.tab==t.Id&&x.id==AgentString(a,"job"));
            if(job==null)return BridgeError(id,"job_missing");
            if(job.transfer!=null)job.transfer.Cancel();else if(job.state=="waiting")job.state="cancelled";
        }
        return new Dictionary<string,object>{{"id",id},{"ok",true},{"jobs",jobs5.Where(j=>j.group==t.Workspace).Reverse().Take(32).Select(j=>new{j.id,j.tab,j.state,j.bytes,j.total,j.error,j.name,path=j.state=="completed"?j.path:null}).ToArray()}};
    }
    bool Download5(PublicAgentTab t,CoreWebView2DownloadStartingEventArgs e){
        return Transfer52(t.Id,e);
    }
    bool Transfer52(string tid,CoreWebView2DownloadStartingEventArgs e){
        var j=jobs5.FirstOrDefault(x=>x.tab==tid&&x.state=="waiting"&&x.until>DateTime.UtcNow);
        if(j==null)return false;
        e.Handled=true;
        try{
            var transfer=e.DownloadOperation;
            string name=Path.GetFileName(e.ResultFilePath),ext=Path.GetExtension(name).ToLowerInvariant();
            if(tid.StartsWith("slot:")&&!new[]{".jpg",".jpeg",".png",".webp",".gif",".avif",".pdf",".mp4",".ogg",".mp3",".webm",".m4a",".mov",".wav"}.Contains(ext))throw new IOException();
            j.name=name;j.error="blocked_type";if(ext.Length<2||ext.Any(Char.IsWhiteSpace))throw new InvalidOperationException();
            if(!" .pdf .txt .csv .doc .docx .xls .xlsx .ppt .pptx .odt .ods .zip .7z .rar .png .jpg .jpeg .webp .gif .avif .mp3 .mp4 .wav .webm .mov .ogg .m4a .mkv .flac .json .xml .rtf .epub .tif .tiff .bmp .php ".Contains(" "+ext+" "))throw new InvalidOperationException();
            j.error="download_folder_unavailable";var dir=Directory.CreateDirectory(tid.StartsWith("slot:")?Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads","NeonaBrowser",tid.Substring(5).Replace(":","-")):Folder5(j.group));
            for(var p=dir;p!=null;p=p.Parent)if((p.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException();
            j.error=null;j.total=Convert.ToInt64(transfer.TotalBytesToReceive);j.name=name;j.path=Path.Combine(dir.FullName,"download-"+j.id+ext);j.state="running";j.transfer=transfer;
            e.ResultFilePath=j.path;e.Cancel=false;
            Action sync=()=>{
                try{
                    j.bytes=transfer.BytesReceived;j.total=Convert.ToInt64(transfer.TotalBytesToReceive);
                    if(transfer.State==CoreWebView2DownloadState.Completed){
                        j.state="completed";j.transfer=null;
                        if(!File.Exists(j.path)||j.bytes==0||new FileInfo(j.path).Length!=j.bytes){j.state="invalid";j.error="size_mismatch";}
                        else if(ext==".pdf"){
                            byte[] b=new byte[5];using(var f=File.OpenRead(j.path)){f.Read(b,0,5);}
                            if(j.bytes<100||Encoding.ASCII.GetString(b)!="%PDF-"){j.state="invalid";j.error="invalid_pdf";File.Move(j.path,j.path+".invalid");}
                        }
                    }else if(transfer.State==CoreWebView2DownloadState.Interrupted){j.state="interrupted";j.error=transfer.InterruptReason.ToString();j.transfer=null;}
                }catch{j.state="failed";j.error="transfer_error";}
            };
            transfer.BytesReceivedChanged+=(s,a)=>j.bytes=transfer.BytesReceived;
            transfer.StateChanged+=(s,a)=>sync();
        }catch{j.error=j.error??"download_start_failed";j.state="failed";e.Cancel=true;}
        return true;
    }

    async void Arm5(PublicAgentTab t,CoreWebView2 core){
        DateTime deadline=DateTime.UtcNow.AddSeconds(3);popup5[t.Id]=deadline;
        opened5.Remove(t.Id);core.Settings.AreDefaultScriptDialogsEnabled=false;
        await Task.Delay(3100);
        try{if(popup5[t.Id]==deadline)core.Settings.AreDefaultScriptDialogsEnabled=true;}catch{}
    }
    async Task<Dictionary<string,object>> Visual5(PublicAgentTab t,CoreWebView2 c,string id,Dictionary<string,object> a){
        string op=AgentString(a,"action");
        // Снимок прокрученной области фоновой вкладки. Перед нажатием сверяем геометрию снимка.
        if(a.ContainsKey("offset")){
            int top633=Convert.ToInt32(a["offset"]);
            if(top633<0||top633>100000000)return BridgeError(id,"invalid_offset");
            await c.ExecuteScriptAsync("window.scrollTo({top:"+top633+",behavior:'instant'})");
            await Task.Delay(260);
        }
        string metrics=await c.ExecuteScriptAsync("JSON.stringify([innerWidth,innerHeight,scrollX,scrollY,devicePixelRatio,performance.timeOrigin,location.href])");
        var dims=json.Deserialize<int[]>(await c.ExecuteScriptAsync("[innerWidth,innerHeight]"));
        if(op=="viewport"){
            if(await c.ExecuteScriptAsync("!!document.querySelector('input[type=password],input[autocomplete=one-time-code]')")!="false")return BridgeError(id,"protected_capture");
            var obj=json.Deserialize<Dictionary<string,object>>(await c.CallDevToolsProtocolMethodAsync("Page.captureScreenshot",json.Serialize(new{format="jpeg",quality=85,fromSurface=true})));
            var bytes=Convert.FromBase64String((string)obj["data"]);
            int w,h;using(var stream=new MemoryStream(bytes))using(var img=System.Drawing.Image.FromStream(stream)){w=img.Width;h=img.Height;}
            var dir=Path.Combine(Path.GetTempPath(),"neona-browser-mcp-visual");Directory.CreateDirectory(dir);
            var path=Path.Combine(dir,"NeonaVisual-"+Guid.NewGuid().ToString("N")+".jpg");File.WriteAllBytes(path,bytes);
            string key=Guid.NewGuid().ToString("N");
            shots5[t.Id]=new Dictionary<string,object>{{"key",key},{"metrics",metrics},{"w",w},{"h",h},{"expires",DateTime.UtcNow.AddSeconds(90)}};
            return new Dictionary<string,object>{{"ok",true},{"id",id},{"image_path",path},{"shot",key},{"width",w},{"height",h}};
        }
        Dictionary<string,object> snap;
        if(!shots5.TryGetValue(t.Id,out snap)||AgentString(a,"shot")!=(string)snap["key"]||(string)snap["metrics"]!=metrics||DateTime.UtcNow>(DateTime)snap["expires"])return BridgeError(id,"refresh_viewport");
        Func<string,int,double> coord=(k,i)=>{
            int val=Convert.ToInt32(a[k]),limit=(int)snap[i==0?"w":"h"];
            if(val<0||val>=limit)throw new ArgumentException();
            return val*(double)dims[i]/limit;
        };
        double x=coord("x",0),y=coord("y",1);
        shots5.Remove(t.Id);
        if(await c.ExecuteScriptAsync("(()=>{const e=document.elementFromPoint("+json.Serialize(x)+","+json.Serialize(y)+");return !!e&&!e.closest('input[type=password],input[type=file],input[autocomplete=one-time-code]')})()")!="true")return BridgeError(id,"protected_or_missing");
        Arm5(t,c);
        await Mouse4(c,"mouseMoved",x,y,0,0);
        if(op=="point_drag"){
            double xx=coord("x2",0),yy=coord("y2",1);
            await Mouse4(c,"mousePressed",x,y,1,1);
            try{for(int j=1;j<=16;j++){await Mouse4(c,"mouseMoved",x+(xx-x)*j/16,y+(yy-y)*j/16,1,0);await Task.Delay(14);}}
            finally{await Mouse4(c,"mouseReleased",xx,yy,0,1);}
        }else if(op!="point_hover"){
            for(int i=1;i<=(op=="point_double"?2:1);i++){
                await Mouse4(c,"mousePressed",x,y,1,i);await Mouse4(c,"mouseReleased",x,y,0,i);
            }
        }
        return new Dictionary<string,object>{{"ok",true},{"id",id},{"dispatched",true}};
    }

    async Task<string> Gesture5(CoreWebView2 core,string js){
        var raw=await core.CallDevToolsProtocolMethodAsync("Runtime.evaluate",json.Serialize(new{expression=js,userGesture=true,returnByValue=true}));
        var meta=json.Deserialize<Dictionary<string,object>>(raw);
        var obj=meta["result"] as Dictionary<string,object>;
        return obj!=null&&obj.ContainsKey("value")?json.Serialize(obj["value"]):"null";
    }
    string Exchange5(CoreWebView2 core){
        var t=publicAgentTabs.Values.FirstOrDefault(x=>x.View!=null&&x.View.CoreWebView2==core);
        if(t==null)throw new IOException();
        var dir=Directory.CreateDirectory(Folder5(t.Workspace));
        for(var p=dir;p!=null;p=p.Parent)if((p.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException();
        return dir.FullName;
    }

    async Task<Dictionary<string,object>> Work4(string id,Dictionary<string,object> a){
        string op=AgentString(a,"action"),tid=AgentString(a,"tab_id"),label=AgentString(a,"label");
        var result=new Dictionary<string,object>{{"ok",true},{"id",id}};
        var group=BridgeGroup(AgentString(a,"group"));
        if(op=="cleanup"){
            if(group==null||group.Busy||group.Id==OwnerWorkspace)return BridgeError(id,"group_unavailable");
            int removed=0;foreach(var t in publicAgentTabs.Values.Where(t=>t.Workspace==group.Id&&temporary4.Contains(t.Id)).ToArray()){
                if(TabCloseReason692(t)!=null||await CheckClosePage692(t)!=null)continue;
                CloseOwnerTabFromList(t,true);if(!OwnerTabStillPresent(t)){temporary4.Remove(t.Id);removed++;}
            }result["closed"]=removed;return result;
        }
        if(op=="create_group"){
            if(!ValidWorkspaceLabel(label)||agentWorkspaces.Values.Any(g=>g.Label==label))return BridgeError(id,"invalid_or_duplicate_label");
            group=CreateOwnerGroupCore();if(group==null)return BridgeError(id,"group_limit");
            groups4.Add(group.Id);
        }
        if(op=="create_group"||op=="rename_group"||op=="close_group"||op=="new_tab"){
            if(group==null||group.Id==OwnerWorkspace||group.Closed||group.Busy)return BridgeError(id,"group_unavailable");
            result["group_id"]=group.Id;
            if(op=="new_tab")return await BridgeOpenTab(id,group,AgentString(a,"url"),true);
            if(op=="close_group"){
                if(!groups4.Contains(group.Id)||publicAgentTabs.Values.Any(t=>t.Workspace==group.Id)||activeWorkspace==group.Id)return BridgeError(id,"only_empty_inactive_agent_groups");
                agentWorkspaces.Remove(group.Id);
                try{SaveWorkspaceTabs();PersistWorkspaceLabels();}catch{agentWorkspaces.Add(group.Id,group);SaveWorkspaceTabs();throw;}
                groups4.Remove(group.Id);
            }else{
                if(!ValidWorkspaceLabel(label)||agentWorkspaces.Values.Any(g=>g!=group&&g.Label==label))return BridgeError(id,"invalid_or_duplicate_label");
                string before=group.Label;group.Label=label;try{PersistWorkspaceLabels();}catch{group.Label=before;throw;}
                result["label"]=label;
            }
            RefreshWorkspacePicker();return result;
        }
        var tab=publicAgentTabs.Values.FirstOrDefault(t=>t.Id==tid);
        if(tab==null||!tab.Manual||!tab.OwnerPersistent||(tab.Workspace==OwnerWorkspace&&!new[]{"frames","opened","dialog","transfers","viewport","downloads","read","search","controls","links","images","headings","tables","errors","status","wait_text","wait_gone","wait_element","wait_enabled","wait_loaded"}.Contains(op))||tab.PopupPending||tab.PopupBlankAllowed||agentWorkspaces[tab.Workspace].Busy)return BridgeError(id,"tab_unavailable");
        if(op=="dialog"||op=="accept_dialog"||op=="dismiss_dialog"||op=="opened"){
            if(op=="opened"){result["new_tab_id"]=opened5.ContainsKey(tid)&&publicAgentTabs.Values.Any(t=>t.Id==opened5[tid])?opened5[tid]:null;return result;}
            result["present"]=dialogs5.ContainsKey(tid);
            if(dialogs5.ContainsKey(tid)){
                var e=dialogs5[tid];result["kind"]=e.Kind.ToString();result["message"]=new string(e.Message.Take(500).ToArray());
                if(op!="dialog")Finish5(tid,op=="accept_dialog",AgentString(a,"value"));
            }return result;
        }
        if(dialogs5.ContainsKey(tid))return BridgeError(id,"dialog_pending");
        if(op=="activate_tab"){
            if(window.WindowState==WindowState.Minimized||!window.IsVisible)return BridgeError(id,"window_focus_required");
            if(!OwnerTabStillPresent(tab)||MessengerTabBlocked672(tab)||tab.View==null||tab.View.CoreWebView2==null||tab.State!="loaded")return BridgeError(id,"activation_requires_live_tab");
            var epoch693=tab.NavigationEpoch;
            ShowPublicAgentTab(tab,true);
            if(SelectedOrdinaryTab()!=tab||!tab.View.IsVisible)return BridgeError(id,"activation_not_visible");
            tab.View.Focus();await Task.Delay(120);
            if(!OwnerTabStillPresent(tab)||SelectedOrdinaryTab()!=tab||tab.NavigationEpoch!=epoch693)return BridgeError(id,"selection_changed");
            bool focus693=await tab.View.CoreWebView2.ExecuteScriptAsync("document.hasFocus() && document.visibilityState==='visible'")=="true";
            if(SelectedOrdinaryTab()!=tab||tab.NavigationEpoch!=epoch693)return BridgeError(id,"selection_changed");
            result["tab_id"]=tid;result["active"]=true;result["focused"]=focus693;result["verified"]=focus693;
            result["next_tool"]="browser_page";result["next_arguments"]=new Dictionary<string,object>{{"action","controls"},{"tab_id",tid}};
            if(!focus693){result["ok"]=false;result["error"]="window_focus_required";result["reason"]="Select the browser window manually, then re-read controls.";}
            return result;
        }
        if((op=="close_tab"||op=="move_tab")&&jobs5.Any(j=>j.tab==tid&&(j.state=="running"||j.state=="waiting"&&j.until>DateTime.UtcNow)))return BridgeError(id,"download_busy");
        if(op=="close_tab"||op=="move_tab"){
            if(op=="close_tab"){
                string closeReason692=TabCloseReason692(tab);
                if(closeReason692==null)closeReason692=await CheckClosePage692(tab);
                if(closeReason692!=null){var denied692=BridgeError(id,"tab_close_blocked");denied692["reason"]=closeReason692;denied692["tab_id"]=tid;denied692["next_tool"]="browser_tabs";denied692["next_arguments"]=new Dictionary<string,object>{{"group",tab.Workspace}};return denied692;}
                CloseOwnerTabFromList(tab,true);if(OwnerTabStillPresent(tab))return BridgeError(id,"close_failed");
            }else{
                if(!temporary4.Contains(tid)||MoveSourceReason(tab)!=null||activeWorkspace==tab.Workspace&&agentWorkspaces[tab.Workspace].SelectedId==tid)return BridgeError(id,"only_idle_background_agent_tabs");
                if(group==null||group.Id==OwnerWorkspace||!MoveOrdinaryTabCore(tab,group,true))return BridgeError(id,"move_failed");
                string movedId="ordinary:"+group.Id+":"+tid.Substring(tid.LastIndexOf(':')+1);temporary4.Add(movedId);result["tab_id"]=movedId;
            }
            temporary4.Remove(tid);return result;
        }
        if(op=="status"&&tab.State=="restored"){await RegularTabReady(tid);}
        if(op=="status"){
                await Reconcile619(tab);
                if(tab.View!=null&&tab.View.CoreWebView2!=null){
                    try{
                        var status59=await tab.View.CoreWebView2.ExecuteScriptAsync(@"(()=>({ready:document.readyState,online:navigator.onLine,pdf:document.contentType==='application/pdf',broken_images:[...document.images].filter(e=>e.complete&&!e.naturalWidth).length,disabled:document.querySelectorAll('button:disabled,[aria-disabled=true]').length,invalid:document.querySelectorAll('[aria-invalid=true],input:invalid').length,login_form:!!document.querySelector('input[type=password]'),frames:document.querySelectorAll('iframe').length}))()");
                        result["health"]=json.DeserializeObject(status59);
result["editor"]=json.DeserializeObject(await tab.View.CoreWebView2.ExecuteScriptAsync(@"(()=>{const e=[...document.querySelectorAll('.monaco-editor')].find(x=>x.offsetHeight&&x.offsetWidth&&x.getClientRects().length);return e?{type:'monaco',hint:'browser_page read + offset. browser_tab_find query monaco, then browser_tab_paste_text. Save separately.'}:null})()"));
if(new Uri(tab.View.CoreWebView2.Source).Host=="webconsole.timeweb.ru")result["console"]=json.DeserializeObject(await tab.View.CoreWebView2.ExecuteScriptAsync(@"(()=>({socket:!!(window.tty?.socket?.connected||window.tty?.socket?.socket?.connected),terminal:!!window.term,server_error:document.body.innerText.includes('неизвестная ошибка'),transport:performance.getEntriesByType('resource').filter(e=>e.name.includes('/socket.io/')).slice(-5).map(e=>e.responseStatus)}))()"));
                    }catch{result["health"]="unavailable";}
                }
                result["last_navigation"]=Navigation619(tab);result["state"]=tab.State;result["temporary"]=temporary4.Contains(tid);return result;}
        if(op=="reload"&&tab.View!=null&&tab.View.CoreWebView2!=null){tab.View.CoreWebView2.Reload();result["state"]="requested";return result;}
        tab=await RegularTabReady(tid);if(tab==null)return BridgeError(id,"tab_not_ready");
        var core=tab.View.CoreWebView2;
        if(op=="navigate"){Uri u;if(!OwnerUrl(AgentString(a,"url"),out u)||u.Scheme!="https")return BridgeError(id,"invalid_https_url");core.Navigate(u.AbsoluteUri);result["state"]="requested";return result;}
        if(op=="back"||op=="forward"){
            if(op=="back"&&core.CanGoBack)core.GoBack();else if(op=="forward"&&core.CanGoForward)core.GoForward();else return BridgeError(id,"history_empty");
            result["state"]="requested";return result;
        }
        using(var surface=new RegularTabSurface(tab)){
            await Task.Delay(60);
            if(!OwnerTabStillPresent(tab)||tab.Id!=tid)return BridgeError(id,"tab_changed");
            if(op=="frames"){
                var list=new List<object>();
                foreach(var f in frames5.Where(z=>z.Key.StartsWith(tid+"|")).Take(24).ToArray()){
                    try{var meta=await f.Value.ExecuteScriptAsync("({host:location.hostname,title:document.title.slice(0,100)})");
                    list.Add(new{frame=f.Key.Split('|')[1],info=json.DeserializeObject(meta)});}catch{}
                }
                result["frames"]=list;return result;
            }
            if(op=="document"&&String.IsNullOrEmpty(AgentString(a,"ref"))){
                if(!new Uri(core.Source).AbsolutePath.EndsWith(".pdf",StringComparison.OrdinalIgnoreCase))return BridgeError(id,"pdf_or_link_required");
                var pdf=await Document4(core,id,core.Source);
                if(true.Equals(pdf["ok"])){
                    var file=(string)pdf["path"];
                    jobs5.Add(new Job5{id=Guid.NewGuid().ToString("N"),tab=tab.Id,group=tab.Workspace,state="completed",path=file,bytes=new FileInfo(file).Length,name=Path.GetFileName(file)});
                }
                return pdf;
            }
            if(op=="viewport"||op.StartsWith("point_"))return await Visual5(tab,core,id,a);
            if(op=="download"||op=="transfers"||op=="cancel_download")return await Start5(tab,core,a,id);
            if(op=="click"||op=="double"||op=="key"||op=="drag")Arm5(tab,core);
            if(op=="full"||op=="crop"){
                if(await core.ExecuteScriptAsync("!!document.querySelector('input[type=password],input[autocomplete=one-time-code]')")=="true")return BridgeError(id,"protected_capture");
            }
            if(op=="full")return await Shot4(core,id,null);
            string frameId=AgentString(a,"frame");
            CoreWebView2Frame sub=null;
            if(!String.IsNullOrEmpty(frameId)&&!frames5.TryGetValue(tid+"|"+frameId,out sub))return BridgeError(id,"frame_gone");
            if(sub!=null&&new[]{"double","hover","drag","crop","resource","document"}.Contains(op))return BridgeError(id,"use_viewport");
            Func<string,Task<string>> execute5=source=>sub==null?core.ExecuteScriptAsync(source):sub.ExecuteScriptAsync(source);
            var pending5=execute5(script4+"("+json.Serialize(a)+")");
            if(op=="click"){
                await Task.WhenAny(pending5,Task.Delay(500));await Task.Delay(150);
                if(opened5.ContainsKey(tid))result["new_tab_id"]=opened5[tid];
                if(dialogs5.ContainsKey(tid))result["dialog"]=dialogs5[tid].Kind.ToString();
                if(!pending5.IsCompleted){result["ok"]=false;result["error"]="effect_unknown";result["dispatched"]=null;result["verified"]=false;return result;}
                if(result.Count>2){var click693=json.Deserialize<Dictionary<string,object>>(await pending5);if(click693==null)return BridgeError(id,"effect_unknown");if(!true.Equals(click693["ok"]))return click693;result["dispatched"]=true;result["verified"]=false;return result;}
            }
            var x=json.Deserialize<Dictionary<string,object>>(await pending5);
            if(x==null||!x.ContainsKey("ok"))return BridgeError(id,"page_unavailable");
            x["id"]=id;if(!true.Equals(x["ok"]))return x;
            if(op=="key"&&true.Equals(x["focused"])){
                string k=AgentString(a,"key");var keys=new Dictionary<string,int>{{"Enter",13},{"Tab",9},{"Escape",27},{"Backspace",8},{"ArrowDown",40},{"ArrowUp",38},{"ArrowLeft",37},{"ArrowRight",39},{"Delete",46}};
                if(k=="SelectAll")return x;if(!keys.ContainsKey(k))return BridgeError(id,"invalid_key");
                foreach(var type in new[]{"keyDown","keyUp"})await core.CallDevToolsProtocolMethodAsync("Input.dispatchKeyEvent",json.Serialize(new{type,key=k,code=k,windowsVirtualKeyCode=keys[k],text=type=="keyDown"&&k=="Enter"?"\r":""}));
            }
            if(op=="document")return await Document4(core,id,AgentString(x,"source"));
            if(op=="resource"){
                string src=AgentString(x,"source");
                try{
                    await core.CallDevToolsProtocolMethodAsync("Page.enable","{}");
                    var got=await Resource4(core,id,src);
                    if(true.Equals(got["ok"]))return got;
                }catch{}
                return await Document4(core,id,src,true);
            }
            if(op=="crop"||op=="hover"||op=="double"||op=="drag"){
                var p=(Dictionary<string,object>)x["from"];
                if(op=="crop")return await Shot4(core,id,p);
                double l=Convert.ToDouble(p["x"]),t=Convert.ToDouble(p["y"]);
                await Mouse4(core,"mouseMoved",l,t,0,0);
                if(op=="double")for(int i=1;i<=2;i++){await Mouse4(core,"mousePressed",l,t,1,i);await Mouse4(core,"mouseReleased",l,t,0,i);}
                if(op=="drag"){
                    var end=x["to"] as Dictionary<string,object>;if(end==null)return BridgeError(id,"target_missing");
                    double r=Convert.ToDouble(end["x"]),b=Convert.ToDouble(end["y"]);
                    await Mouse4(core,"mousePressed",l,t,1,1);
                    try{for(int j=1;j<=10;j++)await Mouse4(core,"mouseMoved",l+(r-l)*j/10,t+(b-t)*j/10,1,0);}
                    finally{await Mouse4(core,"mouseReleased",r,b,0,1);}
                }
            }
            return x;
        }
    }
    Task<string> Mouse4(CoreWebView2 core,string type,double x,double y,int buttons,int clickCount){
        return core.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent",json.Serialize(new{type,x,y,buttons,clickCount,button=type=="mouseMoved"&&buttons==0?"none":"left"}));
    }
    async Task<Dictionary<string,object>> Shot4(CoreWebView2 core,string id,Dictionary<string,object> p){
        var metrics=json.Deserialize<Dictionary<string,object>>(await core.CallDevToolsProtocolMethodAsync("Page.getLayoutMetrics","{}"));
        var m=(Dictionary<string,object>)metrics["cssContentSize"];var v=(Dictionary<string,object>)metrics["cssVisualViewport"];
        double width=Convert.ToDouble((p??m)["width"]),height=Convert.ToDouble((p??m)["height"]);
        double x=p==null?0:Convert.ToDouble(p["x"])-width/2+Convert.ToDouble(v["pageX"]),y=p==null?0:Convert.ToDouble(p["y"])-height/2+Convert.ToDouble(v["pageY"]);
        if(width<1||height<1||width*height>40000000||height>30000||width>12000)return BridgeError(id,"capture_too_large");
        var reader=new System.Web.Script.Serialization.JavaScriptSerializer{MaxJsonLength=12000000};
        var obj=reader.Deserialize<Dictionary<string,object>>(await core.CallDevToolsProtocolMethodAsync("Page.captureScreenshot",json.Serialize(new{format="jpeg",quality=80,captureBeyondViewport=true,clip=new{x,y,width,height,scale=1}})));
        var bytes=Convert.FromBase64String((string)obj["data"]);if(bytes.Length>6291456)return BridgeError(id,"capture_too_large");
        var dir=Path.Combine(Path.GetTempPath(),"neona-browser-mcp-visual");Directory.CreateDirectory(dir);
        var path=Path.Combine(dir,"NeonaVisual-"+Guid.NewGuid().ToString("N")+".jpg");File.WriteAllBytes(path,bytes);
        return new Dictionary<string,object>{{"id",id},{"ok",true},{"image_path",path},{"width",width},{"height",height}};
    }
    async Task<Dictionary<string,object>> Resource4(CoreWebView2 core,string id,string url){
        if(!url.StartsWith("https://",StringComparison.OrdinalIgnoreCase))return BridgeError(id,"resource_unavailable");
        var b=await ImageBytes60(core,url,new System.Drawing.Point(),1.0);
        var path=Path.Combine(Exchange5(core),"image-"+Guid.NewGuid().ToString("N")+Format60(b));
        WriteImage60(path,b,false);
        return new Dictionary<string,object>{{"id",id},{"ok",true},{"path",path},{"bytes",b.Length}};
    }
    
    async Task<Dictionary<string,object>> Document4(CoreWebView2 core,string id,string url,bool image=false){
        var u=new Uri(url);var current=new Uri(core.Source);
        if(u.Scheme!="https"||current.GetLeftPart(UriPartial.Authority)!=u.GetLeftPart(UriPartial.Authority)||u.UserInfo!="")return BridgeError(id,"same_origin_only");
        var expression=@"(async()=>{try{let r=await fetch("+json.Serialize(url)+@",{redirect:'error',mode:'same-origin',signal:AbortSignal.timeout(6000)});let m=r.headers.get('content-type')?.split(';')[0];if(!r.ok||!['application/pdf','text/plain','text/csv','image/jpeg','image/webp','image/png','image/gif','image/avif'].includes(m))return null;let b=r.body.getReader(),size=0,parts=[];while(true){let p=await b.read();if(p.done)break;if((size+=p.value.length)>8388608){b.cancel();return null}parts.push(p.value)}return await new Promise(done=>{let f=new FileReader();f.onload=()=>done({mime:m,data:f.result.split(',')[1]});f.readAsDataURL(new Blob(parts))})}catch{return null}})()";
        var reader=new System.Web.Script.Serialization.JavaScriptSerializer{MaxJsonLength=14000000};
        var raw=reader.Deserialize<Dictionary<string,object>>(await core.CallDevToolsProtocolMethodAsync("Runtime.evaluate",json.Serialize(new{expression,awaitPromise=true,returnByValue=true})));
        var answer=(Dictionary<string,object>)raw["result"];object val;
        if(!answer.TryGetValue("value",out val)||val==null)return BridgeError(id,"unsupported_or_large_document");
        var obj=(Dictionary<string,object>)val;var bytes=Convert.FromBase64String((string)obj["data"]);
        string mime=(string)obj["mime"];
        if(image!=mime.StartsWith("image/")||bytes.Length==0)return BridgeError(id,"resource_type_mismatch");
        if(mime=="application/pdf"&&(bytes.Length<100||Encoding.ASCII.GetString(bytes,0,5)!="%PDF-"||!Encoding.ASCII.GetString(bytes,Math.Max(0,bytes.Length-1024),Math.Min(bytes.Length,1024)).Contains("%%EOF")))return BridgeError(id,"invalid_pdf");
        var ext=new Dictionary<string,string>{{"image/jpeg","jpg"},{"image/png","png"},{"image/webp","webp"},{"image/gif","gif"},{"image/avif","avif"},{"application/pdf","pdf"},{"text/plain","txt"},{"text/csv","csv"}}[(string)obj["mime"]];
        var dir=Exchange5(core);
        var path=Path.Combine(dir,(image?"image-":"document-")+Guid.NewGuid().ToString("N")+"."+ext);File.WriteAllBytes(path,bytes);
        return new Dictionary<string,object>{{"id",id},{"ok",true},{"path",path},{"bytes",bytes.Length}};
    }

    // Медиа в текущем слоте. Номер действует до следующего запроса списка.
    bool paused57;
    readonly Dictionary<string,string> media57=new Dictionary<string,string>();
    // Вложения конкретной карточки VK. Отдельная область ссылок для каждого слота.
    readonly string scope664="__vk664"+Guid.NewGuid().ToString("N");
    async Task<Dictionary<string,object>> Scoped664(string id,string key,string query){
        WebView2 v;CoreWebView2 core;
        if(!await BridgeEnsureSlotReady(key)||!BridgeSlotReady(key,out v,out core))return BridgeError(id,"slot_not_open");
        var url=core.Source;
        using(var surface=new BridgeSlotSurface(frames[key],selected!=key||frames[key].Visibility!=Visibility.Visible)){
            if(!key.StartsWith("vk:")||core.Profile.ProfileName!=key.Replace(':','-')||!WorkingUrlAllowed(key,url)||paused57||
               !System.Text.RegularExpressions.Regex.IsMatch(query,@"^@vk:(?:post-media(?::-?[1-9][0-9]{0,15}_[1-9][0-9]{0,15})?|post-file:-?[1-9][0-9]{0,15}_[1-9][0-9]{0,15}:[a-f0-9]{32})\z"))return BridgeError(id,"scoped_media_unverified");
            string tmp="__vkfile"+Guid.NewGuid().ToString("N");
            string script=@"(async()=>{
const [_,op,pid,ref]=QUERY.split(':'),key=STORE,tmp=TEMP;
const bad=reason=>({error:'scoped_media_unverified',reason,post_id:pid||null,count:null});
if(!['vk.ru','vk.com'].includes(location.hostname)||document.querySelector('input[type=password]'))return bad('page');
const selector='[data-post-id],[data-suggested-post-id],[id^=post],[id^=suggest],article,[data-testid=post]';
const deny='[role=menu],nav,aside,header,[data-ad-id],[data-comment-id],[id^=reply],[class*=wall_reply],[class*=Avatar],[class*=Recommend],[class*=Vertical],[class*=Comment],[class*=Repost],[class*=CopyPost],[class*=PostHeader],[class*=PostFooter],[class*=LinkPreview],[class*=Advertising],[data-testid*=recommend],[data-testid*=advert]';
const visible=e=>e.isConnected&&e.getClientRects().length&&getComputedStyle(e).visibility!=='hidden'&&!e.closest('[hidden],[aria-hidden=true]');
const direct=e=>[e.dataset.postId,e.dataset.suggestedPostId,(e.id.match(/^(?:post|suggest_?)(-?\d+_\d+)$/)||[])[1]].filter(x=>/^-?[1-9]\d*_[1-9]\d*$/.test(x));
const idsFor=e=>{
 let ids=new Set(direct(e));
 if(ids.size)return ids;
 // Same bounded candidate family as @posts; unlike @posts, require a unique
 // same-origin permalink that belongs to this card rather than a nested card.
 for(const a of e.querySelectorAll('a[href*=""/wall""]')){
  let m=a.pathname.match(/^\/wall(-?\d+_\d+)$/);
  if(m&&a.origin===location.origin&&a.closest(selector)===e&&!a.closest('[data-comment-id],[id^=reply]'))ids.add(m[1]);
 }
 return ids;
};
const roots=()=>{
 const byId=new Map();
 for(const e of document.querySelectorAll(selector)){
  if(!visible(e)||e.closest(deny))continue;
  const ids=idsFor(e);if(ids.size!==1)continue;
  const id=[...ids][0];if(!byId.has(id))byId.set(id,[]);byId.get(id).push(e);
 }
 // Same record may have nested wrappers with its ID; retain the outer record
 // only when the wrappers are one containment chain, never separate matches.
 for(const [id,nodes] of byId){
  const distinct=[...new Set(nodes)],outer=distinct.filter(x=>!distinct.some(y=>y!==x&&y.contains(x)));
  if(outer.length===1&&distinct.every(x=>outer[0].contains(x)))byId.set(id,outer);
  else byId.set(id,distinct);
 }
 return byId;
};
const diagnostics=()=>[...document.querySelectorAll(selector)].slice(0,40).map(e=>({tag:e.tagName,id:direct(e),link_ids:[...idsFor(e)],visible:!!visible(e),excluded:!!e.closest(deny)}));
const kind=e=>e.matches('[data-suggested-post-id],[id^=suggest]')||/предложен|опубликовать/i.test(e.innerText)&&/отклонить|предложен/i.test(e.innerText)||/suggest/i.test(location.pathname+location.search)?'suggested':'wall';
const all=roots();
if(!pid){let posts=[...all].filter(([id,a])=>a.length===1).slice(0,60).map(([post_id,[e]])=>({post_id,status:kind(e),text:e.innerText.slice(0,180)}));return posts.length?{posts}:{...bad('no_stable_post_ids'),candidates:diagnostics()}}
const matches=all.get(pid)||[];
if(matches.length!==1)return {...bad('missing_or_ambiguous_post'),candidates:diagnostics()};
const root=matches[0],status=kind(root),page=location.href;
const belongs=e=>{for(let p=e;p&&p!==root;p=p.parentElement){
 if(p.matches(deny))return false;
 if(p.matches(selector)){let ids=idsFor(p);if(ids.size&&!(ids.size===1&&ids.has(pid)))return false;if(!ids.size&&p.matches('article,[data-testid=post],[data-post-id],[data-suggested-post-id]'))return false}}
 return root.contains(e)};
const block='[data-testid*=attachment i],[class*=Attachment],[class*=PhotoGrid],[class*=MediaGrid],[class*=PostMedia],[class*=PostPhoto],[class*=page_post_sized_thumbs],[class*=wall_text],[class*=page_post_thumb],[class*=PostBody]';
const src=e=>e.currentSrc||e.src||'';
const identity=e=>{
 let a=e.closest('a[href]'),m=a&&a.href.startsWith('https://')&&['vk.ru','vk.com'].includes(a.hostname)&&((a.pathname+' '+(a.searchParams?.get('z')||new URL(a.href).searchParams.get('z')||'')).match(/(?:^\/| )(photo|video|clip|audio)(-?\d+_\d+)(?:$|[ /?])/));
 let p=e.closest('[data-photo-id],[data-video-id]'),d=p&&(p.dataset.photoId||p.dataset.videoId);
 if(m)return m[1]+m[2];
 if(d&&/^-?\d+_\d+$/.test(d))return (p.dataset.photoId?'photo':'video')+d;
 return null};
// The carousel exposes stable photo IDs even before hidden slides load.
// Count the exact cards only when the visible N/M indicator agrees with the unique IDs.
const carouselSizes=()=>[...root.querySelectorAll('span,div')].filter(e=>belongs(e)&&!e.children.length&&visible(e)&&/^\d{1,2}\/\d{1,2}$/.test((e.innerText||'').trim())).map(e=>Number((e.innerText||'').trim().split('/')[1]));
const knownPhotos=()=>new Set([...root.querySelectorAll('img')].filter(belongs).map(identity).filter(x=>x&&x.startsWith('photo')));
const provenCarousel=()=>{let ns=carouselSizes(),ids=knownPhotos();return ns.length===1&&ns[0]>=2&&ns[0]<=20&&ids.size===ns[0]?ns[0]:0};
const photoProof=new Map();
if(provenCarousel()){
 const jobs=[...root.querySelectorAll('img')].filter(e=>belongs(e)&&identity(e)?.startsWith('photo')&&(!e.complete||!e.naturalWidth));
 await Promise.all(jobs.map(async e=>{
  const id=identity(e);let url=src(e);
  if(!/^https:\/\//.test(url))return;
  if(!e.complete)e.loading='eager';
  const probe=new Image();probe.loading='eager';probe.referrerPolicy=e.referrerPolicy||'no-referrer';
  await new Promise(resolve=>{let done=false;const end=()=>{if(done)return;done=true;clearTimeout(timer);probe.onload=null;probe.onerror=null;if(probe.naturalWidth&&probe.naturalHeight&&belongs(e)&&identity(e)===id&&src(e)===url)photoProof.set(e,{url,id,width:probe.naturalWidth,height:probe.naturalHeight});resolve()};const timer=setTimeout(end,3500);probe.onload=end;probe.onerror=end;probe.src=url});
 }));
}
const scan=()=>{
 if(location.href!==page||!visible(root)||kind(root)!==status)return null;
 let r=roots().get(pid);if(!r||r.length!==1||r[0]!==root)return null;
 if([...root.querySelectorAll('[aria-busy=true],[role=progressbar],[class*=Skeleton],[class*=skeleton],[class*=ShowMorePhotos]')].some(e=>belongs(e)&&visible(e)))return null;
 let list=new Map(),carousel=provenCarousel();
 for(let e of root.querySelectorAll('img,video,audio')){
 if(!belongs(e)||/avatar|emoji|icon|sticker|обложка пункта меню/i.test([e.className,e.alt,e.ariaLabel].join(' ')))continue;
 let id=identity(e),box=e.closest(block);
 if(!id&&(!box||!root.contains(box))) {
 if(e.tagName!=='IMG'||Math.max(e.clientWidth,e.clientHeight)>95)return null;
 continue}
 if(!id&&e.closest('a[href]'))return null;
 let url=src(e),type=e.tagName==='IMG'?'photo':e.tagName.toLowerCase();
 if(type==='photo'&&id&&!id.startsWith('photo')){if(!root.querySelector('video,audio'))return null;continue}
 let urlOK=!!url&&/^https:\/\//.test(url)&&!(e.dataset.src&&e.dataset.src!==url&&!e.currentSrc);
 let w=e.naturalWidth||e.videoWidth||0,h=e.naturalHeight||e.videoHeight||0,proof=photoProof.get(e);
 if(type==='photo'&&(!e.complete||!w||!h)&&proof&&proof.id===id&&proof.url===url){w=proof.width;h=proof.height}
 let available=urlOK&&(type!=='photo'||((e.complete||!!proof)&&w>0&&h>0&&!(e.dataset.src&&e.dataset.src!==url&&w<=64)));
 if(!available&&!(carousel&&type==='photo'&&id&&id.startsWith('photo')))return null;
 if(!id&&(type!=='photo'||Math.min(w,h)<90||!visible(e)))return null;
 if(!id)id='src:'+url;
 let old=list.get(id);
 if(old&&old.type!==type)return null;
 if(!old||old.width*old.height<w*h||!old.available&&available)list.set(id,{id,e,url,type,width:available?w:0,height:available?h:0,available:!!available})}
 for(let a of root.querySelectorAll('a[href*=""/photo""],a[href*=""/video""],a[href*=""/clip""],[data-photo-id],[data-video-id]')){
 if(!belongs(a))continue;
 let id=identity(a);if(id&&!list.has(id))return null}
 if([...root.querySelectorAll('[style*=background-image],[data-testid*=document_attachment],[class*=DocAttachment]')].some(e=>belongs(e)&&e.closest(block)&&!e.querySelector('img,video')&&!list.has(identity(e))&&Math.min(e.clientWidth,e.clientHeight)>60))return null;
 let counts=[root,...root.querySelectorAll('[data-attachments-count],[data-attachment-count]')].filter(belongs).map(e=>e.dataset.attachmentsCount??e.dataset.attachmentCount).filter(v=>v!=null);
 if(counts.some(v=>Number(v)!==list.size)||!list.size&&!counts.includes('0'))return null;
 if([...root.querySelectorAll('[aria-setsize]')].some(e=>belongs(e)&&e.closest(block)&&+e.getAttribute('aria-setsize')>list.size))return null;
 if(carousel&&list.size!==carousel)return null;
 return [...list.values()]};
const same=(a,b)=>a&&b&&a.length===b.length&&a.every((v,i)=>v.e===b[i].e&&v.url===b[i].url&&v.id===b[i].id&&v.width===b[i].width&&v.height===b[i].height&&v.available===b[i].available);
let cache=window[key]||(window[key]=new Map());
const now=Date.now();
for(let [k,v] of cache)if(v.until<now||!v.root.isConnected||v.page!==page)cache.delete(k);
let rows=scan();
if(op==='post-media'){
 await new Promise(resolve=>setTimeout(resolve,350));
 let next=scan();if(!same(rows,next))return {...bad('incomplete_or_unproven'),candidate_media:[...root.querySelectorAll('img,video,audio')].filter(belongs).slice(0,12).map(e=>({tag:e.tagName,width:e.naturalWidth||e.videoWidth||0,height:e.naturalHeight||e.videoHeight||0,attachment_block:!!e.closest(block),identity:identity(e)||null,loaded:e.tagName!=='IMG'||e.complete,has_src:!!src(e),loading:e.loading||null,carousel:provenCarousel()}))};
 const old=cache.get(pid);
 if(old&&old.root===root&&same(old.rows,rows))rows=old.rows;
 else for(let v of rows)v.ref=crypto.randomUUID().replaceAll('-','');
 cache.set(pid,{root,page,rows,until:now+300000});
 if(cache.size>64)cache.delete(cache.keys().next().value);
 const complete=rows.every(v=>v.available);
 return {post_id:pid,status,count:rows.length,complete,downloadable_count:rows.filter(v=>v.available).length,warning:complete?null:'incomplete_media_do_not_publish_or_contact_author',attachments:rows.map(v=>({attachment_id:v.available?v.ref:null,source_id:v.id.startsWith('src:')?null:v.id,type:v.type,width:v.width,height:v.height,downloadable:v.available}))}}
let saved=cache.get(pid);
if(!saved||saved.root!==root||!same(saved.rows,rows))return bad('stale_listing');
let v=saved.rows.find(x=>x.ref===ref);if(!v||!v.available)return bad('ref_not_in_post_or_unavailable');
const valid=()=>saved.until>Date.now()&&cache.get(pid)===saved&&same(saved.rows,scan());
try{
 let res=await fetch(v.url,{credentials:'omit',redirect:'error',referrerPolicy:'no-referrer',signal:AbortSignal.timeout(9000)});
 let mime=(res.headers.get('content-type')||'').split(';')[0].toLowerCase();
 if(res.status!==200||!mime.startsWith((v.type==='photo'?'image':v.type)+'/'))return bad('source_unavailable');
 let reader=res.body.getReader(),size=0,chunks=[];
 while(true){let {done,value}=await reader.read();if(done)break;size+=value.length;if(size>33554432){reader.cancel();return bad('over_32MiB')}chunks.push(value)}
 let blob=new Blob(chunks,{type:mime});
 let decodedWidth=v.width,decodedHeight=v.height;
 if(v.type==='photo'){let img=await createImageBitmap(blob);let ok=img.width>0&&img.height>0&&Math.abs(img.width*v.height-img.height*v.width)<=2*Math.max(img.width,img.height,v.width,v.height);decodedWidth=img.width;decodedHeight=img.height;img.close();if(!ok)return {...bad('dimensions_changed'),display_width:v.width,display_height:v.height,decoded_width:decodedWidth,decoded_height:decodedHeight}}
 if(!valid())return bad('post_changed');
 window[tmp]=blob;window[tmp+'Valid']=valid;
 return {post_id:pid,status,attachment_id:ref,type:v.type,width:decodedWidth,height:decodedHeight,display_width:v.width,display_height:v.height,size,mime}
}catch{return bad('source_unavailable')}
})()".Replace("QUERY",json.Serialize(query)).Replace("STORE",json.Serialize(scope664+key)).Replace("TEMP",json.Serialize(tmp));
            Func<string,Task<object>> run=async js=>{
                var raw=await core.CallDevToolsProtocolMethodAsync("Runtime.evaluate",json.Serialize(new{expression=js,awaitPromise=true,returnByValue=true}));
                var obj=(Dictionary<string,object>)json.Deserialize<Dictionary<string,object>>(raw)["result"];
                return obj["value"];
            };
            string partial=null;
            try{
                var result=(Dictionary<string,object>)await run(script);
                if(core.Source!=url||paused57)return BridgeError(id,"scoped_media_unverified");
                if(result.ContainsKey("error")){result["ok"]=false;result["id"]=id;result["slot_id"]=key;return result;}
                result["ok"]=true;result["id"]=id;result["slot_id"]=key;
                if(!result.ContainsKey("size"))return result;
                int size=Convert.ToInt32(result["size"]);
                var types=new Dictionary<string,string>{{"image/jpeg","jpg"},{"image/png","png"},{"image/webp","webp"},{"video/mp4","mp4"},{"video/webm","webm"},{"audio/webm","webm"},{"audio/ogg","ogg"},{"audio/mp4","m4a"},{"audio/mpeg","mp3"},{"audio/wav","wav"}};
                string ext;if(size<100||size>33554432||!types.TryGetValue((string)result["mime"],out ext))return BridgeError(id,"scoped_media_unverified");
                var dir=Directory.CreateDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads","NeonaBrowser",key.Replace(":","-")));
                for(var p=dir;p!=null;p=p.Parent)if((p.Attributes&FileAttributes.ReparsePoint)!=0)return BridgeError(id,"unsafe_folder");
                var j=new Job5{id=Guid.NewGuid().ToString("N"),tab="slot:"+key,group="slot:"+key};
                j.name="media-"+j.id+"."+ext;j.path=Path.Combine(dir.FullName,j.name);partial=j.path+".part";
                using(var f=new FileStream(partial,FileMode.CreateNew,FileAccess.Write)){
                    for(int pos=0;pos<size;pos+=524288){
                        if(paused57||core.Source!=url)return BridgeError(id,"scoped_media_unverified");
                        var encoded=(string)await run("new Promise((ok,no)=>{let r=new FileReader();r.onload=()=>ok(r.result.split(',')[1]);r.onerror=no;r.readAsDataURL(window."+tmp+".slice("+pos+","+(pos+524288)+"))})");
                        var bytes=Convert.FromBase64String(encoded);
                        if(bytes.Length!=Math.Min(size-pos,524288))throw new IOException();
                        if(pos==0&&bytes[0]==77&&bytes[1]==90)throw new IOException();
                        f.Write(bytes,0,bytes.Length);
                    }
                }
                if(new FileInfo(partial).Length!=size||paused57||core.Source!=url)throw new IOException();
                if(!Object.Equals(await run("typeof window."+tmp+"Valid===\u0027function\u0027&&window."+tmp+"Valid()"),true)||paused57||core.Source!=url)return BridgeError(id,"scoped_media_unverified");
                File.Move(partial,j.path);partial=null;j.bytes=size;j.state="completed";jobs5.Add(j);
                result["job"]=j.id;result["state"]=j.state;result["path"]=j.path;return result;
            }catch{return BridgeError(id,"scoped_media_unverified");}
            finally{try{if(partial!=null)File.Delete(partial);await core.ExecuteScriptAsync("delete window."+tmp+";delete window."+tmp+"Valid");}catch{}}
        }
    }

    // VK private dialogs: message-scoped preparation and explicit delete-for-all confirmation.
    readonly string dm666Store="__vkdm666"+Guid.NewGuid().ToString("N");
    async Task<Dictionary<string,object>> Dm666(string id,string key,string command){
        if(!key.StartsWith("vk:")||paused57||!System.Text.RegularExpressions.Regex.IsMatch(command,@"^@vk:(?:dm(?::[1-9][0-9]{0,15})?|dm-(?:prepare|confirm|cancel):[1-9][0-9]{0,15}:[1-9][0-9]{0,15}:[a-f0-9]{24})\z"))return BridgeError(id,"vk_dm_invalid_command");
        WebView2 v;CoreWebView2 core;
        if(!await BridgeEnsureSlotReady(key)||!BridgeSlotReady(key,out v,out core))return BridgeError(id,"slot_not_open");
        var url=core.Source;
        if(core.Profile.ProfileName!=key.Replace(':','-')||!WorkingUrlAllowed(key,url))return BridgeError(id,"vk_profile_mismatch");
        using(var surface=new BridgeSlotSurface(frames[key],selected!=key||frames[key].Visibility!=Visibility.Visible)){
            string script=@"(async()=>{
const cmd=__DM_COMMAND__,key=__DM_STORE__;
const parts=cmd.split(':'),op=parts[1],wanted=parts[2]||'',mid=parts[3]||'',ref=parts[4]||'';
const bad=(reason,extra={})=>({ok:false,error:'vk_dm_unverified',reason,...extra});
const norm=s=>(s||'').replace(/\s+/g,' ').trim();
const vis=e=>!!e&&e.isConnected&&e.getClientRects().length>0&&getComputedStyle(e).visibility!=='hidden'&&!e.closest('[hidden],[aria-hidden=true]');
const peerNow=()=>location.pathname.match(/^\/im\/convo\/([1-9]\d{0,15})\/?$/)?.[1]||'';
const peer=peerNow(),page=location.href;
if(!['vk.ru','vk.com'].includes(location.hostname)||!peer||wanted&&wanted!==peer)return bad('wrong_dialog');
const sole=(arr)=>arr.length===1?arr[0]:null;
const list=sole([...document.querySelectorAll('.ConvoHistory__flow[role=list][aria-label]')].filter(e=>vis(e)&&norm(e.ariaLabel)==='Сообщения'));
const header=sole([...document.querySelectorAll('.ConvoHeader')].filter(vis));
if(!list||!header)return bad('history_or_header_unproven');
const title=norm(header.querySelector('h2,[role=heading]')?.innerText);
if(!title)return bad('recipient_unproven');
const dialogs=()=>[...document.querySelectorAll('[role=alertdialog],[role=dialog][aria-modal=true]')].filter(vis);
const menus=()=>[...document.querySelectorAll('[role=menuitem][data-testid=vkme_messages_action_delete]')].filter(vis);
const rows=()=>[...list.querySelectorAll('article.ConvoHistory__messageBlock')].filter(vis);
const dateOf=a=>{let group=a.closest('.ConvoHistory__dateStack');if(!group||!list.contains(group))return '';let headings=[...group.querySelectorAll('.DateSeparator[role=heading]')].filter(e=>e.closest('.ConvoHistory__dateStack')===group);return headings.length===1?norm(headings[0].innerText).toLowerCase():''};
const describe=a=>{let wrap=a.closest('[data-itemkey]'),textNode=sole([...a.querySelectorAll('[data-testid=vkme_message_text]')]);let out=!!a.closest('.ConvoStack--out')&&!a.closest('.ConvoStack--in');return {peer,id:wrap?.dataset.itemkey||'',out,text:textNode?.innerText||'',day:dateOf(a),author:norm(a.querySelector('.ConvoMessageHeader__authorLink')?.innerText),a,wrap}};
const signature=(x,r)=>({peer:x.peer,id:x.id,out:x.out,text:x.text,day:x.day,ref:r});
const guard=(expected,actual)=>Boolean(expected&&actual&&actual.out===true&&actual.text.trim()&&['сегодня','вчера'].includes(actual.day)&&expected.peer===actual.peer&&expected.id===actual.id&&expected.text===actual.text&&expected.day===actual.day&&expected.ref===actual.ref);
const exact=(id)=>sole(rows().map(describe).filter(x=>x.id===id&&x.wrap&&x.wrap.querySelectorAll('article.ConvoHistory__messageBlock').length===1));
const still=()=>location.href===page&&peerNow()===peer&&list.isConnected&&header.isConnected&&norm(header.querySelector('h2,[role=heading]')?.innerText)===title;
const delay=ms=>new Promise(r=>setTimeout(r,ms));
const poll=async fn=>{for(let i=0;i<18;i++){let x=fn();if(x)return x;await delay(100)}return null};
const state=window[key]||(window[key]={latest:null,prepared:null});
if(op==='dm'){
 if(dialogs().length||menus().length)return bad('existing_menu_or_dialog');
 let current=rows().map(describe),counts=new Map();current.forEach(x=>counts.set(x.id,(counts.get(x.id)||0)+1));
 let found=current.filter(x=>x.out&&/^[1-9]\d{0,15}$/.test(x.id)&&counts.get(x.id)===1&&x.wrap.querySelectorAll('article.ConvoHistory__messageBlock').length===1).slice(-35);
 let items=found.map(x=>{let r=crypto.randomUUID().replaceAll('-','').slice(0,24);return {sig:signature(x,r),a:x.a,wrap:x.wrap,author:x.author}});
 state.latest={page,peer,title,list,items,until:Date.now()+120000};state.prepared=null;
 return {ok:true,peer_id:peer,recipient:title,visible_only:true,outgoing:items.map(x=>({message_id:x.sig.id,text:x.sig.text,date:x.sig.day,author:x.author,ref:x.sig.ref,prepare_element_id:['@vk','dm-prepare',peer,x.sig.id,x.sig.ref].join(':'),eligible_for_prepare:['сегодня','вчера'].includes(x.sig.day)&&x.sig.text.trim().length>0})),next:'Inspect exact recipient and message; prepare only an authorized outgoing message.'}}
const saved=state.latest;
if(!saved||saved.page!==page||saved.peer!==peer||saved.title!==title||saved.list!==list||saved.until<Date.now()||!still())return bad('stale_listing');
const row=saved.items.find(x=>x.sig.id===mid&&x.sig.ref===ref);
const matches=(x)=>x&&row&&x.a===row.a&&x.wrap===row.wrap&&guard(row.sig,signature(x,ref));
if(op==='dm-prepare'){
 if(!row||!matches(exact(mid))||dialogs().length||menus().length||state.prepared)return bad('message_or_ui_changed');
 const a=row.a,more=sole([...a.querySelectorAll('button[data-testid=vkme_messages_actions_button_more]')].filter(e=>vis(e)&&norm(e.ariaLabel)==='Действия с сообщением'&&!e.disabled));
 if(!more)return bad('message_menu_unavailable');
 a.scrollIntoView({block:'center',inline:'nearest'});
 if(!still()||!matches(exact(mid)))return bad('message_changed_after_scroll');
 more.click();
 const del=await poll(()=>sole(menus()));
 if(!del||!still()||!matches(exact(mid))||dialogs().length||norm(del.innerText)!=='Удалить')return bad('target_menu_unproven');
 del.click();
 const d=await poll(()=>sole(dialogs()));
 if(!d||!still()||!matches(exact(mid)))return bad('delete_dialog_unproven_check_history_no_retry');
 const label=()=>norm(document.getElementById(d.getAttribute('aria-labelledby'))?.innerText);
 const checkbox=()=>sole([...d.querySelectorAll('input[type=checkbox]')].filter(e=>!e.disabled));
 const btn=(name)=>sole([...d.querySelectorAll('button')].filter(e=>vis(e)&&norm(e.innerText)===name&&!e.disabled));
 const cancel=()=>{if(d.isConnected&&label()==='Удалить сообщение'){let b=btn('Отмена');if(b)b.click()}};
 let box=checkbox();
 if(d.getAttribute('role')!=='alertdialog'||label()!=='Удалить сообщение'||!norm(d.innerText).includes('Вы действительно хотите удалить сообщение?')||!norm(d.innerText).includes('Удалить для всех')||!box||!btn('Удалить')||!btn('Отмена')){cancel();return bad('delete_for_all_unavailable')};
 if(!box.checked)box.click();
 await delay(120);box=checkbox();
 if(!box||!box.checked||!still()||!matches(exact(mid))||sole(dialogs())!==d){cancel();return bad('delete_for_all_not_checked')};
 let token=crypto.randomUUID().replaceAll('-','').slice(0,24);
 const neighbors=rows().map(describe).filter(x=>x.id!==mid&&x.id).slice(-5).map(x=>({id:x.id,text:x.text}));
 state.prepared={page,peer,title,list,mid,ref,token,d,row,neighbors,until:Date.now()+45000};
 return {ok:true,stage:'prepared_only',peer_id:peer,recipient:title,message_id:mid,text:row.sig.text,delete_for_all:true,confirm_element_id:['@vk','dm-confirm',peer,mid,token].join(':'),cancel_element_id:['@vk','dm-cancel',peer,mid,token].join(':'),expires_seconds:45,deleted:false}}
const p=state.prepared;
if(!p||p.token!==ref||p.mid!==mid||p.page!==page||p.peer!==peer||p.title!==title||p.list!==list||p.until<Date.now()||!still()||sole(dialogs())!==p.d)return bad('stale_confirmation');
const d=p.d,buttons=name=>sole([...d.querySelectorAll('button')].filter(e=>vis(e)&&norm(e.innerText)===name&&!e.disabled));
const titleConfirm=norm(document.getElementById(d.getAttribute('aria-labelledby'))?.innerText);
if(d.getAttribute('role')!=='alertdialog'||titleConfirm!=='Удалить сообщение')return bad('dialog_changed');
if(op==='dm-cancel'){let b=buttons('Отмена');if(!b)return bad('cancel_unavailable');state.prepared=null;b.click();await delay(150);return {ok:!vis(d),cancelled:!vis(d),deleted:false}}
if(op!=='dm-confirm')return bad('unknown_operation');
const fresh=exact(mid);let b=buttons('Удалить'),box=sole([...d.querySelectorAll('input[type=checkbox]')].filter(e=>!e.disabled));
if(!fresh||fresh.a!==p.row.a||fresh.wrap!==p.row.wrap||!guard(p.row.sig,signature(fresh,p.ref))||!box||!box.checked||!norm(d.innerText).includes('Вы действительно хотите удалить сообщение?')||!norm(d.innerText).includes('Удалить для всех')||!b)return bad('confirmation_guard_failed');
state.prepared=null;state.latest=null;
b.click();
for(let i=0;i<25;i++){
 await delay(150);
 if(!still())return bad('navigation_after_submit',{submitted:true,verified:false,do_not_retry:true});
 let current=rows().map(describe),present=current.some(x=>x.id===mid);
 let anchor=p.neighbors.some(n=>current.some(x=>x.id===n.id&&x.text===n.text));
 if(!vis(d)&&!present&&!p.row.a.isConnected&&anchor)return {ok:true,peer_id:peer,message_id:mid,submitted:true,delete_for_all:true,verified:true,verification:'outgoing_message_removed_in_same_dialog',do_not_retry:true}}
return bad('delete_result_unconfirmed',{submitted:true,delete_for_all:true,verified:false,do_not_retry:true})
})()".Replace("__DM_COMMAND__",json.Serialize(command)).Replace("__DM_STORE__",json.Serialize(dm666Store+key));
            try{
                var task=core.CallDevToolsProtocolMethodAsync("Runtime.evaluate",json.Serialize(new{expression=script,awaitPromise=true,returnByValue=true}));
                if(await Task.WhenAny(task,Task.Delay(9000))!=task)return BridgeError(id,"vk_dm_timeout_check_dialog_no_retry");
                var o=json.Deserialize<Dictionary<string,object>>(await task);
                if(core.Source!=url||paused57||o.ContainsKey("exceptionDetails"))return BridgeError(id,"vk_dm_changed_check_history_no_retry");
                var x=(Dictionary<string,object>)((Dictionary<string,object>)o["result"])["value"];
                x["id"]=id;x["slot_id"]=key;x["profile"]=key.Split(':')[1];return x;
            }catch{return BridgeError(id,"vk_dm_failed_check_history_no_retry");}
        }
    }

    // Exact wall post deletion: inspect, prepare menu, one-time confirmation.
    readonly string wallDelete668Store="__vkwall668"+Guid.NewGuid().ToString("N");
    async Task<Dictionary<string,object>> WallDelete668(string id,string key,string command){
        if(!key.StartsWith("vk:")||paused57||!System.Text.RegularExpressions.Regex.IsMatch(command,@"^@vk:(?:post-delete:-[1-9][0-9]{0,15}_[1-9][0-9]{0,15}|post-delete-(?:prepare|confirm|cancel):-[1-9][0-9]{0,15}_[1-9][0-9]{0,15}:[a-f0-9]{24})\z"))return BridgeError(id,"vk_wall_delete_invalid_command");
        WebView2 v;CoreWebView2 core;
        if(!await BridgeEnsureSlotReady(key)||!BridgeSlotReady(key,out v,out core))return BridgeError(id,"slot_not_open");
        var url=core.Source;
        if(core.Profile.ProfileName!=key.Replace(':','-')||!WorkingUrlAllowed(key,url))return BridgeError(id,"vk_profile_mismatch");
        using(var surface=new BridgeSlotSurface(frames[key],selected!=key||frames[key].Visibility!=Visibility.Visible)){
            if(selected!=key)await Task.Delay(220);
            string script=@"(async()=>{
const [_,op,pid,ref]=COMMAND.split(':'),key=STORE,group=pid.slice(1).split('_')[0],page=location.href;
const bad=(reason,extra={})=>({ok:false,error:'vk_wall_delete_unverified',reason,post_id:pid,...extra});
const norm=s=>(s||'').replace(/\s+/g,' ').trim();
const vis=e=>!!e&&e.isConnected&&e.getClientRects().length>0&&getComputedStyle(e).visibility!=='hidden'&&!e.closest('[hidden],[aria-hidden=true],[inert]');
const sole=a=>a.length===1?a[0]:null;
const all=(root,sel)=>[...root.querySelectorAll(sel)].filter(vis);
const delay=ms=>new Promise(r=>setTimeout(r,ms));
const poll=async f=>{for(let i=0;i<20;i++){let x=f();if(x)return x;await delay(100)}return null};
const selector='[data-post-id],[id^=post],article,[data-testid=post]';
const deny='[data-suggested-post-id],[id^=suggest],[data-comment-id],[id^=reply],[class*=Comment],[class*=Repost],[class*=CopyPost],[class*=Recommend],[data-ad-id]';
const direct=e=>[e.getAttribute('data-post-id'),(e.id.match(/^post(-[1-9]\d*_[1-9]\d*)$/)||[])[1]].filter(x=>/^-[1-9]\d*_[1-9]\d*$/.test(x||''));
const ids=e=>{let ds=new Set(direct(e));if(ds.size)return ds;for(let a of e.querySelectorAll('a[href*=""/wall""]')){let m=a.pathname.match(/^\/wall(-[1-9]\d*_[1-9]\d*)$/);if(m&&a.origin===location.origin&&a.closest(selector)===e&&!a.closest(deny))ds.add(m[1])}return ds};
const roots=()=>{let allIds=new Map();for(let e of all(document,selector)){if(e.closest(deny))continue;let ns=ids(e);if(ns.size!==1)continue;let n=[...ns][0];if(!allIds.has(n))allIds.set(n,[]);allIds.get(n).push(e)}for(let [n,arr] of allIds){let outer=arr.filter(x=>!arr.some(y=>x!==y&&y.contains(x)));allIds.set(n,outer.length===1?outer:arr)}return allIds};
const exact=()=>sole(roots().get(pid)||[]);
const groupPath=location.pathname.replace(/\/$/,'');
const numericGroup=groupPath.match(/^\/(?:club|public)([1-9]\d*)$/i);
const pathAllowed=/^\/[A-Za-z0-9_.-]+$/.test(groupPath)&&(!numericGroup||numericGroup[1]===group)&&!/^\/(?:im|feed|wall|suggest|archive)(?:$|[-_])/i.test(groupPath);
const queryKeys=[...new URLSearchParams(location.search).keys()];
const queryAllowed=queryKeys.length===0||(queryKeys.length===1&&queryKeys[0]==='trackcode');
const admin=()=>all(document,'a[href]').some(a=>{
 if(a.origin!==location.origin||norm(a.innerText)!=='Управление'||a.closest(selector))return false;
 const settings=a.pathname.replace(/\/$/,'');
 if(settings===groupPath+'/settings'||new RegExp('^/(?:club|public)'+group+'/settings$','i').test(settings))return true;
 if(!numericGroup||numericGroup[1]!==group)return false;
 const alias=settings.match(/^\/([A-Za-z0-9_.-]+)\/settings$/);
 if(!alias||/^(?:club|public)\d+$/i.test(alias[1]))return false;
 const target=exact();
 return !!target&&[...target.querySelectorAll('a[href]')].some(l=>l.origin===location.origin&&l.pathname.replace(/\/$/,'')==='/'+alias[1]&&!l.closest(deny));
});
const groupRoot=()=>[...roots().keys()].some(n=>n.startsWith('-'+group+'_'));
const inGroup=()=>location.href===page&&['vk.ru','vk.com'].includes(location.hostname)&&pathAllowed&&queryAllowed&&admin()&&groupRoot();
if(!inGroup())return bad('wrong_group_or_admin_not_proven');
const body=e=>norm(e?.innerText).replace(/\b\d+\s*(?:сек|мин|час|дн)\.?\s*назад\b/g,'<time>');
const menus=()=>all(document,'[role=dialog],[role=menu],[role=alertdialog],[aria-modal=true]').filter(e=>norm(e.innerText));
const actions=root=>all(root,'button,[role=button],[aria-haspopup]').filter(e=>[e.ariaLabel,e.title,e.innerText].some(t=>norm(t)==='Действия')&&(!e.closest('[data-post-id]')||direct(e.closest('[data-post-id]')).includes(pid))&&!e.disabled&&!e.closest(deny));
const deleteButton=m=>sole(all(m,'button,[role=button],[role=menuitem]').filter(e=>['Удалить','Удалить запись'].includes(norm(e.innerText))&&!e.disabled&&e.ariaDisabled!=='true'));
const menuOk=m=>m&&((m.getAttribute('role')==='dialog'&&norm(m.ariaLabel)==='Действия')||m.getAttribute('role')==='menu')&&norm(m.innerText).includes('Редактировать')&&!!deleteButton(m);
const token=()=>crypto.randomUUID().replaceAll('-','').slice(0,24);
let state=window[key]||(window[key]={listing:null,prepared:null});
const root=exact();
if(op==='post-delete'){
 if(menus().length)return bad('existing_menu_or_dialog');
 if(!root||!body(root)||!sole(actions(root)))return bad('post_or_menu_not_unique');
 let r=token();state.listing={page,pid,root,text:body(root),ref:r,until:Date.now()+120000};state.prepared=null;
 return {ok:true,stage:'inspect_only',post_id:pid,url:location.origin+'/wall'+pid,post_text:root.innerText,prepare_element_id:['@vk','post-delete-prepare',pid,r].join(':'),deleted:false}
}
const saved=state.listing;
const same=()=>inGroup()&&root&&exact()===root&&root===saved?.root&&body(root)===saved.text&&saved.page===page&&saved.pid===pid&&saved.until>Date.now();
if(op==='post-delete-prepare'){
 if(!saved||saved.ref!==ref||!same()||menus().length||state.prepared)return bad('stale_listing_or_existing_dialog');
 const b=sole(actions(root));if(!b)return bad('post_menu_unavailable');
 b.scrollIntoView({block:'center',inline:'nearest'});await delay(100);
 if(!same()||sole(actions(root))!==b||menus().length)return bad('target_changed');
 b.click();
 const m=await poll(()=>sole(menus().filter(menuOk)));
 if(!m||menus().length!==1||!same()||sole(actions(root))!==b)return bad('target_menu_unproven');
 const del=deleteButton(m),r=token();
 if(!del)return bad('delete_not_available');
 state.prepared={page,pid,root,b,m,del,r,menuText:norm(m.innerText),until:Date.now()+45000};
 return {ok:true,stage:'prepared_only',post_id:pid,url:location.origin+'/wall'+pid,post_text:root.innerText,action:norm(del.innerText),confirm_element_id:['@vk','post-delete-confirm',pid,r].join(':'),cancel_element_id:['@vk','post-delete-cancel',pid,r].join(':'),expires_seconds:45,deleted:false}
}
const p=state.prepared;
if(!saved||!p||p.pid!==pid||p.r!==ref||p.page!==page||p.until<Date.now()||!same()||sole(menus())!==p.m||!menuOk(p.m)||norm(p.m.innerText)!==p.menuText||sole(actions(root))!==p.b||deleteButton(p.m)!==p.del)return bad('stale_confirmation');
if(op==='post-delete-cancel'){state.prepared=null;state.listing=null;p.b.click();await delay(180);return {ok:!vis(p.m),cancelled:!vis(p.m),deleted:false}}
if(op!=='post-delete-confirm')return bad('unknown_operation');
const anchors=[...roots()].filter(([n,a])=>n!==pid&&n.startsWith('-'+group+'_')&&a.length===1).map(([n,a])=>({n,e:a[0]}));
const original=body(root);
state.prepared=null;state.listing=null;
p.del.click();
for(let i=0;i<28;i++){
 await delay(180);
 if(location.href!==page)return bad('navigation_after_submit',{submitted:true,verified:false,do_not_retry:true});
 let d=sole(menus().filter(e=>e!==p.m&&/удалить (?:запись|пост)/i.test(norm(e.innerText))&&/действительно|уверены|подтвердите/i.test(norm(e.innerText))));
 if(d){
  let b=deleteButton(d);
  if(!b||menus().length!==1||!inGroup()||exact()!==root||body(root)!==original)return bad('confirm_dialog_unproven',{submitted:true,verified:false,do_not_retry:true});
  b.click();await delay(220);break
 }
 let x=exact(),a=anchors.some(v=>(roots().get(v.n)||[]).includes(v.e)&&vis(v.e));
 if(a&&!vis(p.m)&&(!x||/\bзапись удалена\b/i.test(body(x))||/\bпост удал[её]н\b/i.test(body(x))||norm(x.innerText)==='Восстановить'))return {ok:true,post_id:pid,submitted:true,verified:true,deleted:true,verification:'same_wall_target_removed_neighbor_present',do_not_retry:true}
}
for(let i=0;i<20;i++){
 await delay(180);let x=exact(),a=anchors.some(v=>(roots().get(v.n)||[]).includes(v.e)&&vis(v.e));
 if(location.href===page&&a&&!vis(p.m)&&(!x||/запись удалена|пост удал[её]н/i.test(body(x))||norm(x.innerText)==='Восстановить'))return {ok:true,post_id:pid,submitted:true,verified:true,deleted:true,verification:'same_wall_target_removed_neighbor_present',do_not_retry:true}
}
return bad('result_unconfirmed_check_wall_no_retry',{submitted:true,verified:false,do_not_retry:true});
})()".Replace("COMMAND",json.Serialize(command)).Replace("STORE",json.Serialize(wallDelete668Store+key));
            try{
                var task=core.CallDevToolsProtocolMethodAsync("Runtime.evaluate",json.Serialize(new{expression=script,awaitPromise=true,returnByValue=true}));
                if(await Task.WhenAny(task,Task.Delay(14000))!=task)return BridgeError(id,"vk_wall_delete_timeout_check_wall_no_retry");
                var o=json.Deserialize<Dictionary<string,object>>(await task);
                if(core.Source!=url||paused57||o.ContainsKey("exceptionDetails"))return BridgeError(id,"vk_wall_delete_changed_check_wall_no_retry");
                var x=(Dictionary<string,object>)((Dictionary<string,object>)o["result"])["value"];
                x["id"]=id;x["slot_id"]=key;x["profile"]=key.Split(':')[1];return x;
            }catch{return BridgeError(id,"vk_wall_delete_failed_check_wall_no_retry");}
        }
    }

    async Task<Dictionary<string,object>> Media57(string id,string key,string query){
        WebView2 v;CoreWebView2 core;
        if(!await BridgeEnsureSlotReady(key)||!BridgeSlotReady(key,out v,out core))return BridgeError(id,"slot_not_open");
        var url=core.Source;
        using(var surface=new BridgeSlotSurface(frames[key],selected!=key||frames[key].Visibility!=Visibility.Visible)){
            await Task.Delay(350);
            var parts=query.Split(':');int n=0;double sec=0;
            if(parts[0]=="@media"){if(!media57.ContainsKey(key))media57[key]=Guid.NewGuid().ToString("N");}
            else if(!media57.ContainsKey(key)||parts.Length<2||!int.TryParse(parts[1],out n)||n<1||n>40)return BridgeError(id,"list_media_first");
            if(parts[0]=="@seek"&&(parts.Length!=3||!double.TryParse(parts[2],System.Globalization.NumberStyles.AllowDecimalPoint,System.Globalization.CultureInfo.InvariantCulture,out sec)||sec<0||sec>86400))return BridgeError(id,"invalid_seconds");
            string token="__neona"+media57[key],tmp="__transfer"+Guid.NewGuid().ToString("N");
            string script=@"(async()=>{
                if(document.querySelector('input[type=password]'))return {error:'sensitive_page'};
                const key=KEY,op=OP,num=NUM,t=SEC;
                if(op==='@media'){
                    let arr=[...document.querySelectorAll('video,audio,img')].filter(e=>{
                        let r=e.getBoundingClientRect();
                        return e.tagName==='AUDIO'?!!e.currentSrc:r.width>=70&&r.height>=70&&r.bottom>0&&r.right>0&&r.top<innerHeight&&r.left<innerWidth&&e.checkVisibility({opacityProperty:true,visibilityProperty:true})
                    }).slice(0,40).map(e=>({e,src:e.currentSrc||e.src}));
                    window[key]=arr;
                    return {items:arr.map(({e,src},i)=>({number:i+1,type:e.tagName,width:e.videoWidth||e.naturalWidth||0,height:e.videoHeight||e.naturalHeight||0,seconds:e.duration||null,time:e.currentTime||0,playing:e.paused===false,source:src.startsWith('blob:')?'blob':src.startsWith('https:')?'https':'other',label:(e.alt||e.getAttribute('aria-label')||'').slice(0,100)}))};
                }
                let item=window[key]?.[num-1],e=item?.e;
                if(!e?.isConnected||item.src!==(e.currentSrc||e.src))return {error:'media_changed'};
                if(op==='@seek'){
                    if(!Number.isFinite(e.duration)||t>e.duration)return {error:'not_seekable'};
                    e.pause();e.currentTime=t;
                    for(let i=0;i<60&&e.seeking;i++)await new Promise(r=>setTimeout(r,50));
                    return e.seeking?{error:'seek_timeout'}:{seconds:e.currentTime};
                }
                if(!/^(blob:https:|https:)/.test(item.src))return {error:'no_direct_source'};
                if(e.tagName==='IMG'&&Math.max(e.naturalWidth,e.naturalHeight)<160)return {error:'thumbnail'};
                try{
                    let res=await fetch(item.src,{signal:AbortSignal.timeout(6000)});
                    if(!res.ok||res.status===206)return {error:'not_complete_file'};
                    let reader=res.body.getReader(),size=0,chunks=[];
                    while(true){let {done,value}=await reader.read();if(done)break;size+=value.length;if(size>33554432){reader.cancel();return {error:'over_32MiB'}}chunks.push(value)}
                    window[TMP]=new Blob(chunks);return {size,mime:(res.headers.get('content-type')||'').split(';')[0].toLowerCase()};
                }catch{return {error:'stream_or_access_restricted'}}
            })()".Replace("KEY",json.Serialize(token)).Replace("OP",json.Serialize(parts[0])).Replace("NUM",n.ToString()).Replace("SEC",sec.ToString(System.Globalization.CultureInfo.InvariantCulture)).Replace("TMP",json.Serialize(tmp));
            Func<string,Task<object>> run=async js=>{
                var raw=await core.CallDevToolsProtocolMethodAsync("Runtime.evaluate",json.Serialize(new{expression=js,awaitPromise=true,returnByValue=true}));
                var obj=(Dictionary<string,object>)json.Deserialize<Dictionary<string,object>>(raw)["result"];
                return obj["value"];
            };
            string partial=null;
            try{
                var result=(Dictionary<string,object>)await run(script);
                if(core.Source!=url||paused57)return BridgeError(id,"changed_or_stopped");
                if(result.ContainsKey("error"))return BridgeError(id,(string)result["error"]);
                result["ok"]=true;result["id"]=id;result["slot_id"]=key;
                if(!result.ContainsKey("size"))return result;
                int size=Convert.ToInt32(result["size"]);
                var types=new Dictionary<string,string>{{"image/jpeg","jpg"},{"image/png","png"},{"image/webp","webp"},{"video/mp4","mp4"},{"video/webm","webm"},{"audio/webm","webm"},{"audio/ogg","ogg"},{"audio/mp4","m4a"},{"audio/mpeg","mp3"},{"audio/wav","wav"}};
                string ext;if(size<100||size>33554432||!types.TryGetValue((string)result["mime"],out ext))return BridgeError(id,"unsupported_media_type");
                var dir=Directory.CreateDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads","NeonaBrowser",key.Replace(":","-")));
                for(var p=dir;p!=null;p=p.Parent)if((p.Attributes&FileAttributes.ReparsePoint)!=0)return BridgeError(id,"unsafe_folder");
                var j=new Job5{id=Guid.NewGuid().ToString("N"),tab="slot:"+key,group="slot:"+key};
                j.name="media-"+j.id+"."+ext;j.path=Path.Combine(dir.FullName,j.name);partial=j.path+".part";
                using(var f=new FileStream(partial,FileMode.CreateNew,FileAccess.Write)){
                    for(int pos=0;pos<size;pos+=524288){
                        if(paused57||core.Source!=url)return BridgeError(id,"changed_or_stopped");
                        var encoded=(string)await run("new Promise((ok,no)=>{let r=new FileReader();r.onload=()=>ok(r.result.split(',')[1]);r.onerror=no;r.readAsDataURL(window."+tmp+".slice("+pos+","+(pos+524288)+"))})");
                        var bytes=Convert.FromBase64String(encoded);
                        if(bytes.Length!=Math.Min(size-pos,524288))throw new IOException();
                        if(pos==0&&bytes[0]==77&&bytes[1]==90)throw new IOException();
                        f.Write(bytes,0,bytes.Length);
                    }
                }
                if(new FileInfo(partial).Length!=size||paused57||core.Source!=url)throw new IOException();
                File.Move(partial,j.path);partial=null;j.bytes=size;j.state="completed";jobs5.Add(j);
                result["job"]=j.id;result["state"]=j.state;result["path"]=j.path;return result;
            }catch{return BridgeError(id,"media_transfer_failed");}
            finally{try{if(partial!=null)File.Delete(partial);await core.ExecuteScriptAsync("delete window."+tmp);}catch{}}
        }
    }
    private void Diagnostics4(){
        var w=new Window{Title="Neona · Управление MCP",Owner=window,Width=700,Height=580};
        var panel=new StackPanel{Margin=new Thickness(14)};w.Content=new ScrollViewer{Content=panel};
        var status=new TextBlock{TextWrapping=TextWrapping.Wrap};var refresh=new Button{Content="Проверить локальное подключение и обновить журнал"};
        panel.Children.Add(refresh);panel.Children.Add(status);
        var directory=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NeonaBrowserControl");Directory.CreateDirectory(directory);
        foreach(var g in agentWorkspaces.Values.ToArray()){
            var row=new StackPanel{Orientation=Orientation.Horizontal};panel.Children.Add(row);
            string file=Path.Combine(directory,g.Id+".mode");
            var mode=new ComboBox{Width=175,ItemsSource=new[]{"Обычный","Только чтение","Стоп","Только обмен"},SelectedIndex=File.Exists(file)?Int32.Parse(File.ReadAllText(file)):0};
            mode.SelectionChanged+=(s,e)=>{if(mode.SelectedIndex>=0)File.WriteAllText(file,mode.SelectedIndex.ToString());};
            row.Children.Add(mode);FolderButton5(row,g.Id);row.Children.Add(new TextBlock{Text="  "+g.Label,VerticalAlignment=VerticalAlignment.Center});
        }
        panel.Children.Add(new TextBlock{Text="Стоп блокирует новые команды. Только обмен ограничивает загрузки выбранной папкой группы.",TextWrapping=TextWrapping.Wrap});
        var log=new TextBlock{TextWrapping=TextWrapping.Wrap};panel.Children.Add(log);
        refresh.Click+=async(s,e)=>{
            try{using(var wc=new System.Net.WebClient()){wc.Proxy=null;wc.Encoding=Encoding.UTF8;
            var raw=await wc.DownloadStringTaskAsync(new Uri("http://127.0.0.1:18787/diagnostics"));
            var data=json.Deserialize<Dictionary<string,object>>(raw);
            status.Text="Neona 6.12 · WebView2 "+CoreWebView2Environment.GetAvailableBrowserVersionString()+"\n"+AgentString(data,"summary");
            log.Text=AgentString(data,"journal");}}
            catch{status.Text="Не удалось проверить локальное подключение";}
        };
        w.Show();refresh.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    
    // Адрес доступен только текущей учётной записи Windows. В журнал не попадает.
    static string Protect41(Uri uri,string id){
        if(uri.AbsoluteUri.Length>6000||uri.Scheme!="https"||uri.UserInfo!=""||System.Text.RegularExpressions.Regex.IsMatch(uri.AbsoluteUri,@"(?i)([?&#](code|token|access_token|id_token|password|session|signature)=|/oauth/|/logout\b)"))return null;
        try{return Convert.ToBase64String(System.Security.Cryptography.ProtectedData.Protect(Encoding.UTF8.GetBytes(Chat694(uri.AbsoluteUri,uri.AbsoluteUri)),Encoding.UTF8.GetBytes(id),System.Security.Cryptography.DataProtectionScope.CurrentUser));}catch{return null;}
    }
    Uri Restore41(Uri origin,string id,string encoded){
        if(String.IsNullOrEmpty(encoded))return origin;
        try{
            var raw=System.Security.Cryptography.ProtectedData.Unprotect(Convert.FromBase64String(encoded),Encoding.UTF8.GetBytes(id),System.Security.Cryptography.DataProtectionScope.CurrentUser);
            Uri u;if(OwnerUrl(Encoding.UTF8.GetString(raw),out u)&&u.Scheme=="https"&&u.GetLeftPart(UriPartial.Authority)==origin.GetLeftPart(UriPartial.Authority))return u;
        }catch{}return origin;
    }
    private const string AgentBridgePipeName="Neona.Browser.Public.v1";

    // ───────── MCP in-memory transfer for long Unicode editor text ─────────
    private sealed class BridgePasteTransfer
    {
        public string Token,Slot,Url,ElementId,ExpectedHash;
        public int ExpectedBytes,ActualBytes,NextSeq;
        public readonly StringBuilder Buffer=new StringBuilder();
        public DateTime Created=DateTime.UtcNow;
    }
    private readonly Dictionary<string,BridgePasteTransfer> bridgePasteTransfers=
        new Dictionary<string,BridgePasteTransfer>(StringComparer.Ordinal);

    private volatile bool agentBridgeStopping;
    private NamedPipeServerStream agentBridgePipe;
    private readonly object agentBridgeLock=new object();
    private readonly HashSet<string> agentBridgeOpened=new HashSet<string>(StringComparer.Ordinal);
    // Existing owner tabs explicitly inspected by the agent stay non-interactive when offscreen.
    private readonly HashSet<string> agentBridgeObserved=new HashSet<string>(StringComparer.Ordinal);
    private readonly HashSet<string> agentBridgeRequests=new HashSet<string>(StringComparer.Ordinal);
    private void StartAgentBridge(){
        if(!working||readonlyConnector||agentParallelTest||ownerAcceptance||stopping)return;
        var thread=new Thread(AgentBridgeLoop){IsBackground=true,Name="Neona browser MCP bridge"};
        thread.Start();
    }
    private void StopAgentBridge(){
        agentBridgeStopping=true;
        lock(agentBridgeLock){try{if(agentBridgePipe!=null)agentBridgePipe.Dispose();}catch{}}
    }
    private static Dictionary<string,object> BridgeError(string id,string code){
        return new Dictionary<string,object>{{"id",id??""},{"ok",false},{"error",code}};
    }
    private void AgentBridgeLoop(){
        var sid=WindowsIdentity.GetCurrent().User;
        var acl=new PipeSecurity();
        acl.SetAccessRuleProtection(true,false);
        acl.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid,null),PipeAccessRights.FullControl,AccessControlType.Deny));
        acl.AddAccessRule(new PipeAccessRule(sid,PipeAccessRights.FullControl,AccessControlType.Allow));
        while(!agentBridgeStopping&&!stopping){
            try{
                using(var pipe=new NamedPipeServerStream(AgentBridgePipeName,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,8192,8192,acl)){
                    lock(agentBridgeLock){if(agentBridgeStopping)return;agentBridgePipe=pipe;}
                    var pending=pipe.BeginWaitForConnection(null,null);
                    while(!pending.AsyncWaitHandle.WaitOne(250)){
                        if(agentBridgeStopping||stopping){try{pipe.Dispose();}catch{}return;}
                    }
                    pipe.EndWaitForConnection(pending);
                    var len=PipeRead(pipe,4);
                    int n=BitConverter.ToInt32(len,0);
                    if(n<2||n>524288)continue;
                    var raw=PipeRead(pipe,n);
                    Dictionary<string,object> command=null;
                    try{command=json.Deserialize<Dictionary<string,object>>(new UTF8Encoding(false,true).GetString(raw));}catch{}
                    var completion=new TaskCompletionSource<Dictionary<string,object>>();
                    window.Dispatcher.BeginInvoke(new Action(async ()=>{
                        try{completion.TrySetResult(await HandleAgentBridgeCommand(command));}
                        catch{completion.TrySetResult(BridgeError(command==null?"":AgentString(command,"id"),"browser_operation_failed"));}
                    }),DispatcherPriority.Normal);
                    Dictionary<string,object> result;
                    if(completion.Task.Wait(12000))result=completion.Task.Result;
                    else result=BridgeError(command==null?"":AgentString(command,"id"),"browser_timeout_no_retry");
                    byte[] answer=Encoding.UTF8.GetBytes(json.Serialize(result));
                    if(answer.Length>32768)answer=Encoding.UTF8.GetBytes(json.Serialize(BridgeError(command==null?"":AgentString(command,"id"),"response_too_large")));
                    PipeWrite(pipe,answer);
                }
            }catch{
                if(agentBridgeStopping||stopping)return;
                Thread.Sleep(150);
            }
            finally{lock(agentBridgeLock){agentBridgePipe=null;}}
        }
    }
    private AgentWorkspace BridgeGroup(string name){
        if(String.IsNullOrWhiteSpace(name)||name.Length>100)return null;
        var matching=agentWorkspaces.Values.Where(w=>!w.Closed &&
            (String.Equals(w.Id,name,StringComparison.Ordinal)||
             String.Equals(w.Label,name.Trim(),StringComparison.OrdinalIgnoreCase))).ToArray();
        return matching.Length==1?matching[0]:null;
    }
    // Отдельная вкладка Dot. Только чтение, подготовка текста и подтверждение своего черновика.
    async Task<Dictionary<string,object>> Dot68(string id,string op,Dictionary<string,object> cmd){
        var ds=DotState36();
          if(ds!="opened"){var err=BridgeError(id,ds);err["hint"]="dot-url.txt beside EXE: https://chatgpt.com/dots/<id> · restart after change · sign into the dedicated Dot tab";return err;}
          if(op=="tab_screenshot"){
            var c=mira64.CoreWebView2;var before=c.Source;
            string check=@"document.readyState!=='loading' && !document.querySelector('input[type=password],input[autocomplete=one-time-code],iframe[src*=auth]') && !!document.querySelector('main,[contenteditable=true],#prompt-textarea')";
            if(await c.ExecuteScriptAsync(check)!="true")return BridgeError(id,"dot_capture_not_ready_or_sensitive");
            var shot=await c.CallDevToolsProtocolMethodAsync("Page.captureScreenshot","{\"format\":\"jpeg\",\"quality\":76,\"captureBeyondViewport\":false}");
            if(ds!=DotState36()||before!=c.Source||await c.ExecuteScriptAsync(check)!="true")return BridgeError(id,"dot_changed_during_capture");
            var data=Convert.FromBase64String((string)json.Deserialize<Dictionary<string,object>>(shot)["data"]);
            if(data.Length<500||data.Length>6291456||data[0]!=255||data[1]!=216)return BridgeError(id,"dot_capture_invalid");
            var dir=Path.Combine(Path.GetTempPath(),"neona-browser-mcp-visual");Directory.CreateDirectory(dir);
            var file=Path.Combine(dir,"NeonaVisual-"+Guid.NewGuid().ToString("N")+".jpg");File.WriteAllBytes(file,data);
            return new Dictionary<string,object>{{"ok",true},{"id",id},{"tab_id","mira:dot"},{"mime_type","image/jpeg"},{"image_path",file},{"image_bytes",data.Length}};
          }
          if(!new[]{"read_tab","tab_find","tab_type","tab_paste_text","tab_click"}.Contains(op))return BridgeError(id,"mira_unsupported");
        
        await Name620();if(DotState36()!="opened")return BridgeError(id,"dot_url_mismatch");var arg=new {op,url=mira64.CoreWebView2.Source,dotTitle=DotTitle620,busy=phase64!="wait"&&phase64!="off",eid=AgentString(cmd,"element_id")??"",text=AgentString(cmd,"text")??"",query=AgentString(cmd,"query")??""};
        var raw=await mira64.CoreWebView2.ExecuteScriptAsync(@"(a=>{
const fail=error=>({ok:false,error});
if(location.href!==a.url)return fail('mira_wrong_page');
const visible=e=>e.getClientRects().length&&getComputedStyle(e).visibility==='visible'&&!e.closest('[aria-hidden=true]');
const buttons=[...document.querySelectorAll('button')].filter(visible);
const label=e=>(e.getAttribute('aria-label')||e.title||e.textContent||'').trim();
const by=r=>buttons.filter(e=>r.test(label(e)));
if(!by(/^(Открыть профиль .+|Open .+ profile)$/i).length&&!document.querySelector('#prompt-textarea')&&!by(/^(Диктовать|Dictate)$/i).length)return fail('mira_login_required');
const busy=a.busy||by(/диктовку|dictation/i).length>0;
const sends=by(/^(Отправить( сообщение)?|Send( message)?)$/i);
const mic=by(/^(Диктовать|Dictate)$/i)[0],send=sends.length===1?sends[0]:null;
const anchor=mic||send;
const boxes=[...document.querySelectorAll('textarea,#prompt-textarea,[contenteditable=true]')].filter(e=>visible(e)&&!e.disabled&&!e.readOnly&&!e.closest('[role=dialog]'));
const gap=e=>Math.abs(e.getBoundingClientRect().bottom-anchor.getBoundingClientRect().bottom);
const box=anchor&&boxes.sort((x,y)=>gap(x)-gap(y))[0];
const ready=box&&gap(box)<220&&!busy&&!document.querySelector('[role=dialog][aria-modal=true]');
const read=()=>('value' in box?box.value:box.innerText).replace(/\r\n/g,'\n').trim();
const enabled=send&&!send.disabled&&send.getAttribute('aria-disabled')!=='true';
const state=window.__neonaDot68||(window.__neonaDot68={});
const ref=()=> 'neona-tab-'+crypto.randomUUID().replaceAll('-','').slice(0,10)+'-1';
const safe=()=>ready&&state.box===box&&state.text===read()&&!!state.text;
if(a.op==='tab_click'){
 if(!safe()||!enabled||!state.submit||state.submit!==a.eid)return fail('mira_stale_or_busy');
 state.submit=null;state.text=null;send.click();return {ok:true,clicked:true,verify:'browser_read before any retry'}
}
if(a.op==='tab_type'||a.op==='tab_paste_text'){
 if(!ready||!mic||!state.input||state.input!==a.eid||state.target!==box||read()||enabled||!a.text.trim())return fail('mira_draft_busy_or_stale');
 state.input=null;state.submit=null;state.text=null;
 if(box instanceof HTMLTextAreaElement){
 Object.getOwnPropertyDescriptor(HTMLTextAreaElement.prototype,'value').set.call(box,a.text);
 box.dispatchEvent(new Event('input',{bubbles:true}))
 }else if(box.isContentEditable){
 box.focus({preventScroll:true});document.execCommand('insertText',false,a.text)
 }else return fail('mira_unknown_editor');
 if(read()!==a.text.trim())return fail('mira_verify_draft');
 state.box=box;state.text=read();state.submit=ref();
 return {ok:true,inserted:true,sent:false,send_element_id:state.submit}
}
const elements=[];
if(ready&&mic&&!read()&&!enabled){
 if(!state.input||state.target!==box){state.input=ref();state.target=box}
 elements.push({element_id:state.input,role:'textbox',label:'Сообщение Dot'})
}
if(safe()&&enabled&&state.submit)elements.push({element_id:state.submit,role:'button',label:'Отправить'});
const root=document.querySelector('main')||document.body;
const history=[...root.querySelectorAll('article,[data-message-author-role]')].filter(e=>visible(e)&&!e.querySelector('[contenteditable=true],textarea')&&!e.closest('[contenteditable=true]'));
const lines=(history.length?history.filter(e=>!e.parentElement.closest('article,[data-message-author-role]')).map(e=>e.innerText).join('\n'):root.innerText.replace(box&&read()||'\u0000','')).split('\n').filter(l=>!a.query||l.toLowerCase().includes(a.query.toLowerCase()));
return {ok:true,title:a.dotTitle,busy,has_draft:!!(ready&&read()),text:lines.join('\n').slice(-4000),elements}
})("+json.Serialize(arg)+")");
        var result=json.Deserialize<Dictionary<string,object>>(raw);
        if(result==null)return BridgeError(id,"mira_dom_failed");
        result["id"]=id;result["tab_id"]="mira:dot";return result;
    }
    private Dictionary<string,object> BridgeGroups(string id){
        return new Dictionary<string,object>{
            {"id",id},{"ok",true},
            {"groups",agentWorkspaces.Values.Where(w=>!w.Closed).Select(w=>
                new Dictionary<string,object>{
                    {"id",w.Id},{"name",w.Label},{"ungrouped",w.Id==OwnerWorkspace},
                    {"tabs",publicAgentTabs.Values.Count(t=>t.Workspace==w.Id)}
                }).ToArray()}
        };
    }
    // Проверяем текущий документ независимо от результата перехода. Без чтения содержимого в журнал.
    private static async Task<string> Probe619(CoreWebView2 core){
        var raw=await core.ExecuteScriptAsync(@"(()=>{
          const d=document, b=d.body, n=performance.getEntriesByType('navigation')[0];
          if(!/^https?:$/.test(location.protocol)||d.documentURI!==location.href||d.querySelector('#main-frame-error,.neterror #errorPageContainer'))return 'error_page';
          if(d.readyState!=='complete'||!b)return 'incomplete';
          if(n&&n.responseStatus>=400)return 'http_error';
          if(!b.innerText.trim()&&!b.querySelector('img,video,canvas,iframe,embed,input,button,svg'))return 'empty';
          return location.href;
        })()");
        var url=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<string>(raw);
        if(String.IsNullOrEmpty(url))return "unavailable";
        if(!url.StartsWith("http:",StringComparison.Ordinal)&&!url.StartsWith("https:",StringComparison.Ordinal))return url;
        return url==core.Source?"live_document":"source_changed";
    }
    private async Task Reconcile619(PublicAgentTab t){
        if(!t.OwnerPersistent||!t.Manual||t.PopupPending||t.PopupBlankAllowed||t.Nav619!="failed"||t.State!="failed")return;
        long epoch=t.NavigationEpoch;ulong nav=t.NavigationId;
        try{
            var c=t.View.CoreWebView2;
            if(c==null)return;
            string source=c.Source;
            var check=Probe619(c);
            string proof=await Task.WhenAny(check,Task.Delay(1500))==check?await check:"probe_timeout";
            if(stopping||!OwnerTabStillPresent(t)||t.NavigationEpoch!=epoch||nav!=t.NavigationId||t.View.CoreWebView2!=c||c.Source!=source||t.State!="failed")return;
            t.Evidence619=t.ErrorPage619?"error_page":t.Http619>=400?"http_error":proof;
            Uri allowed;
            if(t.Evidence619=="live_document"&&OwnerUrl(source,out allowed)&&allowed.AbsoluteUri==t.Url){
                t.State="loaded";
                OwnerDiagnostic("navigation_failed_document_available");
            }
        }catch{if(t.NavigationEpoch==epoch&&t.State=="failed")t.Evidence619="probe_unavailable";}
    }
    private static object Navigation619(PublicAgentTab t){
        return new {state=t.Nav619,id=t.NavigationId.ToString(),error=t.Error619,http_status=t.Http619,last_error=t.LastError619,document_check=t.Evidence619};
    }
    private static string ChatRef45(string value){
         Uri u;Guid g;
         if(!Uri.TryCreate(value,UriKind.Absolute,out u)||u.Scheme!="https"||!u.IsDefaultPort||u.Host!="chatgpt.com"||u.UserInfo!="")return "";
         var m=System.Text.RegularExpressions.Regex.Match(u.AbsolutePath,@"^/(?:g/[^/]+/)?c/([a-fA-F0-9-]{36})/?$");
         if(!m.Success||!Guid.TryParseExact(m.Groups[1].Value,"D",out g))return "";
         using(var sha=System.Security.Cryptography.SHA256.Create())return "chat-"+BitConverter.ToString(sha.ComputeHash(g.ToByteArray()),0,16).Replace("-","").ToLowerInvariant();
     }
     // Expose only a recognized ChatGPT conversation path. Entire URL query,
    // fragment, userinfo and arbitrary website paths remain private.
    private static bool SafeChatPath669(string value){
        Uri u; Guid g;
        if(!Uri.TryCreate(value,UriKind.Absolute,out u)||u.Scheme!="https"||!u.IsDefaultPort||u.Host!="chatgpt.com"||u.UserInfo!="")return false;
        var m=System.Text.RegularExpressions.Regex.Match(u.AbsolutePath,@"^/(?:g/g-p-[a-fA-F0-9]{32}(?:-[a-zA-Z0-9_-]{1,100})?/)?c/([a-fA-F0-9-]{36})/?$");
        return m.Success&&Guid.TryParseExact(m.Groups[1].Value,"D",out g);
    }
    private static string SafeTabAddress669(string value){
        Uri u;if(!Uri.TryCreate(value,UriKind.Absolute,out u)||(u.Scheme!="http"&&u.Scheme!="https")||u.UserInfo!="")return "";
        return SafeChatPath669(value)?u.GetLeftPart(UriPartial.Authority)+u.AbsolutePath:u.GetLeftPart(UriPartial.Authority)+"/";
    }
    private static bool SameSiteRoot669(Uri requested,string value){
        Uri actual;if(!Uri.TryCreate(value,UriKind.Absolute,out actual)||actual.Scheme!="https"||actual.UserInfo!=""||!actual.IsDefaultPort||!requested.IsDefaultPort)return false;
        if(String.Equals(actual.Host,requested.Host,StringComparison.OrdinalIgnoreCase))return true;
        Func<string,bool> pin=h=>h=="pinterest.com"||h.EndsWith(".pinterest.com",StringComparison.OrdinalIgnoreCase);
        return pin(actual.Host)&&pin(requested.Host);
    }
    private static string CurrentSource669(PublicAgentTab t){
        return t.View!=null&&t.View.CoreWebView2!=null&&!String.IsNullOrWhiteSpace(t.View.CoreWebView2.Source)&&t.View.CoreWebView2.Source!="about:blank"?t.View.CoreWebView2.Source:t.Url;
    }
    private static string TabUrlScope669(PublicAgentTab t){
        return t.State=="loaded"&&t.View!=null&&t.View.CoreWebView2!=null&&SafeChatPath669(t.View.CoreWebView2.Source)?"current_chat":t.State=="restored"?"stored_not_live":"origin_only";
    }
    private Dictionary<string,object> BridgeTabs(string id,AgentWorkspace w){
        return new Dictionary<string,object>{
            {"id",id},{"ok",true},{"group",w.Label},
            {"tabs",publicAgentTabs.Values.Where(t=>t.Workspace==w.Id)
                .Select(t=>new Dictionary<string,object>{
                    {"tab_id",t.Id},{"url",SafeTabAddress669(CurrentSource669(t))},{"url_scope",TabUrlScope669(t)},
                    {"state",t.State},{"last_navigation",Navigation619(t)},{"chat_ref",t.View==null||t.View.CoreWebView2==null?"":ChatRef45(t.View.CoreWebView2.Source)},{"active_in_group",w.SelectedId==t.Id},{"window_active",window.IsActive},{"active",SelectedOrdinaryTab()==t&&t.Frame!=null&&t.Frame.IsVisible},{"epoch",t.NavigationEpoch},{"owner",t.AgentTemporary692?"agent_temporary":"owner_or_unknown"},
                    {"title",TabCaption(t)},{"agent_opened",t.AgentTemporary692},{"agent_seen_current_session",agentBridgeOpened.Contains(t.Id)},{"close_reason",TabCloseReason692(t)},{"close_requires_page_check",TabCloseReason692(t)==null},{"next_tool",TabCloseReason692(t)==null?"browser_action":null},{"next_arguments",TabCloseReason692(t)==null?new Dictionary<string,object>{{"tab_id",t.Id},{"action","close_tab"}}:null}
                }).ToArray()}
        };
    }
    // A real WebView2 must remain in the WPF visual tree to initialize even
    // when the owner is looking at a different group. Keep agent-created
    // controls 2x2, transparent and non-interactive beneath visible views.
    private void AgentTabVisibility(PublicAgentTab tab,bool selected){
        if(tab==null||tab.Frame==null)return;
        if(selected){
            tab.Frame.Margin=new Thickness(0);tab.Frame.Width=Double.NaN;tab.Frame.Height=Double.NaN;
            tab.Frame.Opacity=1;tab.Frame.IsHitTestVisible=true;
            tab.Frame.HorizontalAlignment=HorizontalAlignment.Stretch;
            tab.Frame.VerticalAlignment=VerticalAlignment.Stretch;
            Panel.SetZIndex(tab.Frame,0);
            tab.Frame.Visibility=Visibility.Visible;
        }else if(agentBridgeOpened.Contains(tab.Id)||agentBridgeObserved.Contains(tab.Id)){
            tab.Frame.Margin=new Thickness(-4096,-4096,0,0);tab.Frame.Width=2;tab.Frame.Height=2;
            tab.Frame.Opacity=0;tab.Frame.IsHitTestVisible=false;
            tab.Frame.HorizontalAlignment=HorizontalAlignment.Left;
            tab.Frame.VerticalAlignment=VerticalAlignment.Top;
            Panel.SetZIndex(tab.Frame,-999);
            tab.Frame.Visibility=Visibility.Visible;
        }else{
            tab.Frame.Visibility=Visibility.Collapsed;
        }
    }


    // Persisted origin is not authority for arbitrary owner tabs. Exact close
    // requires our own unadopted temporary tab, an idle background controller
    // and an affirmative read-only page check. Return reasons, never form data.
    private string TabCloseReason692(PublicAgentTab t){
        if(t==null||!t.AgentTemporary692||t.Workspace==OwnerWorkspace)return "owner_or_unknown_tab";
        if(pinned58.Contains(t.Id))return "pinned_tab";
        string reason=MoveSourceReason(t);if(reason!=null)return reason;
        if(activeWorkspace==t.Workspace&&agentWorkspaces[t.Workspace].SelectedId==t.Id)return "owner_selected_tab";
        if(dialogs5.ContainsKey(t.Id))return "dialog_pending";
        if(jobs5.Any(j=>j.tab==t.Id&&(j.state=="running"||j.state=="waiting"&&j.until>DateTime.UtcNow)))return "download_busy";
        return null;
    }
    private async Task<string> CheckClosePage692(PublicAgentTab t){
        try{
            if(TabCloseReason692(t)!=null)return TabCloseReason692(t);
            if(t.State=="restored"){var ready=await RegularTabReady(t.Id);if(ready==null||!Object.ReferenceEquals(ready,t))return "page_close_check_unavailable";}
            var core=t.View==null?null:t.View.CoreWebView2;
            if(core==null||t.State!="loaded")return "page_close_check_unavailable";
            var closeEpoch693=t.NavigationEpoch;string source=core.Source;const string CloseProbe694=@"(()=>{try{
              if(window.onbeforeunload||document.readyState!=='complete')return 'not_verified';
              if(document.querySelector('input[type=password]'))return 'password';
              if(document.querySelector('dialog[open],[role=dialog],[role=alertdialog]'))return 'dialog';
              if(document.querySelector('button[data-testid=stop-button],[aria-busy=true]'))return 'busy';
              if(Array.from(document.querySelectorAll('*')).some(n=>n.shadowRoot&&n.shadowRoot.querySelector('input,textarea,[contenteditable],iframe,button,[role=dialog],[aria-busy=true]')))return 'not_verified';
              let editor=false;
              for(const e of document.querySelectorAll('textarea,[contenteditable]:not([contenteditable=false]),input:not([type=hidden]):not([type=button]):not([type=submit]):not([type=checkbox]):not([type=radio]),[role=textbox]')){
                if([e.value,e.innerText,e.textContent].some(v=>String(v||'').trim())||(e.files&&e.files.length))return 'nonempty_editor';
                if(e.matches('textarea,[contenteditable=true],[role=textbox]')&&e.getClientRects().length&&getComputedStyle(e).visibility==='visible')editor=true;
              }
              for(const e of document.querySelectorAll('button,[role=button]')){
                if(!e.getClientRects().length||getComputedStyle(e).visibility==='hidden')continue;
                const s=(e.getAttribute('aria-label')||e.title||e.innerText||'').trim().toLowerCase();
                if(s==='остановить'||s==='stop'||s.includes('stop generating')||s.includes('остановить генерацию'))return 'busy';
                if(e.getAttribute('data-testid')==='send-button'&&!e.disabled)return 'not_verified';
              }
              const frames=document.querySelectorAll('iframe');
              if(!frames.length)return 'clean';
              const f=frames[0],r=f.getBoundingClientRect();
              if(location.origin!=='https://chatgpt.com'||frames.length!==1||f.hasAttribute('srcdoc')||document.activeElement===f||
                !f.src||new URL(f.src).origin!=='https://cdn.platform.openai.com'||
                (f.getClientRects().length&&r.width>0&&r.height>0&&getComputedStyle(f).visibility!=='hidden'))return 'frame_uninspectable';
              return editor?'dil':'not_verified';
            }catch(_){return 'not_verified';}})()";var check=core.ExecuteScriptAsync(CloseProbe694);
            if(await Task.WhenAny(check,Task.Delay(3000))!=check)return "page_close_check_unavailable";
            var verdict=json.Deserialize<string>(await check);
            var prefix694=t.Id+"|";
            var frames694=frames5.Where(x=>x.Key.StartsWith(prefix694,StringComparison.Ordinal)).Select(x=>x.Value).ToArray();
            if(verdict=="dil"){
                if(frames694.Length!=1)return "frame_uninspectable";
                var frame694=frames694[0];
                try{
                    var passive=frame694.ExecuteScriptAsync(@"(()=>{try{
                      return location.origin==='https://cdn.platform.openai.com'&&document.title==='DIL Runner'&&
                        document.readyState==='complete'&&!document.hasFocus()&&!window.onbeforeunload&&
                        !document.querySelector('input,textarea,select,button,form,iframe,object,embed,a[href],audio,video,dialog,[contenteditable],[role],[tabindex],[onclick],[aria-busy=true]')&&
                        !Array.from(document.querySelectorAll('*')).some(e=>e.shadowRoot);
                    }catch(_){return false}})()");
                    if(await Task.WhenAny(passive,Task.Delay(2000))!=passive||await passive!="true")return "frame_uninspectable";
                    var again=core.ExecuteScriptAsync(CloseProbe694);
                    if(await Task.WhenAny(again,Task.Delay(2000))!=again||await again!=await check||
                       !frames5.Where(x=>x.Key.StartsWith(prefix694,StringComparison.Ordinal)).Select(x=>x.Value).SequenceEqual(frames694))return "frame_uninspectable";
                }catch{return "frame_uninspectable";}
            }else if(verdict=="clean"&&frames694.Length!=0)return "frame_uninspectable";
            if(!OwnerTabStillPresent(t)||t.View==null||t.View.CoreWebView2!=core||core.Source!=source||closeEpoch693!=t.NavigationEpoch)return "page_changed_during_close_check";
            string reason=TabCloseReason692(t);if(reason!=null)return reason;
            if(verdict=="clean"||verdict=="dil")return null;
            return new[]{"busy","dialog","password","nonempty_editor","frame_uninspectable"}.Contains(verdict)?verdict:"not_verified";
        }catch{return "page_close_check_unavailable";}
    }

    private async Task<Dictionary<string,object>> BridgeOpenTab(string id,AgentWorkspace group,string address,bool forceNew=false){
        Uri url;
        if(!OwnerUrl(address,out url)||url.Scheme!="https")return BridgeError(id,"invalid_https_url");
        if(MessengerBlocked672(url.AbsoluteUri))return MessengerDenied672(id,MessengerService672(url.AbsoluteUri));
        if(group.Busy||group.Closed)return BridgeError(id,"group_busy");
        var existing=publicAgentTabs.Values.FirstOrDefault(t=>t.Workspace==group.Id &&
            String.Equals(CurrentSource669(t),url.AbsoluteUri,StringComparison.OrdinalIgnoreCase));
        if(!forceNew&&existing!=null){
            agentBridgeOpened.Add(existing.Id);
            if(SelectedOrdinaryTab()!=existing)AgentTabVisibility(existing,false);
            await Reconcile619(existing);if(existing.State=="restored"){
                var ignored=EnsurePublicTab(existing);
            }
            return new Dictionary<string,object>{{"id",id},{"ok",true},{"tab_id",existing.Id},
                {"group",group.Label},{"reused",true},{"state",existing.State}};
        }
        // A root-site request is a request to open the site, not a new copy.
        // ChatGPT conversations still use exact URL; a root request must not
        // silently pick one of many working chats. Never navigate a reused tab.
        if(!forceNew&&url.AbsolutePath=="/"&&url.Query==""&&url.Fragment==""&&url.Host!="chatgpt.com"){
            var same=publicAgentTabs.Values.Where(t=>t.Workspace==group.Id&&SameSiteRoot669(url,CurrentSource669(t))).ToArray();
            if(same.Length==1){
                var existingSite=same[0];
                agentBridgeOpened.Add(existingSite.Id);
                if(SelectedOrdinaryTab()!=existingSite)AgentTabVisibility(existingSite,false);
                await Reconcile619(existingSite);
                if(existingSite.State=="restored"){var ignored=EnsurePublicTab(existingSite);}
                return new Dictionary<string,object>{{"id",id},{"ok",true},{"tab_id",existingSite.Id},{"group",group.Label},{"reused",true},{"reuse_reason","same_site_root"},{"state",existingSite.State},{"url",SafeTabAddress669(CurrentSource669(existingSite))}};
            }
            if(same.Length>1)return new Dictionary<string,object>{{"id",id},{"ok",false},{"error","site_already_open_multiple_tabs"},{"tab_ids",same.Select(t=>t.Id).ToArray()}};
        }
        if(publicAgentTabs.Values.Count(t=>t.Manual)>=32)return BridgeError(id,"tab_limit_32");
        string suffix=Guid.NewGuid().ToString("N");
        var tab=new PublicAgentTab{Key=group.Id+"|manual|"+suffix,
            Id="ordinary:"+group.Id+":"+suffix,Workspace=group.Id,Url=url.AbsoluteUri,
            State="restored",Manual=true,OwnerPersistent=true,ManualProfile=OwnerGroupProfile(group.Id),AgentTemporary692=true};
        tab.Frame=new Border{Child=Text("Вкладка готова к открытию",15,Brushes.Black),Visibility=Visibility.Collapsed};
        string before=group.SelectedId;bool added=false;
        try{
            display.Children.Add(tab.Frame);
            publicAgentTabs.Add(tab.Key,tab);added=true;
            if(group.SelectedId==null)group.SelectedId=tab.Id;
            SaveWorkspaceTabs();
            agentBridgeOpened.Add(tab.Id);temporary4.Add(tab.Id);
            AgentTabVisibility(tab,false);
            groupExpansion[group.Id]=true;
            RefreshWorkspacePicker();
        }catch{
            if(added)publicAgentTabs.Remove(tab.Key);
            group.SelectedId=before;
            display.Children.Remove(tab.Frame);
            return BridgeError(id,"save_failed");
        }
        // Initialize this hidden WebView2 on the WPF dispatcher; never call
        // FocusWorkspace/ShowPublicAgentTab or activate the OS window.
        await EnsurePublicTab(tab);
        if(stopping||!OwnerTabStillPresent(tab))return BridgeError(id,"browser_stopping");
        return new Dictionary<string,object>{{"id",id},{"ok",true},{"tab_id",tab.Id},
            {"group",group.Label},{"reused",false},{"state",tab.State},
            {"initialized",tab.View!=null&&tab.View.CoreWebView2!=null}};
    }
    private async Task<Dictionary<string,object>> BridgeReadTab(string id,string tabId){
        var tab=publicAgentTabs.Values.FirstOrDefault(t=>t.Id==tabId);
        if(tab==null)return BridgeError(id,"tab_missing");
        if(!tab.OwnerPersistent||!tab.Manual)return BridgeError(id,"not_owner_tab");
        if(tab.PopupPending||tab.PopupBlankAllowed)return BridgeError(id,"popup_not_ready");
        if(tab.View==null||tab.View.CoreWebView2==null){
            // Lazy owner tabs may not have a WebView2 controller yet. Initialize
            // them in the same group's existing profile without activating a group.
            agentBridgeObserved.Add(tab.Id);
            if(tab.Frame.Visibility!=Visibility.Visible)AgentTabVisibility(tab,false);
            await EnsurePublicTab(tab);
        }
        if(!OwnerTabStillPresent(tab))return BridgeError(id,"tab_closed");
        if(tab.View==null||tab.View.CoreWebView2==null)return BridgeError(id,"tab_not_initialized");
        await Reconcile619(tab);
        if(tab.State!="loaded")return BridgeError(id,"tab_not_loaded");
        // Source may change while JS runs; never return a result for a different tab.
        var core=tab.View.CoreWebView2;
        string original=core.Source;
        string group=tab.Workspace;
        string script="(()=>{\n  // Read only rendered text and accessibility descriptors. Never read field\n  // values, cookies, local storage, headers, session tokens or hidden inputs.\n  const text=(x,n=120)=>(typeof x==='string'?x:'').replace(/\\s+/g,' ').trim().slice(0,n);\n  const title=text(document.title,180);\n  const sensitive=!!document.querySelector('input[type=\"password\"],input[autocomplete=\"current-password\"],input[autocomplete=\"new-password\"],input[name*=\"token\" i],input[name*=\"secret\" i],input[autocomplete*=\"cc-number\" i]');\n  const container=document.querySelector('main')||document.body;\n  const walker=document.createTreeWalker(document.body,4);let pageText='';for(let n;n=walker.nextNode();){let p=n.parentElement;if(!p||p.closest('input,textarea,script,style,noscript,[hidden],[aria-hidden=true],[contenteditable],[role=textbox]')||!p.getClientRects().length||getComputedStyle(p).visibility==='hidden'||!n.data.trim())continue;pageText+=n.data.trim()+String.fromCharCode(10);if(pageText.length>6000)break}pageText=pageText.slice(0,6001);\n  const all=[...document.querySelectorAll('button,[role=\"button\"],[data-testid],[aria-label],aside,nav')].slice(0,700);\n  const shown=el=>{for(let p=el;p&&p!==document;p=p.parentElement){if(p.getAttribute('aria-hidden')==='true'||p.hasAttribute('hidden'))return false;const st=getComputedStyle(p);if(st.display==='none'||st.visibility==='hidden')return false;}return true;};\n  const identity=/profile|account|avatar|user-menu|user-button|settings|plan|upgrade|subscription|workspace|профил|аккаунт|учетн|учётн|подписк|настро|тариф/i;\n  const candidates=[];\n  for(const el of all){\n    if(!shown(el))continue;\n    const testid=text(el.getAttribute('data-testid'),90),aria=text(el.getAttribute('aria-label'),110),tip=text(el.getAttribute('title'),100);\n    const own=text(el.innerText||'',150);\n    const tag=el.tagName.toLowerCase(),role=text(el.getAttribute('role'),30);\n    if(!(identity.test([testid,aria,tip,role].join(' '))||(tag==='button'&&identity.test(own))))continue;\n    // Do not dump the entire sidebar or conversation transcript.\n    const short=tag==='button'||role==='button'?own.slice(0,100):own.slice(0,50);\n    if(!testid&&!aria&&!tip&&!short)continue;\n    candidates.push({tag,testid,aria,title:tip,text:short});\n    if(candidates.length>=24)break;\n  }\n  const shortButtons=[...document.querySelectorAll('button')].filter(shown)\n    .map(el=>({text:text(el.innerText||'',70),aria:text(el.getAttribute('aria-label'),90),testid:text(el.getAttribute('data-testid'),70)}))\n    .filter(x=>x.text||x.aria||x.testid).slice(-16);\n  return {title,host:location.hostname,visible_text:pageText,\n    sensitive_inputs_present:sensitive,account_ui:candidates,visible_buttons:shortButtons};\n})()";
        var job=core.ExecuteScriptAsync(script);
        if(await Task.WhenAny(job,Task.Delay(5000))!=job)return BridgeError(id,"page_read_timeout");
        Dictionary<string,object> page;
        try{page=json.Deserialize<Dictionary<string,object>>(await job);}catch{return BridgeError(id,"page_script_failed");}
        if(page==null||!OwnerTabStillPresent(tab)||tab.Workspace!=group||
           tab.View==null||tab.View.CoreWebView2!=core||tab.State!="loaded"||
           core.Source!=original)return BridgeError(id,"page_changed_during_read");
        object title,body,host,sensitive,hints,buttons;
        page.TryGetValue("title",out title);page.TryGetValue("visible_text",out body);
        var code631=await core.ExecuteScriptAsync(@"(()=>{function buffer631(root){
 const e=root.querySelector('textarea.inputarea')||root.querySelector('textarea');
 if(!e||e.disabled||e.closest('[hidden]'))return null;
 const prev=document.activeElement;
 function select(){
 e.focus({preventScroll:true});if(document.activeElement!==e)return null;
 const key=(type)=>new KeyboardEvent(type,{bubbles:true,cancelable:true,ctrlKey:true,key:'a',code:'KeyA',keyCode:65,which:65});
 const accepted=!e.dispatchEvent(key('keydown'));e.dispatchEvent(key('keyup'));
 const dt=new DataTransfer(),ev=new ClipboardEvent('copy',{clipboardData:dt,bubbles:true,cancelable:true});
 e.dispatchEvent(ev);
 const val=dt.getData('text/plain');
 if(!accepted||!ev.defaultPrevented||!dt.types.includes('text/plain'))return null;
 return val.replace(/\r\n/g,'\n');
 }
 const val=select();
 if(val!==null){
 const undo=new KeyboardEvent('keydown',{bubbles:true,cancelable:true,ctrlKey:true,key:'u',code:'KeyU',keyCode:85,which:85});
 if(e.dispatchEvent(undo))e.dispatchEvent(new KeyboardEvent('keydown',{bubbles:true,cancelable:true,key:'ArrowLeft',code:'ArrowLeft',keyCode:37,which:37}));
 }
 if(prev&&prev!==e)prev.focus({preventScroll:true});
 if(val==null)return null;
 return {root,mode:'selection',ro:e.readOnly||e.getAttribute('aria-readonly')==='true',m:{getValue:()=>val,getLineCount:()=>val.split('\n').length,getVersionId:()=>val},apply(v){
 if(select()!==val||document.activeElement!==e)return false;
 const dt=new DataTransfer();dt.setData('text/plain',v);
 e.dispatchEvent(new ClipboardEvent('paste',{clipboardData:dt,bubbles:true,cancelable:true}));
 return true;
 }};
}
// Monaco: только видимый редактор, без фоновых документов.
function mon631(d=document){
 const roots=[...d.querySelectorAll('.monaco-editor')].filter(e=>e.getClientRects().length&&e.offsetWidth&&e.offsetHeight&&getComputedStyle(e).visibility==='visible'&&!e.closest('[hidden],[aria-hidden=true]'));
 if(roots.length!==1)return null;
 const root=roots[0],w=d.defaultView;
 let api=w.monaco?.editor;
 try{if(!api&&w.require?.defined?.('vs/editor/editor.api'))api=w.require('vs/editor/editor.api').editor}catch{}
 const ed=api?.getEditors?.().find(e=>e.getDomNode()===root||root.contains(e.getDomNode()));
 let m=ed?.getModel();
 if(!m&&api?.getModels){const models=api.getModels().filter(m=>m.isAttachedToEditor?.());if(models.length===1&&d.querySelectorAll('.monaco-editor').length===1)m=models[0]}
 if(!m)return buffer631(root)||{root,mode:'unavailable'};
 const ro=!ed||ed.getRawOptions().readOnly===true||ed.getRawOptions().domReadOnly===true||root.querySelector('textarea')?.readOnly===true;
 return {root,mode:'model',ed,m,ro};
}
function set631(o,v){
 if(!o?.m||o.ro)return {found:false,error:'editor_read_only'};
 const {ed,m,root}=o;
 if((!o.apply&&root.__n631m!==m)||root.__n631v!==m.getVersionId())return {found:false,error:'editor_changed_refind'};
 if(o.apply)return {found:true,matched:v===m.getValue()||o.apply(v),saved:false};if(v!==m.getValue()){
 ed.pushUndoStop();ed.executeEdits('neona',[{range:m.getFullModelRange(),text:v,forceMoveMarkers:true}]);ed.pushUndoStop();
 }
 return {found:true,matched:m.getValue()===v.replace(/\r\n?|\n/g,m.getEOL()),length:m.getValueLength(),saved:false};
}
return mon631()?.m?.getValue().slice(0,6001)??null})()");
if(core.Source!=original||!OwnerTabStillPresent(tab)||tab.Workspace!=group)return BridgeError(id,"page_changed_during_read");
if(code631!=null&&code631!="null")body=json.Deserialize<string>(code631);
page.TryGetValue("host",out host);page.TryGetValue("sensitive_inputs_present",out sensitive);
        page.TryGetValue("account_ui",out hints);page.TryGetValue("visible_buttons",out buttons);
        return new Dictionary<string,object>{{"id",id},{"ok",true},{"tab_id",tabId},
            {"group",agentWorkspaces.ContainsKey(group)?agentWorkspaces[group].Label:group},
            {"title",Convert.ToString(title)},{"chat_ref",ChatRef45(original)},{"url",SafeTabAddress669(original)},{"url_scope",SafeChatPath669(original)?"current_chat":"origin_only"},{"host",Convert.ToString(host)},
            {"text",new string(Convert.ToString(body).Take(6000).ToArray())},{"truncated",Convert.ToString(body).Length>6000},{"continue_with","browser_page: read, offset 6000"},{"sensitive_inputs_present",sensitive??false},
            {"account_ui",hints??new object[0]},{"visible_buttons",buttons??new object[0]}};
    }
    private async Task<Dictionary<string,object>> BridgeAccountTab(string id,string tabId){
        var tab=publicAgentTabs.Values.FirstOrDefault(t=>t.Id==tabId);
        if(tab==null)return BridgeError(id,"tab_missing");
        if(!tab.OwnerPersistent||!tab.Manual)return BridgeError(id,"not_owner_tab");
        if(tab.PopupPending||tab.PopupBlankAllowed)return BridgeError(id,"popup_not_ready");
        if(tab.View==null||tab.View.CoreWebView2==null){
            agentBridgeObserved.Add(tab.Id);
            if(tab.Frame.Visibility!=Visibility.Visible)AgentTabVisibility(tab,false);
            await EnsurePublicTab(tab);
        }
        if(!OwnerTabStillPresent(tab)||tab.View==null||tab.View.CoreWebView2==null)return BridgeError(id,"tab_not_initialized");
        await Reconcile619(tab);
        if(tab.State!="loaded")return BridgeError(id,"tab_not_loaded");
        var core=tab.View.CoreWebView2;
        string original=core.Source,group=tab.Workspace;
        string prepare="(()=>{\n const short=(s,n=100)=>(typeof s===\"string\"?s:\"\").trim().slice(0,n);\n const shown=el=>{for(let p=el;p&&p!==document;p=p.parentElement){if(p.hasAttribute(\"hidden\")||p.getAttribute(\"aria-hidden\")===\"true\")return false;let s=getComputedStyle(p);if(s.display===\"none\"||s.visibility===\"hidden\")return false;}return true;};\n const buttons=()=>[...document.querySelectorAll(\"button,[role=button]\")].filter(shown);\n const desc=e=>[e.getAttribute(\"aria-label\")||\"\",e.getAttribute(\"data-testid\")||\"\",e.getAttribute(\"title\")||\"\",short(e.innerText)].join(\" \");\n const profile=/открыть меню профиля|меню профиля|profile menu|user menu|account menu|open profile/i;\n const side=/показать боковую панель|открыть боковую панель|open sidebar|show sidebar/i;\n if(!/^(www\\.)?chatgpt\\.com$/.test(location.hostname))return {supported:false,sidebar_opened:false};\n if(buttons().some(b=>profile.test(desc(b))))return {supported:true,sidebar_opened:false};\n const open=buttons().find(b=>side.test(desc(b)));\n if(open){open.click();return {supported:true,sidebar_opened:true};}\n return {supported:true,sidebar_opened:false};\n})()";
        string open="(()=>{\n const short=(s,n=100)=>(typeof s===\"string\"?s:\"\").trim().slice(0,n);\n const shown=el=>{for(let p=el;p&&p!==document;p=p.parentElement){if(p.hasAttribute(\"hidden\")||p.getAttribute(\"aria-hidden\")===\"true\")return false;let s=getComputedStyle(p);if(s.display===\"none\"||s.visibility===\"hidden\")return false;}return true;};\n const buttons=[...document.querySelectorAll(\"button,[role=button]\")].filter(shown);\n const desc=e=>[e.getAttribute(\"aria-label\")||\"\",e.getAttribute(\"data-testid\")||\"\",e.getAttribute(\"title\")||\"\",short(e.innerText)].join(\" \");\n const profile=/открыть меню профиля|меню профиля|profile menu|user menu|account menu|open profile/i;\n const control=buttons.find(b=>profile.test(desc(b)));\n if(control){\n   // Radix menus commonly open on pointerdown rather than click.\n   if(typeof PointerEvent===\"function\")control.dispatchEvent(new PointerEvent(\"pointerdown\",{bubbles:true,button:0,buttons:1,isPrimary:true,pointerType:\"mouse\"}));\n   control.click();\n   return {opened:true,account_present:true};\n }\n return {opened:false,account_present:false,signed_out:buttons.some(b=>/^(войти|log in|sign in)$/i.test(short(b.innerText,50)))};\n})()";
        string inspect="(()=>{\n const short=(s,n=140)=>(typeof s===\"string\"?s:\"\").trim().slice(0,n);\n const shown=el=>{for(let p=el;p&&p!==document;p=p.parentElement){if(p.hasAttribute(\"hidden\")||p.getAttribute(\"aria-hidden\")===\"true\")return false;let s=getComputedStyle(p);if(s.display===\"none\"||s.visibility===\"hidden\")return false;}return true;};\n const els=[...document.querySelectorAll('[role=\"menu\"],[role=\"dialog\"],[data-radix-popper-content-wrapper],[data-state=\"open\"],[data-headlessui-state*=\"open\"]')].filter(shown);\n const chunks=[];\n for(const el of els){const t=(el.innerText||\"\").trim();if(t.length>4&&t.length<1400)chunks.push(t);}\n if(!chunks.length){\n   const tail=(document.body?.innerText||\"\").slice(-1600);\n   const lines=tail.split(/[\\n\\r]+/).map(x=>short(x)).filter(x=>/@|plus|free|pro|go|business|enterprise|план|подпис|account|аккаунт|управлен|профил/i.test(x));\n   if(lines.length)chunks.push(lines.slice(-10).join(\"\\n\"));\n }\n const combined=[...new Set(chunks)].sort((a,b)=>a.length-b.length).slice(0,3).join(\"\\n\").slice(0,1300);\n const lines=combined.split(/[\\n\\r]+/).map(x=>short(x)).filter(Boolean);\n return {host:location.hostname,title:short(document.title),menu_visible:!!els.length,\n   menu_text:combined.slice(0,900),\n   identity_lines:lines.filter(x=>/@|plus|free|pro|go|business|enterprise|план|подпис|account|аккаунт|управлен|профил/i.test(x)).slice(0,15)};\n})()";
        string close="(()=>{\n const short=(s,n=100)=>(typeof s===\"string\"?s:\"\").trim().slice(0,n);\n const shown=el=>{for(let p=el;p&&p!==document;p=p.parentElement){if(p.hasAttribute(\"hidden\")||p.getAttribute(\"aria-hidden\")===\"true\")return false;let s=getComputedStyle(p);if(s.display===\"none\"||s.visibility===\"hidden\")return false;}return true;};\n const buttons=[...document.querySelectorAll(\"button,[role=button]\")].filter(shown);\n const desc=e=>[e.getAttribute(\"aria-label\")||\"\",e.getAttribute(\"data-testid\")||\"\",e.getAttribute(\"title\")||\"\",short(e.innerText)].join(\" \");\n const profile=/открыть меню профиля|меню профиля|profile menu|user menu|account menu|open profile/i;\n const b=buttons.find(x=>profile.test(desc(x)));\n if(b){if(typeof PointerEvent===\"function\")b.dispatchEvent(new PointerEvent(\"pointerdown\",{bubbles:true,button:0,buttons:1,isPrimary:true,pointerType:\"mouse\"}));b.click();}\n document.dispatchEvent(new KeyboardEvent(\"keydown\",{key:\"Escape\",code:\"Escape\",bubbles:true}));\n return {closed:!!b};\n})()";
        string collapse="(()=>{\n const shown=el=>{for(let p=el;p&&p!==document;p=p.parentElement){if(p.hasAttribute(\"hidden\")||p.getAttribute(\"aria-hidden\")===\"true\")return false;let s=getComputedStyle(p);if(s.display===\"none\"||s.visibility===\"hidden\")return false;}return true;};\n const buttons=[...document.querySelectorAll(\"button,[role=button]\")].filter(shown);\n const b=buttons.find(x=>/закрыть боковую панель|close sidebar/i.test(x.getAttribute(\"aria-label\")||\"\"));\n if(b)b.click();return {closed:!!b};\n})()";
        bool sidebarOpened=false,menuOpened=false;
        // Hidden WebView2 is normally 2x2: temporarily give its responsive UI
        // desktop dimensions while keeping it transparent and non-interactive.
        bool inspectHidden=agentBridgeObserved.Contains(tab.Id)&&tab.Frame.Opacity<0.5;
        if(inspectHidden){tab.Frame.Width=1000;tab.Frame.Height=740;await Task.Delay(300);}
        try{
            var info=json.Deserialize<Dictionary<string,object>>(await core.ExecuteScriptAsync(prepare));
            if(info==null)return BridgeError(id,"account_script_unavailable");
            object supported,sidebar;
            info.TryGetValue("supported",out supported);info.TryGetValue("sidebar_opened",out sidebar);
            if(!(supported is bool)||!(bool)supported)return BridgeError(id,"unsupported_site");
            sidebarOpened=sidebar is bool&&(bool)sidebar;
            if(sidebarOpened)await Task.Delay(300);
            var menu=json.Deserialize<Dictionary<string,object>>(await core.ExecuteScriptAsync(open));
            if(menu==null)return BridgeError(id,"menu_script_unavailable");
            object opened,loggedOut;
            menu.TryGetValue("opened",out opened);menu.TryGetValue("signed_out",out loggedOut);
            menuOpened=opened is bool&&(bool)opened;
            if(!menuOpened){
                var empty=new Dictionary<string,object>{{"login_state",loggedOut is bool&&(bool)loggedOut?"signed_out":"unknown"},
                    {"profile_menu_opened",false}};
                return new Dictionary<string,object>{{"id",id},{"ok",true},{"tab_id",tabId},
                    {"group",agentWorkspaces[group].Label},{"account",empty}};
            }
            await Task.Delay(400);
            var page=json.Deserialize<Dictionary<string,object>>(await core.ExecuteScriptAsync(inspect));
            if(page==null||!OwnerTabStillPresent(tab)||tab.Workspace!=group||
               tab.View==null||tab.View.CoreWebView2!=core||tab.State!="loaded"||
               core.Source!=original)return BridgeError(id,"page_changed_during_read");
            page["login_state"]="signed_in";
            page["profile_menu_opened"]=page.ContainsKey("menu_visible")&&page["menu_visible"] is bool&&(bool)page["menu_visible"];
            return new Dictionary<string,object>{{"id",id},{"ok",true},{"tab_id",tabId},
                {"group",agentWorkspaces[group].Label},{"account",page}};
        }catch{return BridgeError(id,"profile_inspection_failed");}
        finally{
            try{if(menuOpened)await core.ExecuteScriptAsync(close);}catch{}
            try{if(sidebarOpened)await core.ExecuteScriptAsync(collapse);}catch{}
            if(inspectHidden&&OwnerTabStillPresent(tab)&&SelectedOrdinaryTab()!=tab){tab.Frame.Margin=new Thickness(-4096,-4096,0,0);tab.Frame.Width=2;tab.Frame.Height=2;}
        }
    }


    // ─────────────── MCP: адресный доступ к слотам «Связь» ───────────────
    private string BridgeSlotKey(string service,string profile)
    {
        if(String.IsNullOrWhiteSpace(service)||String.IsNullOrWhiteSpace(profile))return null;
        service=service.Trim().ToLowerInvariant();
        profile=profile.Trim().ToLowerInvariant();
        if(profile=="рабочий"||profile=="work")profile="work";
        else if(profile=="личный"||profile=="personal")profile="personal";
        else return null;
        if(!Services.Contains(service))return null;
        string key=service+":"+profile;
        return views.ContainsKey(key)?key:null;
    }

    private Dictionary<string,object> BridgeSlots(string id)
    {
        var list=new List<Dictionary<string,object>>();
        foreach(string service in Services)
        foreach(string profile in Roles)
        {
            string key=service+":"+profile;
            WebView2 view=views[key];
            var core=view==null?null:view.CoreWebView2;
            bool opened=workingStarted.Contains(key)&&core!=null;
            string current=opened?(core.Source??urls[key]):urls[key];
            list.Add(new Dictionary<string,object>{
                {"service",service},
                {"profile",profile},
                {"label",service+" / "+(profile=="work"?"рабочий":"личный")},
                {"slot_id",key},
                {"state",opened?"opened":"not_open"},
                {"initialized",core!=null},
                {"url",current??""},
                {"profile_name",core==null?"":core.Profile.ProfileName},
                {"selected_by_owner",selected==key},
                {"navigation_status",workingNavStatus.ContainsKey(key)?workingNavStatus[key]:"unknown"},
                {"last_popup_host",workingPopupHost.ContainsKey(key)?workingPopupHost[key]:""},
                {"iframe_hosts",workingFrameHosts.ContainsKey(key)?workingFrameHosts[key].OrderBy(x=>x).ToArray():new string[0]}
            });
        }
        return new Dictionary<string,object>{{"id",id},{"ok",true},{"slots",list.ToArray()}};
    }

    private bool BridgeSlotReady(string key,out WebView2 view,out CoreWebView2 core)
    {
        view=null;core=null;
        if(String.IsNullOrEmpty(key)||!views.TryGetValue(key,out view)||view==null||
           !workingStarted.Contains(key)||view.CoreWebView2==null)return false;
        core=view.CoreWebView2;
        if(core.Profile==null||!String.Equals(core.Profile.ProfileName,key.Replace(':','-'),StringComparison.Ordinal))
            return false;
        return WorkingUrlAllowed(key,core.Source);
    }

    private async Task<bool> BridgeEnsureSlotReady(string key)
    {
        WebView2 view;CoreWebView2 core;
        if(BridgeSlotReady(key,out view,out core))return true;
        if(String.IsNullOrEmpty(key)||!views.TryGetValue(key,out view)||view==null||sharedEnvironment==null)return false;
        bool added=false;
        try{
            added=workingStarted.Add(key);
            using(var surface=new BridgeSlotSurface(frames[key],true)){
                await Task.Delay(80);
                if(view.CoreWebView2==null){
                    var options=sharedEnvironment.CreateCoreWebView2ControllerOptions();
                    options.ProfileName=key.Replace(':','-');
                    options.IsInPrivateModeEnabled=false;
                    await view.EnsureCoreWebView2Async(sharedEnvironment,options);
                    if(view.CoreWebView2==null||view.CoreWebView2.Profile.ProfileName!=options.ProfileName)return false;
                    if(!mediaScripts61.ContainsKey(key)&&!readonlyConnector)ConfigureWorkingView(view,key);
                }
                if(mediaScripts61.ContainsKey(key))await mediaScripts61[key];
                if(view.CoreWebView2.Source=="about:blank"||String.IsNullOrWhiteSpace(view.CoreWebView2.Source)){
                    if(!added)return false;
                    await NavigateFirst(view,urls[key]);
                }
                if(indicators.ContainsKey(key))indicators[key].Text="Открыт · MCP";
                await Task.Delay(180);
            }
            return BridgeSlotReady(key,out view,out core);
        }catch{
            if(added)workingStarted.Remove(key);
            if(indicators.ContainsKey(key))indicators[key].Text="Не удалось открыть через MCP";
            return false;
        }
    }

    private sealed class BridgeSlotSurface : IDisposable
    {
        private readonly Border frame;
        private readonly bool changed;
        private readonly Visibility visibility;
        private readonly Thickness priorMargin;private readonly double width,height,opacity;
        private readonly bool hit;
        private readonly HorizontalAlignment horizontal;
        private readonly VerticalAlignment vertical;
        private readonly int z;
        public BridgeSlotSurface(Border frame,bool temporary)
        {
            this.frame=frame;
            if(frame==null||!temporary)return;
            changed=true;visibility=frame.Visibility;width=frame.Width;height=frame.Height;opacity=frame.Opacity;
            hit=frame.IsHitTestVisible;horizontal=frame.HorizontalAlignment;vertical=frame.VerticalAlignment;z=Panel.GetZIndex(frame);
            // WebView2 owns a child HWND. WPF opacity and Z order do not hide that HWND.
             priorMargin=frame.Margin;frame.Margin=new Thickness(-4096,-4096,0,0);frame.Width=1100;frame.Height=760;frame.Opacity=0;frame.IsHitTestVisible=false;
            frame.HorizontalAlignment=HorizontalAlignment.Left;frame.VerticalAlignment=VerticalAlignment.Top;
            Panel.SetZIndex(frame,-2000);frame.Visibility=Visibility.Visible;
        }
        public void Dispose()
        {
            if(!changed||frame==null||frame.Margin.Left!=-4096)return;
            frame.Visibility=visibility;frame.Margin=priorMargin;frame.Width=width;frame.Height=height;frame.Opacity=opacity;frame.IsHitTestVisible=hit;
            frame.HorizontalAlignment=horizontal;frame.VerticalAlignment=vertical;Panel.SetZIndex(frame,z);frame.Visibility=visibility;
        }
    }

    private async Task<Dictionary<string,object>> BridgeSlotRead(string id,string key)
    {
        WebView2 view;CoreWebView2 core;
        if(!await BridgeEnsureSlotReady(key)||!BridgeSlotReady(key,out view,out core))return BridgeError(id,"slot_not_open");
        string original=core.Source;
        bool temporary=selected!=key||frames[key].Visibility!=Visibility.Visible;
        using(var surface=new BridgeSlotSurface(frames[key],temporary))
        {
            if(temporary)await Task.Delay(220);
            string script=@"(()=>{
                const clean=(s,n=180)=>(typeof s==='string'?s:'').replace(/\s+/g,' ').trim().slice(0,n);
                const isEditable=e=>!!e&&(e.isContentEditable||e.matches('textarea,input:not([type=password]):not([type=hidden]),[role=textbox]'));
                const shown=e=>{if(!e)return false;const r=e.getBoundingClientRect();if(r.width<1||r.height<1)return false;
                    for(let p=e;p&&p!==document;p=p.parentElement){if(p.hasAttribute('hidden')||p.getAttribute('aria-hidden')==='true')return false;const z=getComputedStyle(p);if(z.display==='none'||z.visibility==='hidden')return false;}return true;};
                const sensitive=!!document.querySelector('input[type=password],input[autocomplete*=password],input[name*=password i],input[name*=passwd i]');
                const history=document.querySelector('[aria-label*=history]');
                const root=history||document.querySelector('[role=main]')||document.querySelector('main')||document.body;
                const raw=root?.innerText||'';
                const page=sensitive?'':(history?raw.slice(-5500):raw.length>5500?raw.slice(0,1800)+'\n…\n'+raw.slice(-3500):raw);
                const head69=[...document.querySelectorAll('#main header,.chat.active .topbar,.chat-info .peer-title,header [role=heading],main header,main h2,.chat-header,[class*=chatHeader] [class*=title],[data-testid=conversation-header]')].filter(shown).map(e=>clean(e.innerText,85)).filter(Boolean).slice(0,3);
                const prefix69='neona-'+crypto.randomUUID().replaceAll('-','').slice(0,10)+'-';
                const overlaySelector='[role=dialog],.modal,[class*=modalContainer],[aria-modal=true],.popup,.popup-container,.media-editor,.send-file-popup,.chat-input-attached-media';
                const active=document.activeElement;
                const nodes=[...new Set([
                    active,...document.querySelectorAll('button,a,input,textarea,[contenteditable],[role=button],[role=textbox],[aria-label],[placeholder],[aria-placeholder],[data-placeholder],[title]'),
                    ...document.querySelectorAll(overlaySelector)
                ])].filter(e=>shown(e)&&e!==document.body&&!e.matches('input[type=password],input[autocomplete=one-time-code],[data-sensitive]')).slice(0,3000);
                const priority69=e=>(e.closest(overlaySelector)?80:0)+(isEditable(e)?60:0)+(e.closest('footer,[role=dialog],[class*=composer],[class*=attach]')?28:0)+(e===active?12:0)+(/^(отправить|send|attach|прикрепить|поиск|search|загрузить файл)/i.test(e.getAttribute('aria-label')||e.title||clean(e.innerText,30))?25:0);
                nodes.sort((a,b)=>priority69(b)-priority69(a));
                const elements=[];
                for(const e of nodes){const d={
                    tag:e.tagName.toLowerCase(),role:clean(e.getAttribute('role'),40),text:clean(e.innerText,120),
                    aria:clean(e.getAttribute('aria-label'),120),placeholder:clean(e.getAttribute('placeholder')||e.getAttribute('aria-placeholder')||e.getAttribute('data-placeholder'),100),
                    title:clean(e.getAttribute('title'),100),type:clean(e.getAttribute('type'),30),
                    editable:isEditable(e),active:e===active,modal:!!e.closest(overlaySelector)
                };if(d.text||d.aria||d.placeholder||d.title||d.editable){
                    if(d.editable)d.text='';
                    if(!d.editable&&!d.aria&&!d.title&&!d.text)continue;
                    if(e.matches('button,a,[role=button],[role=tab],input,textarea,[contenteditable],[role=textbox]')){
                      let eid=e.getAttribute('data-neona-mcp-id');
                      if(!/^neona-[a-f0-9]{10}-[0-9]+$/.test(eid||'')){eid=prefix69+(elements.length+1);e.setAttribute('data-neona-mcp-id',eid)}
                      d.element_id=eid;d.action=d.editable?'paste_text':'click';d.disabled=e.matches(':disabled,[aria-disabled=true]');
                    }
                    elements.push(d);if(elements.length>=42||JSON.stringify(elements).length>9900)break;
                }}
                const editor=e=>{if(sensitive||!isEditable(e)||!shown(e)||e.matches('input[type=password],input[autocomplete*=password],input[name*=password i],input[name*=passwd i]'))return null;
                    const tag=e.tagName.toLowerCase();
                    const text=(tag==='textarea'||tag==='input')?e.value:(e.innerText||e.textContent||'');
                    return {tag,role:e.getAttribute('role')||'',active:e===active,modal:!!e.closest(overlaySelector),
                        text:clean(text,400),raw_text:text.slice(0,9000),raw_length:text.length,placeholder:clean(e.getAttribute('placeholder')||e.getAttribute('aria-placeholder')||e.getAttribute('data-placeholder'),120)};};
                const activeEditor=editor(active);
                const modalEditors=[...new Set(document.querySelectorAll(overlaySelector+' [contenteditable],'+overlaySelector+' textarea,'+overlaySelector+' [role=textbox]'))]
                    .filter(shown).map(editor).filter(Boolean).slice(0,8);
                return {title:clean(document.title),host:location.hostname,url:location.href,
                    connectivity:!navigator.onLine?'offline':/(?:^|\n)(?:Подключение…|Повторная попытка|Нет подключения|Connecting…|Retrying)(?:\s|$)/i.test(document.body.innerText)?'reconnecting':'no_warning',
                    history_visible:!!document.querySelector('#main,[role=main],[aria-label*=history],main'),
                    visible_messages:document.querySelectorAll('#main [data-id],.message-in,.message-out').length,
                    video_ready:[...document.querySelectorAll('video')].filter(shown).slice(0,8).map(v=>({ready:v.readyState,playing:!v.paused,width:v.videoWidth,error:v.error?.code||0})),
                    headers:head69,visible_text:page,sensitive_inputs_present:sensitive,elements,active_editor:activeEditor,modal_editors:modalEditors};
            })()";
            var job=core.ExecuteScriptAsync(script);
            if(await Task.WhenAny(job,Task.Delay(6000))!=job)return BridgeError(id,"slot_read_timeout");
            Dictionary<string,object> page;
            try{page=json.Deserialize<Dictionary<string,object>>(await job);}catch{return BridgeError(id,"slot_script_failed");}
            if(page==null||core.Source!=original||!BridgeSlotReady(key,out view,out core))return BridgeError(id,"slot_changed_during_read");
            page["id"]=id;page["ok"]=true;page["service"]=key.Split(':')[0];page["profile"]=key.Split(':')[1];page["slot_id"]=key;
            return page;
        }
    }


    // ───── Agent-only image capture from exactly one addressed WebView2 slot ─────
    // CDP Page.captureScreenshot runs inside the existing authenticated WebView2.
    // Return only a temporary image path over the small named-pipe packet.
    private async Task<Dictionary<string,object>> BridgeSlotCaptureVisual(string id,string key,bool photo=false,bool persist=false)
    {
        WebView2 view;CoreWebView2 core;
        if(!await BridgeEnsureSlotReady(key)||!BridgeSlotReady(key,out view,out core))
            return BridgeError(id,"slot_not_open");
        string original=core.Source;
        bool temporary=selected!=key||frames[key].Visibility!=Visibility.Visible;
        using(var surface=new BridgeSlotSurface(frames[key],temporary))
        {
            if(temporary)await Task.Delay(350);
            try
            {
                var check=core.ExecuteScriptAsync("(()=>!!document.querySelector('input[type=password],input[autocomplete=current-password],input[autocomplete=new-password]'))()");
                if(await Task.WhenAny(check,Task.Delay(3000))!=check)
                    return BridgeError(id,"capture_safety_timeout");
                if(await check=="true")
                    return BridgeError(id,"capture_sensitive_page_denied");
                string options=@"{""format"":""jpeg"",""quality"":82,""captureBeyondViewport"":false}";
                // Активный кадр, без зависимости от подписи и кнопки скачивания
                string kind="viewport",encoded=null;
                if(photo){
                    string js=@"(async()=>{
                    let a=[...document.querySelectorAll('img,canvas,video')].map(e=>{
                      let r=e.getBoundingClientRect(),x=Math.max(0,r.left),y=Math.max(0,r.top),w=Math.min(innerWidth,r.right)-x,h=Math.min(innerHeight,r.bottom)-y;
                      let ok=w>90&&h>90&&getComputedStyle(e).visibility==='visible'&&e.checkVisibility({opacityProperty:true,visibilityProperty:true})&&(e.tagName!='IMG'||e.naturalWidth)&&(e.tagName!='VIDEO'||e.videoWidth);
                      return {e,x,y,w,h,score:ok?((e.naturalWidth||e.videoWidth||e.width)<100?0.01:1)*w*h/(1+Math.abs(x+w/2-innerWidth/2)/innerWidth*3):0}
                    }).filter(v=>v.score).sort((a,b)=>b.score-a.score);
                    if(!a.length)return null;
                    let {e,x,y,w,h}=a[0],url=e.currentSrc||e.src||'';
                    let clip={x:x+scrollX,y:y+scrollY,width:w,height:h,scale:1};
                    if((e.naturalWidth||e.videoWidth||e.width)<100)return {kind:'visible_frame',clip};
                    try{
                      if(e.tagName=='IMG'&&url.startsWith('blob:'+location.origin+'/')){
                        let b=await (await fetch(url)).blob();
                        if((b.type=='image/jpeg'||b.type=='image/jpg')&&b.size<6000000){
                          let data=await new Promise((ok,no)=>{let f=new FileReader();f.onload=()=>ok(f.result);f.onerror=no;f.readAsDataURL(b)});
                          return {kind:'jpeg_file',data:data.split(',')[1]};
                        }
                      }
                    }catch{}
                    try{
                      let c=document.createElement('canvas'),W=e.videoWidth||e.naturalWidth||e.width,H=e.videoHeight||e.naturalHeight||e.height,z=Math.min(1,2400/Math.max(W,H));
                      c.width=W*z;c.height=H*z;
                      c.getContext('2d').drawImage(e,0,0,c.width,c.height);
                      return {kind:e.tagName=='VIDEO'?'video_frame':'image_pixels',data:c.toDataURL('image/jpeg',.95).split(',')[1]};
                    }catch{return {kind:'visible_frame',clip}}
                    })()";
                    var reader=new System.Web.Script.Serialization.JavaScriptSerializer{MaxJsonLength=14000000};
                    var task=core.CallDevToolsProtocolMethodAsync("Runtime.evaluate",json.Serialize(new{expression=js,awaitPromise=true,returnByValue=true}));
                    if(await Task.WhenAny(task,Task.Delay(6000))!=task)return BridgeError(id,"frame_timeout");
                    var rr=(Dictionary<string,object>)reader.Deserialize<Dictionary<string,object>>(await task)["result"];
                    var val=rr.ContainsKey("value")?rr["value"] as Dictionary<string,object>:null;
                    if(val==null)return BridgeError(id,"no_visible_media");
                    kind=(string)val["kind"];
                    if(val.ContainsKey("data"))encoded=(string)val["data"];
                    else options=json.Serialize(new{format="jpeg",quality=95,captureBeyondViewport=false,clip=val["clip"]});
                }
                if(encoded==null){
                    var shot=core.CallDevToolsProtocolMethodAsync("Page.captureScreenshot",options);
                    if(await Task.WhenAny(shot,Task.Delay(12000))!=shot)return BridgeError(id,"capture_timeout");
                    encoded=(string)json.Deserialize<Dictionary<string,object>>(await shot)["data"];
                }
                if(core.Source!=original||!BridgeSlotReady(key,out view,out core))
                    return BridgeError(id,"slot_changed_during_capture");
                byte[] bytes=Convert.FromBase64String(encoded);
                if(bytes.Length<500||bytes.Length>6*1024*1024||bytes[0]!=255||bytes[1]!=216)
                    return BridgeError(id,"capture_invalid_jpeg");
                string root=Path.Combine(Path.GetTempPath(),"neona-browser-mcp-visual");
                Directory.CreateDirectory(root);
                string dest=Path.Combine(root,"NeonaVisual-"+Guid.NewGuid().ToString("N")+".jpg");
                File.WriteAllBytes(dest,bytes);
                string saved=null;
                if(persist){
                    var dir=Directory.CreateDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads","NeonaBrowser",key.Replace(":","-")));
                    for(var p=dir;p!=null;p=p.Parent)if((p.Attributes&FileAttributes.ReparsePoint)!=0)return BridgeError(id,"unsafe_folder");
                    var j=new Job5{id=Guid.NewGuid().ToString("N"),tab="slot:"+key,group="slot:"+key};
                    saved=Path.Combine(dir.FullName,kind+"-"+j.id+".jpg");
                    File.Copy(dest,saved,false);
                    if(!File.ReadAllBytes(saved).SequenceEqual(bytes))return BridgeError(id,"file_verify_failed");
                    j.path=saved;j.bytes=bytes.Length;j.name=Path.GetFileName(saved);j.state="completed";jobs5.Add(j);
                }
                
                return new Dictionary<string,object>{
                    {"id",id},{"ok",true},{"slot_id",key},
                    {"service",key.Split(':')[0]},{"profile",key.Split(':')[1]},
                    {"image_path",dest},{"mime_type","image/jpeg"},{"image_bytes",bytes.Length},
                    {"capture_source",kind},{"path",saved},{"state",persist?"completed":"preview"},{"url",original}
                };
            }
            catch{ return BridgeError(id,"capture_failed"); }
        }
    }

    // Telegram Article · только адресованный WebView и события редактора
    const string ArticleJs36=@"(a=>{
 const visible=e=>!!e&&e.getClientRects().length&&e.getBoundingClientRect().width>1&&e.getBoundingClientRect().height>1&&getComputedStyle(e).visibility==='visible'&&!e.closest('[hidden],[aria-hidden=true]');
 const all=(q,r=document)=>[...r.querySelectorAll(q)].filter(visible);
 const label=e=>(e.getAttribute('aria-label')||e.title||e.innerText||e.textContent||'').trim().replace(/\s+/g,' ').slice(0,125);
 const modal=all('.popup-schedule,.popup-date,.popup-schedule-message,[role=dialog],.modal-dialog,.popup,.Modal,.modal-container,.popup-container').at(-1);
 const menu=all('.btn-menu .btn-menu-item,[role=menuitem],.btn-menu-item,.MenuItem,.menu-item,[role=menu] button,.bubble.menu-item');
 const dialogs=modal?all('.calendar-day,.btn-icon,.popup-button,.btn-primary,.calendar-row span,.input-field-input,[contenteditable=true],.btn-primary,.btn-confirm,.btn-circle,.calendar-day,.calendar-month button,button,[role=button],input,[role=gridcell],time,[data-date],.day,.calendar-day,.time-picker-item',modal):[];
 const editors=all('.ProseMirror[contenteditable=true],#editable-message-text[contenteditable=true],.tiptap[contenteditable=true]');
 const isArticle=e=>e.matches('.ProseMirror.chat-input-editor-expanded')||!!e.closest('[data-type=article],.article-editor,.ArticleEditor')||!!e.querySelector('[data-placeholder*=""article"" i],[data-placeholder*=""стать"" i]');
 const ed=editors.filter(isArticle).at(-1);
 const figure=e=>e.matches('figure,[data-type=image],[data-type=media]')||!!e.querySelector('figure,[data-type=image],img:not(.emoji):not([data-emoji])');
 const blocks=ed?[...ed.children]:[],ps=blocks.filter(e=>e.matches('p,div')&&!figure(e));
 const id=e=>{let i=e.getAttribute('data-neona-mcp-id');if(!/^neona-[a-f0-9]{10}-\d+$/.test(i)){i='neona-'+crypto.randomUUID().replaceAll('-','').slice(0,10)+'-1';e.setAttribute('data-neona-mcp-id',i)}return i};
 const uploading=e=>!!e&&[...e.querySelectorAll('[aria-busy=true],.uploading,.preloader-container:not(.is-hidden),.progress-ring,[role=progressbar],.progress-line,.preloader-circular,[class*=""uploadProgress""]')].some(x=>visible(x)&&x.getAttribute('aria-valuenow')!=='100'&&!x.closest('.is-complete,.is-downloaded,.is-uploaded'));
 const snap=()=>blocks.map(e=>({tag:figure(e)?'figure':ps.includes(e)?'p':e.localName,text:figure(e)?'':e.textContent,ready:figure(e)?!uploading(e)&&!!e.querySelector('img')&&[...e.querySelectorAll('img')].every(i=>i.complete&&i.naturalWidth>0)&&!e.querySelector('[aria-busy=true],progress:not([value=""100""])'):undefined}));
 const digest=s=>{let h=2166136261;for(let i=0;i<s.length;i++)h=Math.imul(h^s.charCodeAt(i),16777619);return (h>>>0).toString(16)};
 const channel=location.href+'|'+(all('.chat-info .title,.chat-info .peer-title,.ChatInfo .title,.chat-title').at(-1)?.innerText||'');
 const signature=channel+'|'+(modal?.innerText||'').slice(-650)+'|'+dialogs.map(e=>e.value||'').join(',')+'|'+JSON.stringify(snap());
 const token=e=>digest(signature+id(e)).padStart(8,'0')+digest(label(e)).padStart(8,'0').slice(0,4);
 const clean=e=>label(e).replace(/[\uE000-\uF8FF]/g,'').trim();
 const confirm=e=>/^(отправить сообщение \d|отправить сообщение завтра|запланировать отправку|отправить в |отправить, |schedule message|отправить позже|запланировать|send on |отправить \d|schedule for |отправить сегодня|отправить завтра)/i.test(clean(e));
 const keys=dialogs.filter(e=>!e.disabled&&e.getAttribute('aria-disabled')!=='true');
 const fail=error=>({ok:false,error,step:a.op,observed:{channel,menu:menu.map(clean),editors:editors.length,dialog:modal?.innerText?.slice(-170),blocks:blocks.length}});
 const hit=(e,right=false)=>{if(!e||!visible(e)||e.disabled)return fail('target_not_visible');e.scrollIntoView({block:'nearest'});const r=e.getBoundingClientRect(),x=(Math.max(0,r.left)+Math.min(innerWidth,r.right))/2,y=(Math.max(0,r.top)+Math.min(innerHeight,r.bottom))/2;if(!e.contains(document.elementFromPoint(x,y)))return fail('target_obstructed');return {ok:true,x,y,right,target:clean(e)}};
 const find=(qs,re)=>all(qs).find(e=>re.test(clean(e)));
 if(/^(message|context|delete):/.test(a.op)){
   const [,mid,offset]=a.op.split(':'),from=Number(offset||0);
   const scheduled=all('.scheduled-messages,.chat.scheduled,.chat[data-type=scheduled],.chat.scheduled-messages').length>0||/отложенные сообщения|отложенная отправка|scheduled messages/i.test(all('.chat-info,.topbar,.chat-utils,.chat-title,.sidebar-header').map(e=>e.innerText).join(' '));
   const e=all('[data-message-id],.Message,.bubble[data-mid]').filter(x=>(x.dataset.mid||x.dataset.messageId)===mid).at(-1);
   if(!e)return fail('message_not_in_view');
   const body=e.querySelector('.article-content,.message,.text-content')||e;
   if(!scheduled&&a.op.startsWith('delete:'))return fail('scheduled_view_required');
   if(a.op.startsWith('delete:')){if(!window.__neonaCtx||window.__neonaCtx!==e)return fail('context_changed');return hit(menu.find(x=>/^(удалить|delete|delete message|удалить сообщение)$/i.test(clean(x))))}
   if(a.op.startsWith('context:')){
     if(!scheduled)return fail('scheduled_view_required');
     body.scrollIntoView({block:'center'});
     let r=body.getBoundingClientRect();
     for(let v of [.52,.35,.64,.22,.71])for(let u of [.25,.5,.75]){
       const x=r.left+u*r.width,y=Math.max(0,r.top)+v*(Math.min(innerHeight,r.bottom)-Math.max(0,r.top)),at=document.elementFromPoint(x,y);
       if(at&&body.contains(at)&&!at.closest('img,figure,button,a,video')){window.__neonaCtx=e;return {ok:true,x,y,right:true,target:mid}}
     }return fail('no_visible_message_text')
   }
   const thumb=x=>{try{let c=document.createElement('canvas');c.width=c.height=8;let t=c.getContext('2d');t.drawImage(x,0,0,8,8);return [...t.getImageData(0,0,8,8).data].filter((v,i)=>i%4!==3)}catch{return null}};
   const parts=[...body.querySelectorAll('p,figure,div,br,img')].filter(x=>x.matches('figure')||x.matches('img')&&!x.closest('figure')||x.matches('p,div')&&x.textContent&&!x.querySelector('div,p,figure,img')).map(x=>x.matches('figure,img')?{tag:'figure',sample:thumb(x.querySelector('img')||x),width:(x.querySelector('img')||x).naturalWidth,height:(x.querySelector('img')||x).naturalHeight}:{tag:'p',text:x.textContent.slice(0,480)});
   return {ok:true,scheduled,channel,mid,stamp:[...e.querySelectorAll('time,[title],[datetime]')].map(t=>t.dateTime||t.title).filter(Boolean).slice(-8),text:body.innerText.slice(from,from+6000),length:body.innerText.length,structure:parts.slice(0,18).map(x=>x.tag==='p'?{tag:x.tag,start:x.text.slice(0,22),length:x.text.length}:x)};
 }
 if(a.op==='state'||a.op.startsWith('page:')){
  const messages=all('[data-message-id],.Message,.bubble[data-mid]').slice(-8);
  return {ok:true,channel,scheduled:all('.scheduled-messages,.chat.scheduled,.chat[data-type=scheduled],.chat.scheduled-messages').length>0||/отложенные сообщения|отложенная отправка|scheduled messages/i.test(all('.chat-info,.topbar,.chat-utils').map(e=>e.innerText).join(' ')),toolbar:all('.chat-input button,.btn-send,.btn-scheduled,.chat-input [role=button],.input-message-container button').slice(-14).map(e=>[clean(e),e.className.toString().slice(0,90)]),editors:editors.map(e=>[e.className,e.parentElement.className,e.parentElement.parentElement.className,e.querySelector('p')?.getAttribute('data-placeholder'),e.getAttribute('data-placeholder')]),editor:ed?(ed.setAttribute('data-neona-article','yes'),id(ed)):null,total:blocks.length,blocks:modal?[]:snap().slice(+a.op.split(':')[1]||0,(+a.op.split(':')[1]||0)+18).map(x=>({...x,length:x.text.length,text:x.text.slice(0,480)})),busy:uploading(ed),menu:menu.map(clean),dialog:modal?.innerText?.slice(-350),controls:keys.slice(0,90).map(e=>({text:clean(e),value:e.value,date:e.getAttribute('data-date'),selected:e.getAttribute('aria-selected')||e.classList.contains('selected'),element_id:e.matches('input,[contenteditable=true]')?id(e):'@article:'+(confirm(e)?'confirm:':'pick:')+token(e)})),messages:modal?[]:messages.map(e=>({id:e.dataset.mid||e.dataset.messageId,text:e.innerText.slice(0,90),stamp:e.querySelector('time,[title*="":""]')?.title})),buttons:all('button,[role=button],attach-menu-button').map(clean).filter(x=>/attach|article|влож|стать|schedule|отлож|send|отправ|прикреп/i.test(x)).slice(-20)};
 }
 if(a.op==='attach'){let q='#attach-menu-button,attach-menu-button,[aria-label=""Attach""],[aria-label=""Add attachment""],[aria-label=""Прикрепить""]';return hit((ed&&all(q,ed.closest('[role=dialog],.popup,.Modal')||document).at(-1))||all(q).at(-1))}
 if(a.op==='new'){if(editors.some(e=>e.textContent.trim())&&!ed)return fail('preserve_existing_draft');if(ed)return fail('draft_already_open');let r=hit(menu.find(e=>/^(article|статья|статью|создать статью)$/i.test(clean(e))));if(r.ok)window.__neonaArticleSubmitted=null;return r}
 if(a.op==='media')return hit(menu.find(e=>/^(photo or video|фото или видео|фото и видео|photo or video file|photos and videos)$/i.test(clean(e))));
 if(a.op==='calendar')return hit(menu.find(e=>/^(schedule message|отправить позже|запланировать сообщение)$/i.test(clean(e))));
 if(a.op==='queue')return hit(find('button,[role=button],.btn-scheduled',/open scheduled messages|scheduled messages|отложенные сообщения|отложенная отправка|открыть отложенные/i)||all('.btn-scheduled,.btn-schedule,.btn-scheduled-messages').at(-1));
 if(a.op.startsWith('pick:')||a.op.startsWith('confirm:')){
  let e=keys.find(e=>token(e)===a.op.split(':')[1]);
  if(e&&!confirm(e)&&!/^([0-9]{1,4}|следующий месяц|предыдущий месяц|next month|previous month)$/i.test(clean(e)))return fail('unexpected_calendar_action');if(!e||!modal||!/(отправить сегодня|отправить завтра|отправить сообщение|schedul|заплан|отлож|отправить позже|send on|отправить \d)/i.test(modal.innerText))return fail('calendar_changed_refind');
  if(confirm(e)!==a.op.startsWith('confirm:')||/^(send|отправить)( now| сейчас)?$/i.test(clean(e)))return fail('unexpected_submit');
  if(confirm(e)){if(uploading(ed))return fail('upload_still_running');if(!/\d{1,2}:\d{2}/.test(clean(e))||!ed)return fail('scheduled_time_not_explicit');if(window.__neonaArticleSubmitted===ed)return fail('already_submitted_check_queue');let h=hit(e);if(h.ok)window.__neonaArticleSubmitted=ed;return h}
  return hit(e);
 }
 if(!ed)return fail('article_editor_missing');
 if(a.op==='schedule'){if(uploading(ed)||Date.now()-(window.__neonaLastInline||0)<3500)return fail('upload_settling_wait');
  if(!ps.length||!ed.textContent.trim()||snap().some(b=>b.ready===false)||ed.querySelector('[aria-busy=true],.uploading'))return fail('article_not_ready');
  return hit(all('.btn-send.is-send,.btn-send.send,.btn-send:not(.is-voice):not(.is-record)').at(-1)||all('button,[role=button],.btn-send',ed.closest('[role=dialog],.popup,.Modal')||document).find(e=>/^(send message|отправить сообщение)(\s*\(ctrl\+enter\))?$/i.test(clean(e))),true)
 }
 if(a.op==='paste'){
  if(id(ed)!==a.eid||ed.textContent.trim()||ed.querySelector('figure'))return fail('nonempty_or_changed_editor');
  ed.focus();let dt=new DataTransfer();dt.setData('text/plain',a.value);
  ed.dispatchEvent(new ClipboardEvent('paste',{bubbles:true,cancelable:true,clipboardData:dt}));
  return {ok:true};
 }
 if(a.op.startsWith('caret:')){
  let [,n,o]=a.op.split(':'),p=ps[+n-1];if(!p)return fail('paragraph_missing');
  let i=o===undefined?p.textContent.length:+o;if(i>p.textContent.length)return fail('offset_out_of_range');
  let w=document.createTreeWalker(p,NodeFilter.SHOW_TEXT),t=w.nextNode(),r=document.createRange();while(t&&i>t.length){i-=t.length;t=w.nextNode()}
  ed.focus();r.setStart(t||p,i);r.collapse(true);let sel=getSelection();sel.removeAllRanges();sel.addRange(r);
  window.__neonaArticle36={channel,ed,r:r.cloneRange(),n:+n,idx:blocks.indexOf(p),signature:JSON.stringify(snap()),end:o===undefined||+o===p.textContent.length};return {ok:ed.contains(sel.anchorNode),paragraph:+n,index:blocks.indexOf(p),offset:o===undefined?p.textContent.length:+o};
 }
 if(a.op==='restore'){
  const m=window.__neonaArticle36;if(!m||m.channel!==channel||ed!==m.ed||!ed.contains(m.r.startContainer)||JSON.stringify(snap())!==m.signature)return fail('caret_stale_reselect');
  if(!menu.length)ed.focus();const s=getSelection();s.removeAllRanges();s.addRange(m.r.cloneRange());return {ok:true,index:m.idx};
 }
 if(a.op==='verify'){
  const m=window.__neonaArticle36;if(!m||m.channel!==channel)return fail('slot_changed');
  const z=snap(),v=z.splice(m.idx+1,1)[0];if(!v||v.tag!=='figure'||!v.ready||ed.querySelector('[aria-busy=true],.uploading'))return fail('figure_pending_or_misplaced');
  if(m.end&&JSON.stringify(z)!==m.signature)return fail('surrounding_text_changed');
  window.__neonaLastInline=Date.now();window.__neonaArticle36=null;return {ok:true,verified:true,paragraph:m.n,figure_index:m.idx+1};
 }
 return fail('unknown_article_action')
})";
        // VK: только выбранный профиль и идентификаторы открытой группы.
    async Task<Dictionary<string,object>> Vk654(string id,string key,CoreWebView2 core,string cmd){
        var url=core.Source;
        if(core.Profile.ProfileName!=key.Replace(':','-')||!WorkingUrlAllowed(key,url))return BridgeError(id,"vk_profile_mismatch");
        string script=@"(cmd=>{
 let parts=cmd.split(':');const explicit=/^\d+$/.test(parts[1])?parts.splice(1,1)[0]:null;const [,op,pid,cid]=parts, fail=error=>({ok:false,error}), pause=ms=>new Promise(r=>setTimeout(r,ms));
 const vis=e=>e&&e.getClientRects().length&&getComputedStyle(e).visibility!='hidden';
 const all=(root,sel)=>[...root.querySelectorAll(sel)].filter(vis);
 const btn=(root,n)=>{let a=all(root,'button,[role=button],[role=menuitem],a').filter(e=>[e.innerText,e.title,e.ariaLabel].some(v=>v?.trim()===n));return a.length===1?a[0]:null};
 if(!['vk.ru','vk.com'].includes(location.hostname))return fail('vk_required');
 const anchors=all(document,'a[href]').filter(a=>a.origin===location.origin);
 if(['groups','managed','more'].includes(op)){
 const full=location.pathname==='/groups/my_admin';if(!full&&location.pathname!=='/groups')return fail('open_groups_first');
 const clean=t=>(t||'').replace(/\s+/g,' ').trim();
 const tab=all(document,'span,div,button,a,[role=tab]').filter(e=>/^Управляемые( \d+)?$/.test(clean(e.innerText))).pop();
 const selected=tab?.closest('[aria-selected=true],[aria-checked=true],[data-selected=true]');
 if(op==='managed'){if(full)return {ok:true,full};if(!tab)return fail('managed_tab_missing');tab.click();return {ok:true,verify:true}}
 const items=anchors.filter(a=>a.ariaLabel&&clean(a.innerText).startsWith(clean(a.ariaLabel)+' ')&&/^\/[\w.]+$/.test(a.pathname)&&!a.innerText.includes('Подписаться'));
 if(op==='more'){if(!full){let link=anchors.find(a=>a.pathname==='/groups/my_admin');if(!link)return fail('open_managed_first');link.click();return {ok:true}}if(!items.length)return fail('no_cards');items.at(-1).scrollIntoView({block:'start'});window.scrollTo(0,document.documentElement.scrollHeight);return {ok:true}}
 return {ok:true,selected:full||!!selected,tab:tab?.parentElement.className,visibleOnly:true,path:location.pathname,links:items.map(a=>[a.pathname,clean(a.ariaLabel)]).slice(0,150),sample:anchors.filter(a=>a.ariaLabel&&a.innerText.includes('\n')).slice(0,3).map(a=>[a.pathname,a.ariaLabel,a.innerText.slice(0,60)])}}
 if(!explicit)return fail('group_id_required');
 const group=explicit,wall='-'+group+'_';
 const management=anchors.filter(a=>a.innerText.trim()==='Управление').map(a=>a.pathname+a.search).filter(p=>!p.includes('token'));
 const ids=[...new Set(all(document,'[data-post-id],[id^=post-]').map(e=>(e.dataset.postId||e.id).match(/^(?:post)?-(\d+)_/)?.[1]).filter(Boolean))];
 const known=new RegExp('^/(?:club|public)'+group+'/?$','i').test(location.pathname);
 const admin=management.some(p=>p.split('?')[0]===location.pathname+'/settings'||p.split('?')[0]===location.pathname||new RegExp('^/(club|public)'+group+'\\b').test(p));
 const home=!location.search&&admin&&(ids[0]===group||known&&!ids.length);
 const norm=t=>(t||'').replace(/\s+/g,' ').trim();
 const desc=e=>{let p=e;for(let i=0;i<8&&p;i++,p=p.parentElement){let t=norm(p.innerText);if(t)return t.slice(0,130)}return ''};
 if(home&&op==='nostory'){
 let d=all(document,'[role=dialog]');if(d.length!==1||!btn(d[0],'Опубликовать'))return fail('preview_needed');
 let changes=[];
 for(let [label,want] of [['Опубликовать в истории',false]]){
 let inputs=[...d[0].querySelectorAll('input[type=checkbox]')].filter(e=>desc(e).startsWith(label));
 if(inputs.length!==1)return fail('switch_unknown');
 if(inputs[0].checked!==want){inputs[0].click();changes.push(label)}}
 return {ok:true,changes}}
 // Чтение без изменения DOM. Сохраняем пустые строки и составные эмодзи.
 const rich=root=>{
 if(root.tagName==='TEXTAREA')return root.value;
 if(!root.querySelector('img'))return root.innerText;
 const walk=e=>{
 if(e.nodeType===3)return e.nodeValue;
 if(e.nodeType!==1||getComputedStyle(e).display==='none'||getComputedStyle(e).visibility==='hidden')return '';
 if(e.tagName==='BR')return '\n';
 if(e.tagName==='IMG'){
 let v=[e.alt,e.dataset.emoji,e.ariaLabel,e.title].find(x=>x&&/[\p{Extended_Pictographic}\p{Regional_Indicator}\u20e3]/u.test(x));
 if(v)return v;
 return /emoji/i.test(e.className+' '+e.src)?'\ufffd':''}
 let s='',block=false;
 for(const n of e.childNodes){
 let b=n.nodeType===1&&/^(block|flex|grid|list-item)$/.test(getComputedStyle(n).display);
 let t=walk(n);
 if(!t&&!b)continue;
 if((b||block)&&s&&!s.endsWith('\n'))s+='\n';
 if(b&&t==='\n')s+='\n';else s+=t;
 block=b}
 return s};
 return walk(root)};
 const proof=d=>{
 let a=[];
 for(const e of all(d,'img,video,[style*=background]')){
 if(e.closest('[contenteditable=true],button,[role=button]')&&e.closest('[contenteditable=true]'))continue;
 if(/emoji|avatar|sticker/i.test(e.className+' '+(e.src||'')))continue;
 let w=e.naturalWidth||e.videoWidth,h=e.naturalHeight||e.videoHeight,u=e.currentSrc||e.src;
 if(!u){let m=getComputedStyle(e).backgroundImage.match(/^url\([""']?([^""')]+)/);if(!m)continue;u=m[1];let im=new Image();im.src=u;w=im.naturalWidth;h=im.naturalHeight}
 if(!w||!h||Math.min(w,h)<60||Math.min(e.clientWidth,e.clientHeight)<45||e.complete===false)continue;
 let hash=2166136261;for(let i=0;i<u.length;i++)hash=Math.imul(hash^u.charCodeAt(i),16777619);
 a.push([hash>>>0,w,h,e.tagName])}
 return a};
 const usable=e=>vis(e)&&!e.closest('[aria-hidden=true],[inert]')&&!e.disabled&&e.ariaDisabled!=='true'&&getComputedStyle(e).pointerEvents!=='none'&&e.getBoundingClientRect().width>0&&e.getBoundingClientRect().height>0;
 const create=btn(document,'Создать');
 const choices=all(document,'button,[role=button],[role=menuitem],[role=option],a').filter(e=>usable(e)&&[e.innerText,e.ariaLabel,e.title].some(t=>t?.trim()==='Пост')&&!e.closest('[data-post-id],[id^=post-]'));
 const scoped=choices.filter(e=>e.closest('[role=menu],[role=listbox],[data-popper-placement],[class*=Popover],[class*=Dropdown]')||create?.getAttribute('aria-controls')&&document.getElementById(create.getAttribute('aria-controls'))?.contains(e));
 const choice=scoped.length===1?scoped[0]:choices.length===1?choices[0]:null;
 const forms=all(document,'[role=dialog]').filter(e=>!e.closest('[aria-hidden=true],[inert]')&&e.innerText.trim()&&e.getBoundingClientRect().width>100&&e.getBoundingClientRect().height>100);
 const form=forms.length===1?forms[0]:null;
 const ed=form?all(form,'[contenteditable=true],textarea').filter(e=>usable(e)&&!e.readOnly):[];
 const ready=ed.length===1&&form.innerText.includes('Далее')&&!!form.querySelector('input[type=file], [contenteditable=true]');
 const opening={create:!!usable(create),expanded:create?.ariaExpanded,choices:choices.length,scoped:scoped.length,choice:!!choice,forms:forms.length,editors:ed.length,ready,focused:ready&&ed[0].contains(document.activeElement)};
 if(op==='focus'&&home){if(!ready||rich(ed[0]).trim())return fail('empty_form_required');ed[0].focus({preventScroll:true});return {ok:true,step:'focus_requested'}}
 if(op==='state'){
 const ds=forms,d=form;
 return {ok:true,opening,home,admin,ids:ids.slice(0,3),management:management.map(p=>p.split('?')[0]),dialogs:ds.length,editor:d?all(d,'[contenteditable=true],textarea').map(e=>[e.getAttribute('aria-label'),e.getAttribute('placeholder'),rich(e).trim().slice(0,4000)]):[],preview:d?rich(d).slice(0,8000):'',attachments:d?proof(d):[],busy:!!d&&!!all(d,'progress,[role=progressbar],[aria-busy=true]').filter(e=>e.getAttribute('aria-valuenow')!=='100').length,options:d?all(d,'input,[role=switch],[role=checkbox]').map(e=>[e.type,e.checked,e.ariaChecked,desc(e)]):[],media:d?all(d,'video,img,[style*=background-image]').map(e=>[e.tagName,e.clientWidth,e.clientHeight]).slice(0,15):[]}}
 const detail=!!pid&&(location.pathname==='/wall'+wall+pid||new URLSearchParams(location.search).get('w')==='wall'+wall+pid);if(!home&&!(detail&&(known||location.pathname==='/wall'+wall+pid||admin)&&['comments','inspect'].includes(op)))return fail('wrong_group');
 const post=()=>detail&&all(document,'[role=dialog][aria-label=Пост]').length===1?all(document,'[role=dialog][aria-label=Пост]')[0]:document.querySelector('[data-post-id=""'+wall+pid+'""],[id=""post'+wall+pid+'""]');
 const replies=()=>all(document,'[id^=""reply-'+group+'_""],[data-comment-id]').filter(e=>post()?.contains(e));
 const rid=e=>(e.dataset.commentId||e.id).match(/(\d+)$/)?.[1];
 if(op==='comments')return post()?{ok:true,visibleOnly:true,restricted:post().innerText.includes('ограничил возможность комментирования')?true:null,comments:replies().map(e=>({id:rid(e),text:e.innerText.slice(0,3000)})).slice(0,100)}:fail('post_not_loaded');
 if(op==='post'&&home){let b=choice;if(!b||ready)return fail('post_choice_missing');b.click();return {ok:true,step:'check_editor'}}
 if(op==='compose'&&home){
 if(all(document,'[role=dialog]').some(e=>e.innerText.trim()&&e.getBoundingClientRect().width>100&&e.getBoundingClientRect().height>100&&e.getAttribute('aria-hidden')!=='true'))return fail('dialog_open');
 let b=create;if(!usable(b))return fail('create_missing');b.click();return {ok:true,step:""choose_post""};
 }
 if(op==='publish'&&home){
 let ds=all(document,'[role=dialog]');if(ds.length!==1)return fail('editor_required');
 let b=btn(ds[0],'Опубликовать');if(!b||b.disabled||b.ariaDisabled==='true')return fail('preview_required');
 b.click();return {ok:true,step:'submitted_verify_posts',verified:false};}
 if(op==='inspect'&&pid&&post())return {ok:true,controls:all(post(),'button,[role=button],[contenteditable=true],textarea,[data-comment-id],[id^=reply]').map(e=>[e.tagName,e.id,e.ariaLabel,e.title,e.className?.toString().slice(0,55),e.innerText.slice(0,40)]).slice(-32)};
 if(!pid||!post()||!vis(post()))return fail('post_not_visible');
 let root=post();if(cid){let rows=replies().filter(e=>rid(e)===cid&&root.contains(e));if(rows.length!==1)return fail('comment_not_unique');root=rows[0]}
 const label={pin:'Закрепить',delete:'Удалить запись',remove:'Удалить комментарий'}[op];if(!label)return fail('unknown_command');
 let b=btn(root,'Действия')||btn(root,'Ещё');if(!b)return fail('menu_not_unique');
 const menus=all(document,'[role=menu]');
 if(menus.length){if(menus.length!==1||!menus[0].id||b.getAttribute('aria-controls')!==menus[0].id)return fail('verify_menu_target');
 let action=btn(menus[0],label)||(op!=='pin'&&btn(menus[0],'Удалить'));if(!action)return fail('action_missing');action.click();return {ok:true,step:'verify_or_confirm',verified:false}}b.scrollIntoView({block:'center'});b.click();return {ok:true,step:'menu_requested_verify_target',verified:false};
 })("+json.Serialize(cmd)+")";
        var raw=await core.ExecuteScriptAsync(script);
        if(core.Source!=url)return BridgeError(id,"vk_navigation_verify");
        var result=json.Deserialize<Dictionary<string,object>>(raw);
        if(result==null)return BridgeError(id,"vk_no_result");
        result["id"]=id;result["slot_id"]=key;return result;
    }
    async Task<Dictionary<string,object>> Article36(string id,string key,CoreWebView2 core,string op,string value=null,string eid=null,bool normal=false){
      string url=core.Source,step=op;
      if(!key.StartsWith("telegram:")||core.Profile.ProfileName!=key.Replace(':','-')||!WorkingUrlAllowed(key,url))return BridgeError(id,"article_profile_mismatch");
      Func<string,Task<Dictionary<string,object>>> run=async action=>{
        step=action;
        if(core.Source!=url)throw new InvalidOperationException("slot_changed");
        var raw=await core.ExecuteScriptAsync((normal?TgNormalJs660:ArticleJs36)+"("+json.Serialize(new{op=action,value,eid})+")");
        var r=json.Deserialize<Dictionary<string,object>>(raw);
        if(r==null)throw new InvalidOperationException("script_no_result");
        r["id"]=id;r["slot_id"]=key;return r;
      };
      Func<Dictionary<string,object>,bool> good=r=>r.ContainsKey("ok")&&true.Equals(r["ok"]);
      Func<string,Task<Dictionary<string,object>>> click=async action=>{
        var r=await run(action);if(!good(r))return r;
        var right=true.Equals(r["right"]);
        foreach(var type in new[]{"mouseMoved","mousePressed","mouseReleased"}){
          if(core.Source!=url)throw new InvalidOperationException("slot_changed");
          await core.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent",json.Serialize(new{type,x=r["x"],y=r["y"],button=type=="mouseMoved"?"none":right?"right":"left",buttons=type=="mousePressed"?(right?2:1):0,clickCount=type=="mouseMoved"?0:1}));
        }
        await Task.Delay(action=="attach"?130:420);return r;
      };
      bool temp=selected!=key||frames[key].Visibility!=Visibility.Visible;
      using(var surface=new BridgeSlotSurface(frames[key],temp)){
       try{
        if(temp)await Task.Delay(220);
        if(op.StartsWith("page:")||op.StartsWith("message:")||op=="state"||op.StartsWith("caret:"))return await run(op);
        if(op=="paste"){
          var r=await run("paste");if(!good(r))return r;await Task.Delay(300);
          var check=await core.ExecuteScriptAsync(@"(()=>{let e=document.querySelector('[data-neona-mcp-id=""'+ "+json.Serialize(eid)+@" +'""]');return e&&Array.from(e.children).map(x=>x.textContent).join('\n')})()");
          var expected=value.Replace("\r\n","\n");var observed=json.Deserialize<string>(check);
          bool match=observed==expected||observed==expected+"\n";
          return match?new Dictionary<string,object>{{"ok",true},{"id",id},{"matched",true},{"length",value.Length}}:BridgeError(id,"article_paste_mismatch_inspect_draft");
        }
        if(op=="upload"){
          var before=await run("restore");if(!good(before))return before;
          var rec=core.GetDevToolsProtocolEventReceiver("Page.fileChooserOpened");
          var signal=new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
          EventHandler<CoreWebView2DevToolsProtocolEventReceivedEventArgs> handler=(sender,e)=>signal.TrySetResult(e.ParameterObjectAsJson);
          rec.DevToolsProtocolEventReceived+=handler;
          try{
            await core.CallDevToolsProtocolMethodAsync("Page.enable","{}");
            await core.CallDevToolsProtocolMethodAsync("Page.setInterceptFileChooserDialog","{\"enabled\":true}");
            var attach=await click("attach");if(!good(attach))return attach;
            var restore=await run("restore");if(!good(restore))return restore;
            var media=await click("media");if(!good(media))return media;
            if(await Task.WhenAny(signal.Task,Task.Delay(3000))!=signal.Task)return BridgeError(id,"article_file_chooser_timeout");
            var ch=json.Deserialize<Dictionary<string,object>>(await signal.Task);
            if(!ch.ContainsKey("backendNodeId")||core.Source!=url)return BridgeError(id,"article_chooser_changed");
            restore=await run("restore");if(!good(restore))return restore;
            await core.CallDevToolsProtocolMethodAsync("DOM.setFileInputFiles",json.Serialize(new{backendNodeId=ch["backendNodeId"],files=new[]{value}}));
          }finally{rec.DevToolsProtocolEventReceived-=handler;await core.CallDevToolsProtocolMethodAsync("Page.setInterceptFileChooserDialog","{\"enabled\":false}");}
          Dictionary<string,object> verify=null;
          for(int i=0;i<32;i++){await Task.Delay(300);verify=await run("verify");if(good(verify))return verify;}
          return verify;
        }
        if(op.StartsWith("delete:")){
          var ctx=await click("context:"+op.Substring(7));if(!good(ctx))return ctx;
        }
        if(op=="calendar"||op=="schedule"){
          for(int i=0;i<20;i++){var probe=await run("schedule");if(good(probe))break;
            if(!probe.ContainsKey("error")||!new[]{"article_not_ready","upload_settling_wait"}.Contains(Convert.ToString(probe["error"])))return probe;
            if(i==19)return probe;await Task.Delay(320);}
        }
        if(op=="new"||op=="calendar"){
          var target=await run(op);
          if(!good(target)){
            if(target.ContainsKey("error")&&(string)target["error"]=="draft_already_open")return target;
            var open=await click(op=="new"?"attach":"schedule");if(!good(open))return open;
            for(int i=0;i<10;i++){target=await run(op);if(good(target))break;await Task.Delay(130);}
            if(!good(target))return target;
          }
        }
        if(op.StartsWith("confirm:"))await Task.Delay(600);
        var dispatched=await click(op);if(!good(dispatched))return dispatched;
        await Task.Delay(280);var state=await run("state");state["dispatched"]=op;state["verified"]=false;
        if(op=="new"){for(int i=0;i<8&&state["editor"]==null;i++){await Task.Delay(180);state=await run("state");}
          state["verified"]=state["editor"]!=null;if(state["editor"]==null){state["ok"]=false;state["error"]="article_editor_not_detected";}}
        if(op=="calendar"&&!state.ContainsKey("dialog")){state["ok"]=false;state["error"]="schedule_dialog_missing";}
        if(op.StartsWith("confirm:")){
          for(int i=0;i<16;i++){
            if(state.ContainsKey("scheduled")&&true.Equals(state["scheduled"]))break;
            await Task.Delay(380);state=await run("state");
          }
          state["dispatched"]=op;state["verified"]=false;state["next"]="Read scheduled queue and compare ID, timestamp, full text and images. Do not retry automatically.";
          if(!state.ContainsKey("scheduled")||!true.Equals(state["scheduled"])){state["ok"]=false;state["error"]="schedule_unconfirmed_check_queue";state["step"]="confirm";}
        }
        return state;
       }catch(Exception ex){var r=BridgeError(id,"article_step_failed");r["step"]=step;r["detail"]=ex.Message;return r;}
      }
    }


    private static string VkOpenTarget671(string before,string group){
        Uri u;
        if(!System.Text.RegularExpressions.Regex.IsMatch(group??"",@"^[1-9][0-9]{0,15}$")||
            !Uri.TryCreate(before,UriKind.Absolute,out u)||u.Scheme!="https"||!String.IsNullOrEmpty(u.UserInfo)||
            !(u.Host=="vk.ru"||u.Host=="vk.com"||u.Host=="www.vk.ru"||u.Host=="www.vk.com"))return "";
        return u.GetLeftPart(UriPartial.Authority)+"/club"+group;
    }
    private static string VkGroupId670(string address) {
        Uri u;
        if(!Uri.TryCreate(address,UriKind.Absolute,out u)||u.Scheme!="https"||!String.IsNullOrEmpty(u.UserInfo)||
            !(u.Host=="vk.ru"||u.Host=="vk.com"||u.Host=="www.vk.ru"||u.Host=="www.vk.com"))return "";
        var m=System.Text.RegularExpressions.Regex.Match(u.AbsolutePath,@"^/(?:club|public|wall-)([1-9][0-9]{0,15})/?$");
        return m.Success?m.Groups[1].Value:"";
    }
    private static bool ExpectedVkClipUpload670(string before,string after) {
        string group=VkGroupId670(before);Uri u;
        if(group==""||!Uri.TryCreate(after,UriKind.Absolute,out u)||u.Scheme!="https"||!String.IsNullOrEmpty(u.UserInfo)||
            !(u.Host=="vk.ru"||u.Host=="vk.com"||u.Host=="www.vk.ru"||u.Host=="www.vk.com"))return false;
        return u.AbsolutePath=="/clips/upload-"+group||u.AbsolutePath=="/clips/upload-"+group+"/";
    }
    private const string VkCalVisible670=@"(()=>{const v=e=>!!e&&e.getClientRects().length&&getComputedStyle(e).visibility==='visible';return [...document.querySelectorAll('input[aria-label]')].some(e=>v(e)&&/^(Изменить час|Change hour)$/i.test(e.getAttribute('aria-label')||''))&&[...document.querySelectorAll('input[aria-label]')].some(e=>v(e)&&/^(Изменить минуту|Change minute)$/i.test(e.getAttribute('aria-label')||''));})()";

    // Calendar dismissal must not use Escape: VK post editor interprets it as close draft.
    private const string VkScheduleLabels671=@"(()=>{const v=e=>e.isConnected&&e.getClientRects().length&&getComputedStyle(e).visibility==='visible';
        const clean=e=>(e.innerText||e.textContent||'').replace(/\s+/g,' ').trim();
        const btn=[...document.querySelectorAll('button,[role=button]')].filter(v);
        return {submit:btn.filter(e=>/^(Запланировать публикацию|Добавить в очередь)$/i.test(clean(e))).map(clean),
        date:btn.filter(e=>/(?:Завтра|Сегодня|\d{1,2}\s+[а-яё]{3,})\s+в\s+\d{1,2}:\d{2}/i.test(clean(e))).map(clean).slice(0,4),
        warning:[...document.querySelectorAll('[role=dialog],.popup,.popup-container')].filter(v).some(e=>/Сохранить черновик\?|Черновик нельзя создать с датой публикации/.test(clean(e))||/Если начать заново, черновик удалится/.test(clean(e)))};
    })()";
    private const string VkOutsideCal671=@"(()=>{const v=e=>e.isConnected&&e.getClientRects().length&&getComputedStyle(e).visibility==='visible';
        const clean=e=>(e.innerText||e.textContent||'').replace(/\s+/g,' ').trim();
        const interactive='button,a,input,textarea,select,[role=button],[role=link],[role=menuitem],[role=tab],[contenteditable=true],label,[onclick]';
        const submit=[...document.querySelectorAll('button,[role=button]')].filter(e=>v(e)&&/^(Запланировать публикацию|Добавить в очередь)$/i.test(clean(e)));
        if(submit.length!==1)return {ok:false,reason:'schedule_button_not_unique'};
        const isPost=clean(submit[0])==='Добавить в очередь';
        const dialog=submit[0].closest('[role=dialog]');
        const labels=isPost?['Настройки']:['Клип загружен и обработан','Публикация клипа'];
        for(const label of labels){
            const matches=[...document.querySelectorAll('h1,h2,h3,h4,div,span,p')].filter(e=>v(e)&&clean(e)===label&&!e.closest(interactive)&&
                (!dialog||dialog.contains(e))&&![...e.children].some(c=>v(c)&&clean(c)===label));
            const safe=[];
            for(const e of matches){
                const r=e.getBoundingClientRect(),x=r.left+r.width/2,y=r.top+r.height/2;
                if(x<1||y<1||x>=innerWidth-1||y>=innerHeight-1)continue;
                const hit=document.elementFromPoint(x,y);
                if(!hit||!e.contains(hit)||hit.closest(interactive))continue;
                safe.push({x,y,label});
            }
            if(safe.length===1)return {ok:true,...safe[0]};
        }
        return {ok:false,reason:'no_unique_noninteractive_heading'};
    })()";
    private async Task<Dictionary<string,object>> VkCalendarClose671(string id,string key,CoreWebView2 core){
        string before=core.Source;
        if(!key.StartsWith("vk:")||core.Profile.ProfileName!=key.Replace(':','-')||!WorkingUrlAllowed(key,before))
            return BridgeError(id,"vk_wrong_slot_profile");
        var prior=json.Deserialize<Dictionary<string,object>>(await core.ExecuteScriptAsync(VkScheduleLabels671));
        if(await core.ExecuteScriptAsync(VkCalVisible670)!="true")
            return new Dictionary<string,object>{{"id",id},{"ok",true},{"slot_id",key},{"calendar_closed",true},{"dispatched",false},{"message_sent",false},{"next","Verify the existing date and active scheduling button; no action performed."}};
        var point=json.Deserialize<Dictionary<string,object>>(await core.ExecuteScriptAsync(VkOutsideCal671));
        if(point==null||!true.Equals(point["ok"]))
            return new Dictionary<string,object>{{"id",id},{"ok",false},{"error","vk_calendar_safe_target_missing"},{"action_performed",false},{"message_sent",false},{"detail",point},{"next","Calendar remains open. Do not send Escape or click outside the editor. Inspect screenshot; close with a click on the static Settings heading, then verify the editor still exists."}};
        double x=Convert.ToDouble(point["x"]),y=Convert.ToDouble(point["y"]);
        await Mouse4(core,"mousePressed",x,y,1,1);
        await Mouse4(core,"mouseReleased",x,y,0,1);
        await Task.Delay(350);
        bool closed=core.Source==before&&await core.ExecuteScriptAsync(VkCalVisible670)=="false";
        var after=json.Deserialize<Dictionary<string,object>>(await core.ExecuteScriptAsync(VkScheduleLabels671));
        bool retained=prior!=null&&after!=null&&!true.Equals(after["warning"])&&json.Serialize(prior["submit"])==json.Serialize(after["submit"])&&json.Serialize(after["submit"])!="[]";
        bool dateSame=prior!=null&&after!=null&&json.Serialize(prior["date"])==json.Serialize(after["date"]);
        return new Dictionary<string,object>{{"id",id},{"ok",closed&&retained&&dateSame},{"slot_id",key},{"calendar_closed",closed},{"form_retained",retained},{"date_unchanged",dateSame},{"action_performed",true},{"message_sent",false},{"clicked_heading",point["label"]},{"before",prior},{"after",after},{"next",closed&&retained&&dateSame?"Read selected date/time and find a fresh schedule button; submit once then verify queue.":"Stop: calendar or editor state changed; do not submit or retry blindly."}};
    }
    private async Task<Dictionary<string,object>> BridgeSlotFind(string id,string key,string query)
    {
        if(String.IsNullOrWhiteSpace(query)||query.Length>200)return BridgeError(id,"invalid_query");
        if(query.StartsWith("@vk:post-media")||query.StartsWith("@vk:post-file"))return await Scoped664(id,key,query);if(query.StartsWith("@vk:dm"))return await Dm666(id,key,query);if(query.StartsWith("@vk:post-delete"))return await WallDelete668(id,key,query);if(query=="@media"||query.StartsWith("@seek:")||query.StartsWith("@file:"))return await Media57(id,key,query);
        if(query=="@downloads"){
            foreach(var j in jobs5.Where(x=>x.tab=="slot:"+key&&x.state=="waiting"&&x.until<DateTime.UtcNow))j.state="not_started";
            return new Dictionary<string,object>{{"id",id},{"ok",true},{"slot_id",key},{"jobs",jobs5.Where(x=>x.tab=="slot:"+key).Reverse().Take(20).Select(x=>new{x.id,x.state,x.bytes,x.name,x.error,path=x.state=="completed"?x.path:null}).ToArray()}};
        }
        if(query=="@attachment"||query=="@save")return await BridgeSlotCaptureVisual(id,key,true,query=="@save");
        if(query=="@visual.screenshot")return await BridgeSlotCaptureVisual(id,key);
        WebView2 view;CoreWebView2 core;
        if(!await BridgeEnsureSlotReady(key)||!BridgeSlotReady(key,out view,out core))return BridgeError(id,"slot_not_open");
        if(key.StartsWith("telegram:")&&query=="@tg:state")return await Article36(id,key,core,"state",normal:true);
        if(key.StartsWith("vk:")&&query!=null&&System.Text.RegularExpressions.Regex.IsMatch(query,@"^@vk:(?:groups|[1-9][0-9]{0,15}:(?:state|(?:inspect|comments):[1-9][0-9]{0,15}))$"))return await Vk654(id,key,core,query);if(key.StartsWith("telegram:")&&query!=null&&System.Text.RegularExpressions.Regex.IsMatch(query,@"^@article(:page:[0-9]{1,6}|:message:[0-9]{1,22}(:[0-9]{1,7})?)?$"))return await Article36(id,key,core,query=="@article"?"state":query.Substring(9));
          string original=core.Source;
        bool temporary=selected!=key||frames[key].Visibility!=Visibility.Visible;
        using(var surface=new BridgeSlotSurface(frames[key],temporary))
        {
            if(temporary)await Task.Delay(query=="@stories"?950:220);
            bool metrics622=query=="@viewport"||query.StartsWith("@zoom:")||query.StartsWith("@posts");
            if(query.StartsWith("@zoom:")){
                int pct;
                if(!Int32.TryParse(query.Substring(6),out pct)||pct<50||pct>200)return BridgeError(id,"zoom_percent_expected_50_to_200");
                try{view.ZoomFactor=pct/100.0;await Task.Delay(350);}catch{return BridgeError(id,"zoom_unavailable");}
            }
            string prefix="neona-"+Guid.NewGuid().ToString("N").Substring(0,10)+"-";
            string script=@"(()=>{
                const q=__QUERY__.toLowerCase();
                const prefix=__PREFIX__;
                const clean=(s,n=160)=>(typeof s==='string'?s:'').replace(/\s+/g,' ').trim().slice(0,n);
                const isEditable=e=>!!e&&(e.isContentEditable||e.matches('input:not([type=password]):not([type=hidden]),textarea,[role=textbox]'));
                const visible=e=>{if(!e)return false;const r=e.getBoundingClientRect();if(r.width<1||r.height<1)return false;
                    for(let p=e;p&&p!==document;p=p.parentElement){if(p.hasAttribute('hidden')||p.getAttribute('aria-hidden')==='true')return false;const z=getComputedStyle(p);if(z.display==='none'||z.visibility==='hidden')return false;}return true;};
                const overlaySelector='[role=dialog],.modal,[class*=modalContainer],[aria-modal=true],.popup,.popup-container,.media-editor,.send-file-popup,.chat-input-attached-media';
                const overlays=[...document.querySelectorAll(overlaySelector)].filter(visible);
                const active=document.activeElement;
                if(/(^|\.)vk\.(ru|com)$/.test(location.hostname) && (q==='@vk:calendar-close'||q==='закрыть календарь')){
                    const hour=[...document.querySelectorAll('input[aria-label]')].find(e=>visible(e)&&/^(Изменить час|Change hour)$/i.test(e.getAttribute('aria-label')||''));
                    const minute=[...document.querySelectorAll('input[aria-label]')].find(e=>visible(e)&&/^(Изменить минуту|Change minute)$/i.test(e.getAttribute('aria-label')||''));
                    return {matches:hour&&minute?[{element_id:'@vk:calendar-close',tag:'button',role:'button',text:'Закрыть календарь',aria:'Закрыть календарь',editable:false,modal:true}]:[],count:hour&&minute?1:0,calendar_open:!!(hour&&minute),modal_count:overlays.length};
                }
                if(q==='@viewport'||q.startsWith('@zoom:')||q.startsWith('@posts')){
 const root=document.documentElement;
 const info={width:innerWidth,height:innerHeight,client_width:root.clientWidth,scroll_width:root.scrollWidth,scale:devicePixelRatio,scroll_x:scrollX,modal_count:overlays.length,url:location.href.slice(0,512)};
 if(!q.startsWith('@posts'))return info;
 if(!/(^|\.)vk\.(ru|com)$/.test(location.hostname))return {error622:'vk_page_required'};
 const posts=[],seen=new Set(),needle=q.slice(6).replace(/^:/,'').trim();
 const selector='[data-post-id],[id^=post],article,[data-testid=post]';
 const postId=e=>((e.getAttribute('data-post-id')||'').match(/^-?\d+_\d+$/)||[])[0]||((e.id||'').match(/^post(-?\d+_\d+)$/)||[])[1];
 let n=0;
 for(const el of document.querySelectorAll(selector)){
   if(!visible(el))continue;
   const pid=postId(el)||((el.querySelector('a[href*=""/wall""]')?.pathname||'').match(/^\/wall(-?\d+_\d+)$/)||[])[1];
   if(!pid||seen.has(pid))continue;
   const url=location.origin+'/wall'+pid,body=clean(el.innerText,12000);
   if(needle&&!body.toLowerCase().includes(needle)&&!url.includes(needle))continue;
   const menus=[];
   for(const e of el.querySelectorAll('button,[role=button],[aria-haspopup],.PostHeaderActions__action')){
     const label=clean(e.getAttribute('aria-label')||e.title||e.innerText,80);
     if(!visible(e)||!(/^(ещ[её]|действия|меню|more|actions|post actions|показать действия|дополнительные действия)( |$)/i.test(label)||/post.*(more|actions|menu)/i.test(e.getAttribute('data-testid')||'')))continue;
     if(e.closest('[data-post-id]')&&postId(e.closest('[data-post-id]'))!==pid)continue;
     const r=e.getBoundingClientRect(),x=r.left+r.width/2,y=r.top+r.height/2;
     const eid=prefix+(++n);
     e.setAttribute('data-neona-mcp-id',eid);
     e.setAttribute('data-neona-post622',pid);
     menus.push({label,element_id:eid,x:Math.round(x),y:Math.round(y),reachable:e.contains(document.elementFromPoint(x,y))});
     if(menus.length>=4)break;
   }
   if(!menus.length&&!postId(el)&&el.querySelector('[data-post-id]'))continue;
   seen.add(pid);posts.push({post_id:pid,url,text:body.slice(0,230),menus});
   if(posts.length>=25)break;
 }
 return {...info,posts,count:posts.length};
}
                if(q==='@stories'&&location.hostname.endsWith('.instagram.com')){
                    const out=[];
                    for(let e of document.querySelectorAll('img,canvas')){
                        let r=e.getBoundingClientRect();
                        if(r.width<42||r.width>150||r.top<0||r.top>180||r.left<80||r.right>innerWidth||Math.abs(r.width-r.height)>8)continue;
                        if(out.some(v=>Math.abs(v.left-r.left)<16))continue;
                        let p=e,label='';
                        for(let i=0;i<8&&p;i++,p=p.parentElement){let t=clean(p.innerText,80);if(t&&t.length<55){label=t;break}}
                        let target=document.elementFromPoint(r.left+r.width/2,r.top+r.height/2);
                        if(!target||target.closest('a[href]:not([href*=""/stories/""])'))continue;
                        const eid=prefix+(out.length+1);target.setAttribute('data-neona-mcp-id',eid);
                        out.push({element_id:eid,left:r.left,text:label,alt:clean(e.alt,100)});
                    }
                    return {matches:out,count:out.length};
                }
                const all=[...new Set([active,
                     ...(location.hostname==='web.telegram.org'?document.querySelectorAll('.btn-menu-item,[role=menuitem],.MenuItem,.menu-item,[role=menu] button,.bubble.menu-item'):[]),
                    ...overlays.flatMap(x=>[x,...x.querySelectorAll('button,a,input,textarea,[contenteditable],[role=button],[role=textbox],[role=tab],[role=gridcell],[role=option],[role=menuitem],[tabindex],[aria-label],[placeholder],[aria-placeholder],[data-placeholder],[title]')]),
                    ...document.querySelectorAll('button,a,input,textarea,[contenteditable],[role=button],[role=textbox],[role=tab],[role=gridcell],[role=option],[role=menuitem],[tabindex],[aria-label],[placeholder],[aria-placeholder],[data-placeholder],[title]')
                ])].filter(visible);
                const out=[];
                for(const e of all){
                    if(e.matches('input[type=password],input[type=hidden],:disabled,[aria-disabled=true]'))continue;
                    const edit=isEditable(e);
                    const modal=e.closest(overlaySelector);
                    const attr=clean(e.getAttribute('placeholder')||e.getAttribute('aria-placeholder')||e.getAttribute('data-placeholder')||e.getAttribute('data-text')||e.getAttribute('data-empty-text'),150);
                    let inherited='';
                    if(edit){
                        for(let p=e.parentElement,i=0;p&&i<3;i++,p=p.parentElement){
                            const names=['placeholder','aria-label','aria-placeholder','data-placeholder','data-text','data-empty-text','title'];
                            inherited+=' '+names.map(n=>p.getAttribute(n)||'').join(' ');
                            const pseud=getComputedStyle(p,'::before').content;
                            if(pseud&&pseud!=='none'&&pseud!=='normal')inherited+=' '+pseud;
                            for(const x of p.querySelectorAll('[class*=placeholder],[data-placeholder],[aria-placeholder]')){inherited+=' '+(x.textContent||'').slice(0,100);}
                        }
                    }
                    const alias=edit&&modal&&/send photo|send video|caption|подпис|отправить фото/i.test(modal.innerText||'')?'caption add a caption подпись': '';
                    const d={tag:e.tagName.toLowerCase(),role:clean(e.getAttribute('role'),40),text:clean(e.innerText||((e.matches('[role=gridcell],[role=tab]'))?e.textContent:''),150),
                        aria:clean(e.getAttribute('aria-label'),130),placeholder:attr||clean(inherited,130),title:clean(e.getAttribute('title'),110),
                        type:clean(e.getAttribute('type'),30),editable:edit,active:e===active,modal:!!modal};
                    if(location.hostname==='web.telegram.org'&&e.matches('.btn-menu-item,[role=menuitem],.MenuItem,.menu-item,[role=menu] button,.bubble.menu-item')){
                         d.role='menuitem';d.text=clean(d.aria||d.title||e.innerText||e.textContent).replace(/[\uE000-\uF8FF]/g,'').trim();
                     }
                     const hay=[d.role==='menuitem'&&/^(статья|article|создать статью)$/i.test(d.text)?'статья article':'',d.text,d.aria,d.placeholder,d.title,d.role,d.tag,alias,edit?'contenteditable editor editable message input':'',e===active&&edit?'active active_editable':''].join(' ').toLowerCase();
                    if(!hay.includes(q)||e===document.body)continue;
                    let eid=e.getAttribute('data-neona-mcp-id');if(!/^neona-[a-f0-9]{10}-[0-9]+$/.test(eid||'')){eid=prefix+(out.length+1);e.setAttribute('data-neona-mcp-id',eid)}
                    d.element_id=eid;out.push(d);if(out.length>=25)break;
                }
                const rank69=d=>[d.text,d.title,d.aria,d.placeholder].some(v=>v.toLowerCase()===q)?100+(['tab','gridcell','option'].includes(d.role)?15:0):d.modal?50:d.editable||d.tag==='button'||d.tag==='a'||['tab','gridcell'].includes(d.role)?20:0;
                out.sort((a,b)=>rank69(b)-rank69(a));
                return {matches:out,count:out.length,active_editable:isEditable(active)&&visible(active),modal_count:overlays.length};
            })()".Replace("__PREFIX__",json.Serialize(prefix)).Replace("__QUERY__",json.Serialize(query.Trim()));
            var job=core.ExecuteScriptAsync(script);
            if(await Task.WhenAny(job,Task.Delay(6000))!=job)return BridgeError(id,"slot_find_timeout");
            Dictionary<string,object> found;
            try{found=json.Deserialize<Dictionary<string,object>>(await job);}catch{return BridgeError(id,"slot_script_failed");}
            if(found==null||core.Source!=original)return BridgeError(id,"slot_changed_during_find");
            if(found.ContainsKey("error622"))return BridgeError(id,"vk_page_required");
            if(metrics622)found["zoom_percent"]=Math.Round(view.ZoomFactor*100);
            found["id"]=id;found["ok"]=true;found["service"]=key.Split(':')[0];found["profile"]=key.Split(':')[1];found["slot_id"]=key;found["query"]=query;
            return found;
        }
    }

    private async Task<Dictionary<string,object>> BridgeSlotClick(string id,string key,string elementId)
    {
        if(String.IsNullOrWhiteSpace(elementId)||elementId.Length>100)return BridgeError(id,"invalid_element");
        WebView2 view;CoreWebView2 core;
        if(!await BridgeEnsureSlotReady(key)||!BridgeSlotReady(key,out view,out core))return BridgeError(id,"slot_not_open");
        if(key.StartsWith("telegram:")&&System.Text.RegularExpressions.Regex.IsMatch(elementId,@"^@tg:(?:calendar|queue|(?:pick|confirm):[0-9a-f]{12})$"))return await Article36(id,key,core,elementId.Substring(4),normal:true);
        if(elementId.StartsWith("@vk:dm-"))return await Dm666(id,key,elementId);if(elementId.StartsWith("@vk:post-delete-"))return await WallDelete668(id,key,elementId);if(key.StartsWith("vk:")&&System.Text.RegularExpressions.Regex.IsMatch(elementId,@"^@vk:(?:managed|more|[1-9][0-9]{0,15}:(?:focus|nostory|compose|post|publish|(?:pin|delete):[1-9][0-9]{0,15}|remove:[1-9][0-9]{0,15}:[1-9][0-9]{0,15}))$"))return await Vk654(id,key,core,elementId);if(key.StartsWith("telegram:")&&elementId.StartsWith("@article:"))return await Article36(id,key,core,elementId.Substring(9));
          if(key.StartsWith("instagram:")&&System.Text.RegularExpressions.Regex.IsMatch(elementId,@"^https://(?:www[.])?instagram[.]com/(?:p|reel|tv)/[A-Za-z0-9_-]{1,48}/?$")){
 var target="https://www.instagram.com/"+new Uri(elementId).AbsolutePath.Trim('/')+"/";
 if(!WorkingUrlAllowed(key,target)||core.Profile.ProfileName!=key.Replace(':','-'))return BridgeError(id,"profile_mismatch");
 var done=new TaskCompletionSource<bool>();
 EventHandler<CoreWebView2NavigationCompletedEventArgs> handler=(sender,args)=>{if(core.Source==target)done.TrySetResult(args.IsSuccess);};
 core.NavigationCompleted+=handler;
 try{
 core.Navigate(target);
 if(await Task.WhenAny(done.Task,Task.Delay(12000))!=done.Task||!done.Task.Result||core.Source!=target)return BridgeError(id,"instagram_navigation_unconfirmed");
 return new Dictionary<string,object>{{"id",id},{"ok",true},{"slot_id",key},{"url",core.Source}};
 }finally{core.NavigationCompleted-=handler;}
}
bool temporary=selected!=key||frames[key].Visibility!=Visibility.Visible;
        using(var surface=new BridgeSlotSurface(frames[key],temporary))
        {
            if(temporary)await Task.Delay(180);
            

            if(key.StartsWith("vk:")&&System.Text.RegularExpressions.Regex.IsMatch(elementId,@"^@vk:open:[1-9][0-9]{0,15}$")){
                string group=elementId.Substring(9);
                string before=core.Source, dest=VkOpenTarget671(before,group);
                if(dest==""||core.Profile.ProfileName!=key.Replace(':','-')||!WorkingUrlAllowed(key,dest))
                    return BridgeError(id,"vk_wrong_slot_profile");
                if(new Uri(before).AbsolutePath.StartsWith("/clips/upload-",StringComparison.OrdinalIgnoreCase))
                    return BridgeError(id,"vk_clip_draft_present");
                if(await core.ExecuteScriptAsync(@"(()=>{const v=e=>e.getClientRects().length&&getComputedStyle(e).visibility==='visible';return [...document.querySelectorAll('[role=dialog],.popup,.popup-container')].some(v)||[...document.querySelectorAll('[contenteditable=true],textarea')].filter(v).some(e=>(e.innerText||e.value||'').trim());})()")=="true")
                    return BridgeError(id,"vk_dialog_or_draft_present");
                if(VkGroupId670(before)==group&&new Uri(before).AbsolutePath=="/club"+group)
                    return new Dictionary<string,object>{{"id",id},{"ok",true},{"slot_id",key},{"reused",true},{"url",before},{"next","Read slot and verify management permissions."}};
                core.Navigate(dest);
                return new Dictionary<string,object>{{"id",id},{"ok",true},{"slot_id",key},{"navigation_requested",true},{"url",dest},{"next","Read this same slot, verify exact group and management permissions; do not open an ordinary VK tab."}};
            }
            if(key.StartsWith("vk:")&&elementId=="@vk:calendar-close"){
                return await VkCalendarClose671(id,key,core);
            }
            if(key.StartsWith("vk:")&&System.Text.RegularExpressions.Regex.IsMatch(elementId,@"^@vk:clips:[1-9][0-9]{0,15}$")){
                string group=elementId.Substring(10);string before=core.Source;
                if(VkGroupId670(before)!=group||core.Profile.ProfileName!=key.Replace(':','-'))
                    return BridgeError(id,"vk_wrong_group");
                if(await core.ExecuteScriptAsync(@"(()=>{const v=e=>e.getClientRects().length&&getComputedStyle(e).visibility==='visible';return [...document.querySelectorAll('[role=dialog],.popup,.popup-container')].some(v)||[...document.querySelectorAll('[contenteditable=true],textarea')].filter(v).some(e=>(e.innerText||e.value||'').trim());})()")=="true")
                    return BridgeError(id,"vk_dialog_or_draft_present");
                var uri=new Uri(before);string dest=uri.GetLeftPart(UriPartial.Authority)+"/club"+group+"?act=s&id="+group+"#section=short_videos";
                if(!WorkingUrlAllowed(key,dest))return BridgeError(id,"vk_navigation_denied");
                core.Navigate(dest);
                return new Dictionary<string,object>{{"id",id},{"ok",true},{"slot_id",key},{"navigation_requested",true},{"url",dest},{"next","Read current clip section and verify owner group; no content changed."}};
            }
string eid=json.Serialize(elementId);
            // Поиск по стене ВК. Enter разрешён только в указанном поле поиска постов.
            if(key.StartsWith("vk:") && elementId.StartsWith("@enter:")){
                string js634=@"(()=>{
 const id=__ID__, all=[...document.querySelectorAll('input[type=search]')].filter(e=>e.getAttribute('data-neona-mcp-id')===id);
 if(all.length!==1)return 'search_field_missing';
 const e=all[0];
 if(e.placeholder!=='Поиск по постам'||e.disabled||e.readOnly||!e.getClientRects().length||getComputedStyle(e).visibility!=='visible')return 'not_vk_post_search';
 if(!e.value.trim())return 'empty_search';
 e.focus({preventScroll:true});
 if(document.activeElement!==e||!e.isConnected)return 'search_focus_failed';
 const value=e.value;
 e.select();
 if(e._valueTracker?.setValue)e._valueTracker.setValue('');
 e.dispatchEvent(new InputEvent('input',{bubbles:true,inputType:'insertText',data:value}));
 e.setSelectionRange(value.length,value.length);
 return e.isConnected&&document.activeElement===e&&e.value===value?'ready':'search_changed';
})()".Replace("__ID__",json.Serialize(elementId.Substring(7)));
                string state634=json.Deserialize<string>(await core.ExecuteScriptAsync(js634));
                if(state634!="ready")return BridgeError(id,state634??"search_check_failed");
                foreach(string event634 in new[]{"keyDown","keyUp"})
                    await core.CallDevToolsProtocolMethodAsync("Input.dispatchKeyEvent",json.Serialize(new {type=event634,text=event634=="keyDown"?"\r":"",key="Enter",code="Enter",windowsVirtualKeyCode=13,nativeVirtualKeyCode=13}));
                await Task.Delay(750);
                return new Dictionary<string,object>{{"id",id},{"ok",true},{"slot_id",key},{"url",core.Source},{"dispatched","Enter"},{"verify","browser_slot_read"}};
            }
            if(key.StartsWith("vk:")){
                string check622=@"(()=>{
                  const id=__ID__,e=document.querySelector('[data-neona-mcp-id=""'+id+'""]');
                  if(!e)return 'element_missing';
                  const pid=e.getAttribute('data-neona-post622');
                  if(!pid)return '';
                  const owner=e.closest('[data-post-id],article,[data-testid=post],[id^=post]');
                  if(!owner||!(owner.id==='post'+pid||owner.getAttribute('data-post-id')===pid||[...owner.querySelectorAll('a[href]')].some(a=>a.pathname==='/wall'+pid)))return 'post_changed_refresh_posts';
                  const hit=()=>{const r=e.getBoundingClientRect();return e.contains(document.elementFromPoint(r.left+r.width/2,r.top+r.height/2));};
                  if(!hit())e.scrollIntoView({block:'center',inline:'center',behavior:'instant'});
                  return hit()?'':'post_menu_obstructed_check_modal_or_zoom';
                })()".Replace("__ID__",eid);
                var reason622=json.Deserialize<string>(await core.ExecuteScriptAsync(check622));
                if(reason622!="")return BridgeError(id,reason622??"post_check_failed");
            }

            if(key.StartsWith("instagram:")){
 string xy=@"(()=>{const e=[...document.querySelectorAll('[data-neona-mcp-id]')].find(x=>x.getAttribute('data-neona-mcp-id')===__ID__);
 if(!e||!e.closest('[role=dialog]')||!['Готово','Done'].includes((e.innerText||'').trim())||!e.matches('button,[role=button]'))return null;
 const r=e.getBoundingClientRect(),x=r.left+r.width/2,y=r.top+r.height/2;
 return e.contains(document.elementFromPoint(x,y))?[x,y]:[];})()".Replace("__ID__",eid);
 var pt=json.Deserialize<double[]>(await core.ExecuteScriptAsync(xy));
 if(pt!=null){
 if(pt.Length!=2)return BridgeError(id,"button_obstructed");
 var status=new List<int>();
 EventHandler<CoreWebView2WebResourceResponseReceivedEventArgs> observe=(o,a)=>{Uri u;if(a.Request.Method=="POST"&&Uri.TryCreate(a.Request.Uri,UriKind.Absolute,out u)&&ServiceDomain(u.Host,"instagram.com")&&(u.AbsolutePath.Contains("edit")||u.AbsolutePath.Contains("graphql")))status.Add(a.Response.StatusCode);};
 core.WebResourceResponseReceived+=observe;
 try{
 foreach(string t in new[]{"mousePressed","mouseReleased"})await core.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent",json.Serialize(new {type=t,x=pt[0],y=pt[1],button="left",buttons=t=="mousePressed"?1:0,clickCount=1}));
 await Task.Delay(3200);
 return new Dictionary<string,object>{{"id",id},{"ok",true},{"slot_id",key},{"dispatched",true},{"post_status",status},{"hint","Reopen the permalink and compare the published caption."}};
 }finally{core.WebResourceResponseReceived-=observe;}
 }
}
string script="(()=>{const id="+eid+";const e=document.querySelector('[data-neona-mcp-id=\"'+id+'\"]');"+
                "if(!e)return {found:false};const r=e.getBoundingClientRect();if(r.width<1||r.height<1)return {found:false};"+
                "try{if(typeof PointerEvent==='function')e.dispatchEvent(new PointerEvent('pointerdown',{bubbles:true,button:0,buttons:1,pointerType:'mouse',isPrimary:true}));}catch{}"+
                "try{e.dispatchEvent(new MouseEvent('mousedown',{bubbles:true,button:0,buttons:1}));e.dispatchEvent(new MouseEvent('mouseup',{bubbles:true,button:0,buttons:0}));}catch{}"+
                "try{const t=e instanceof SVGElement?(e.closest('button,a,[role=button],[role=link],[tabindex]')||e):e;if(t.matches(':disabled,[aria-disabled=true]'))return {found:false};if(typeof t.click==='function')t.click();else t.dispatchEvent(new MouseEvent('click',{bubbles:true,cancelable:true,composed:true,view:window}));}catch{return {found:false};}return {found:true,dispatched:true,tag:e.tagName.toLowerCase(),text:(e.innerText||'').replace(/\\s+/g,' ').trim().slice(0,120),aria:(e.getAttribute('aria-label')||'').slice(0,120)};})()";
            if(key.StartsWith("vk:")&&await core.ExecuteScriptAsync(VkCalVisible670)=="true"){
                string test670="(()=>{let e=document.querySelector('[data-neona-mcp-id=\"'+"+eid+"+'\"]');return !!e&&/^(Запланировать публикацию|Добавить в очередь)$/i.test((e.innerText||'').replace(/\\s+/g,' ').trim())})()";
                if(await core.ExecuteScriptAsync(test670)=="true")
                    return new Dictionary<string,object>{{"id",id},{"ok",false},{"error","vk_calendar_open_close_first"},{"action_performed",false},{"next","Close the date picker with @vk:calendar-close, read selected date/time, find a fresh schedule button and click once."}};
            }
            Job5 dl=null;
            string probe="(()=>{let e=document.querySelector('[data-neona-mcp-id=\"'+ "+eid+" +'\"]');return !!e&&([e.title,e.getAttribute('aria-label'),e.innerText,e.getAttribute('data-icon')].some(v=>/^(скачать|download)(\\s|$)/i.test((v||'').trim()))||!!e.querySelector('[data-icon*=download]')||e.hasAttribute('download'))})()";
            if(await core.ExecuteScriptAsync(probe)=="true"){
                if(jobs5.Any(x=>x.tab=="slot:"+key&&x.state=="waiting"&&x.until>DateTime.UtcNow))return BridgeError(id,"download_pending");
                dl=new Job5{id=Guid.NewGuid().ToString("N"),tab="slot:"+key,group="slot:"+key};
                jobs5.Add(dl);
                jobs5.RemoveAll(x=>x.tab==dl.tab&&x.transfer==null&&x.until<DateTime.UtcNow.AddHours(-2));
            }
            var job=core.ExecuteScriptAsync(script);
            if(await Task.WhenAny(job,Task.Delay(5000))!=job)return BridgeError(id,"slot_click_timeout");
            Dictionary<string,object> result;
            try{result=json.Deserialize<Dictionary<string,object>>(await job);}catch{return BridgeError(id,"slot_script_failed");}
            object found;if(result==null||!result.TryGetValue("found",out found)||!(found is bool)||(bool)found==false)return BridgeError(id,"element_missing");
            if(dl!=null){
                for(int n=0;n<20&&(dl.state=="waiting"||dl.state=="running");n++)await Task.Delay(100);
                if(key.StartsWith("whatsapp:")&&dl.state=="interrupted"&&dl.error=="UserCanceled"&&dl.name!=null&&new[]{".jpg",".jpeg"}.Contains(Path.GetExtension(dl.name).ToLowerInvariant())){
                    var alt=await BridgeSlotCaptureVisual(id,key,true,true);
                    if(alt.ContainsKey("path"))result["saved_frame"]=alt;
                }
                result["download"]=new{dl.id,dl.state,dl.bytes,dl.error,path=dl.state=="completed"?dl.path:null,check="browser_slot_find @downloads"};
            }
            await Task.Delay(250);
            return new Dictionary<string,object>{{"id",id},{"ok",true},{"service",key.Split(':')[0]},{"profile",key.Split(':')[1]},{"slot_id",key},{"element_id",elementId},{"result",result},{"url",core.Source??""}};
        }
    }

    private async Task<Dictionary<string,object>> IgWrite629(CoreWebView2 core,string key,string id,string elementId,string value){
 string original=core.Source;
 string script=@"(()=>{
 const id=__ID__,text=__TEXT__;
 const overlay='[role=dialog],[aria-modal=true],.popup,.popup-container,.media-editor,.send-file-popup,.chat-input-attached-media';
                const editable=e=>!!e&&!e.matches('input[type=password],input[type=hidden]')&&
                    !e.disabled&&!e.readOnly&&e.getAttribute('aria-readonly')!=='true'&&
                    (e.isContentEditable||e.matches('input,textarea,[role=textbox]'));
                const shown=e=>{if(!e)return false;const r=e.getBoundingClientRect();if(r.width<1||r.height<1)return false;
                    for(let p=e;p&&p!==document;p=p.parentElement){
                        const s=getComputedStyle(p);if(p.hidden||s.display==='none'||s.visibility==='hidden')return false;
                    }return true;};
                let e=null,mode='element_id';
                if(id==='active'||id==='active_editable'){
                    if(editable(document.activeElement)&&shown(document.activeElement)){
                        e=document.activeElement;mode='active';
                    }else{
                        const candidates=[...new Set([...document.querySelectorAll(overlay)].filter(shown)
                            .flatMap(p=>[...p.querySelectorAll('input,textarea,[contenteditable],[role=textbox]')]))]
                            .filter(x=>editable(x)&&shown(x));
                        if(candidates.length===1){e=candidates[0];mode='unique_modal';}
                    }
                }else{e=[...document.querySelectorAll('[data-neona-mcp-id]')]
                    .find(x=>x.getAttribute('data-neona-mcp-id')===id)||null;}
                
 if(!editable(e)||!shown(e))return null;
 e.focus({preventScroll:true});
 if(document.activeElement!==e)return null;
 const plain=e.matches('textarea,input'),read=()=>plain?e.value:e.innerText;
 const old=read();
 window.__ig629={e,read};
 if(old===text)return {same:true};
 if(plain){e.setSelectionRange(0,old.length);if(e.selectionEnd!==old.length)return null;}
 else{
 if(!e.isContentEditable)return null;
 const sel=getSelection(),r=document.createRange();r.selectNodeContents(e);
 let i=0,j=0;
 while(i<old.length&&i<text.length&&old[i]===text[i])i++;
 while(j<old.length-i&&j<text.length-i&&old[old.length-j-1]===text[text.length-j-1])j++;
 const cut=old.slice(i,old.length-j),ins=text.slice(i,text.length-j);
 if(cut&&ins&&!ins.includes('\n')&&!cut.includes('\n')&&old.indexOf(cut)===old.lastIndexOf(cut)&&!/[\uD800-\uDFFF]/.test(cut+ins)){
 const w=document.createTreeWalker(e,NodeFilter.SHOW_TEXT);let n;
 while(n=w.nextNode()){const at=n.data.indexOf(cut);if(at<0)continue;
 r.setStart(n,at);r.setEnd(n,at+cut.length);window.__ig629.cut=cut;window.__ig629.ins=ins;break;}
 }
 sel.removeAllRanges();sel.addRange(r);
 }
 return {same:false};
})()".Replace("__ID__",json.Serialize(elementId)).Replace("__TEXT__",json.Serialize(value));
 string state=await core.ExecuteScriptAsync(script);
 if(state=="null"||state==null)return BridgeError(id,"editor_not_ready");
 try{
 if(state.Contains("false")){
 await Task.Delay(150);
 if(original!=core.Source||await core.ExecuteScriptAsync(@"(()=>{const s=window.__ig629;if(!s||s.e!==document.activeElement)return false;const e=s.e;
 if(e.matches('input,textarea'))return e.selectionStart===0&&e.selectionEnd===e.value.length;
 const r=document.createRange();r.selectNodeContents(e);const sel=getSelection();
 return sel.rangeCount===1&&e.contains(sel.anchorNode)&&e.contains(sel.focusNode)&&sel.getRangeAt(0).toString()===(s.cut||r.toString());})()")!="true")return BridgeError(id,"editor_selection_lost");
 var fragment=json.Deserialize<string>(await core.ExecuteScriptAsync("window.__ig629.ins||null"));
 if(fragment!=null){
 foreach(char ch in fragment){
 if(await core.ExecuteScriptAsync("window.__ig629.e===document.activeElement")!="true")return BridgeError(id,"focus_lost");
 await core.CallDevToolsProtocolMethodAsync("Input.dispatchKeyEvent",json.Serialize(new {type="keyDown",text=ch.ToString(),key=ch.ToString()}));
 await core.CallDevToolsProtocolMethodAsync("Input.dispatchKeyEvent",json.Serialize(new {type="keyUp",key=ch.ToString()}));
 await Task.Delay(45);
 }
 }else if(value.Length>0)await core.CallDevToolsProtocolMethodAsync("Input.insertText",json.Serialize(new {text=value}));
 else{
 foreach(string t in new[]{"rawKeyDown","keyUp"})await core.CallDevToolsProtocolMethodAsync("Input.dispatchKeyEvent",json.Serialize(new {type=t,key="Backspace",code="Backspace",windowsVirtualKeyCode=8}));
 }
 }
 for(int i=0;i<2;i++){
 await Task.Delay(350);
 if(core.Source!=original||await core.ExecuteScriptAsync("(()=>{const s=window.__ig629;return !!s&&s.e.isConnected&&s.read()==="+json.Serialize(value)+"})()")!="true")return BridgeError(id,"text_not_applied");
 }
 return new Dictionary<string,object>{{"id",id},{"ok",true},{"slot_id",key},{"matched",true},{"method","chromium_replace"},{"length",value.Length},{"hint","Editor verified only. After saving reopen the post and compare the caption."}};
 }finally{if(core.Source==original)await core.ExecuteScriptAsync("delete window.__ig629");}
}
private async Task<Dictionary<string,object>> BridgeSlotType(string id,string key,string elementId,string value)
    {
        if(value==null||value.Length>4000||elementId==null||elementId.Length>100)
            return BridgeError(id,"invalid_input");
        WebView2 view;CoreWebView2 core;
        if(!await BridgeEnsureSlotReady(key)||!BridgeSlotReady(key,out view,out core))
            return BridgeError(id,"slot_not_open");
        string original=core.Source;
        bool temporary=selected!=key||frames[key].Visibility!=Visibility.Visible;
        using(var surface=new BridgeSlotSurface(frames[key],temporary))
        {
            if(temporary)await Task.Delay(180);
            if(key.StartsWith("instagram:"))return await IgWrite629(core,key,id,elementId,value);
string script=@"(()=>{
                const id=__ID__,value=__TEXT__;
                const overlaySelector='[role=dialog],.modal,[class*=modalContainer],[aria-modal=true],.popup,.popup-container,.media-editor,.send-file-popup,.chat-input-attached-media';
                const editable=e=>!!e&&!e.matches('input[type=password],input[type=hidden]')&&
                    !e.disabled&&!e.readOnly&&e.getAttribute('aria-readonly')!=='true'&&
                    (e.isContentEditable||e.matches('input,textarea,[role=textbox]'));
                const visible=e=>{if(!e)return false;const r=e.getBoundingClientRect();if(r.width<1||r.height<1)return false;
                    for(let p=e;p&&p!==document;p=p.parentElement){if(p.hasAttribute('hidden')||p.getAttribute('aria-hidden')==='true')return false;const z=getComputedStyle(p);if(z.display==='none'||z.visibility==='hidden')return false;}return true;};
                let e=null,selection='element_id';
                if(id==='active'||id==='active_editable'||id===''){
                    const active=document.activeElement;
                    if(editable(active)&&visible(active)){e=active;selection='active';}
                    else{
                        const candidates=[...new Set([...document.querySelectorAll(overlaySelector)]
                            .filter(visible).flatMap(x=>[...x.querySelectorAll('input,textarea,[contenteditable],[role=textbox]')]))]
                            .filter(x=>editable(x)&&visible(x));
                        if(candidates.length===1){e=candidates[0];selection='unique_modal_editor';}
                    }
                }else{
                    e=[...document.querySelectorAll('[data-neona-mcp-id]')]
                        .find(x=>x.getAttribute('data-neona-mcp-id')===id)||null;
                }
                if(!editable(e)||!visible(e))return {found:false,reason:'editable_element_not_found'};
                const tag=e.tagName.toLowerCase();
                try{e.focus({preventScroll:true});}catch{try{e.focus();}catch{}}
                const beforeType=value.length?'insertReplacementText':'deleteContentBackward';
                try{e.dispatchEvent(new InputEvent('beforeinput',{bubbles:true,cancelable:true,composed:true,inputType:beforeType,data:value||null}));}catch{}
                if(tag==='input'||tag==='textarea'){
                    const proto=tag==='input'?HTMLInputElement.prototype:HTMLTextAreaElement.prototype;
                    const setter=Object.getOwnPropertyDescriptor(proto,'value')?.set;
                    if(setter)setter.call(e,value);else e.value=value;
                    try{e.dispatchEvent(new InputEvent('input',{bubbles:true,composed:true,inputType:beforeType,data:value||null}));}
                    catch{e.dispatchEvent(new Event('input',{bubbles:true}));}
                    e.dispatchEvent(new Event('change',{bubbles:true}));
                }else{
                    const sel=getSelection(),range=document.createRange();
                    range.selectNodeContents(e);sel.removeAllRanges();sel.addRange(range);
                    let inserted=false;
                    try{inserted=document.execCommand('insertText',false,value);}catch{}
                    if(!value&&(e.textContent||'').trim()){
                        try{const r=document.createRange();r.selectNodeContents(e);sel.removeAllRanges();sel.addRange(r);document.execCommand('delete',false,null);}catch{}
                    }
                    if(!inserted&&(e.textContent||'').trim()!==value.trim())e.textContent=value;
                    try{e.dispatchEvent(new InputEvent('input',{bubbles:true,composed:true,inputType:beforeType,data:value||null}));}
                    catch{e.dispatchEvent(new Event('input',{bubbles:true}));}
                }
                const actual=(tag==='input'||tag==='textarea')?e.value:(e.innerText||e.textContent||'');
                return {found:true,kind:tag,selection,editable:true,requested_length:value.length,
                    actual_text:actual.slice(0,4500),actual_length:actual.length,matched:actual.trim()===value.trim(),
                    modal:!!e.closest(overlaySelector)};
            })()".Replace("__ID__",json.Serialize(elementId)).Replace("__TEXT__",json.Serialize(value));
            var job=core.ExecuteScriptAsync(script);
            if(await Task.WhenAny(job,Task.Delay(6000))!=job)return BridgeError(id,"slot_type_timeout");
            Dictionary<string,object> result;
            try{result=json.Deserialize<Dictionary<string,object>>(await job);}catch{return BridgeError(id,"slot_script_failed");}
            if(result==null||core.Source!=original)return BridgeError(id,"slot_changed_during_type");
            object found,matched;
            if(!result.TryGetValue("found",out found)||!(found is bool)||!(bool)found)
                return BridgeError(id,"element_not_editable");
            if(!result.TryGetValue("matched",out matched)||!(matched is bool)||!(bool)matched)
                return new Dictionary<string,object>{{"id",id},{"ok",false},{"error","text_not_applied"},{"slot_id",key},{"result",result}};
            return new Dictionary<string,object>{{"id",id},{"ok",true},{"service",key.Split(':')[0]},
                {"profile",key.Split(':')[1]},{"slot_id",key},{"element_id",elementId},
                {"typed_length",value.Length},{"result",result}};
        }
    }

    // ─────────────── MCP: загрузка файлов в слот связи (без OS file picker) ───────────────
    private async Task<bool> BridgeDevToolsClick(CoreWebView2 core,string rectExpression)
    {
        try{
            var raw=await core.ExecuteScriptAsync(rectExpression);
            var pos=json.Deserialize<Dictionary<string,object>>(raw);
            if(pos==null||!pos.ContainsKey("x")||!pos.ContainsKey("y"))return false;
            var x=Convert.ToDouble(pos["x"],System.Globalization.CultureInfo.InvariantCulture);
            var y=Convert.ToDouble(pos["y"],System.Globalization.CultureInfo.InvariantCulture);
            if(x<0||y<0||x>5000||y>5000)return false;
            foreach(string kind in new[]{"mouseMoved","mousePressed","mouseReleased"}){
                await core.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent",
                    json.Serialize(new Dictionary<string,object>{
                        {"type",kind},{"x",x},{"y",y},{"button",kind=="mouseMoved"?"none":"left"},
                        {"buttons",kind=="mousePressed"?1:0},{"clickCount",kind=="mouseMoved"?0:1}
                    }));
            }
            return true;
        }catch{return false;}
    }

    // Both local path-only CDP upload routes share the same bounded size policy.
    private static string SlotUploadSizeError691(long length,long already){
        return OrdinaryUploadSizeError683(length,already);
    }

    private async Task<Dictionary<string,object>> BridgeSlotFileUpload(
        string id,string key,object rawPaths,bool inspectOnly)
    {
        WebView2 view;CoreWebView2 core;
        if(!await BridgeEnsureSlotReady(key)||!BridgeSlotReady(key,out view,out core))
            return BridgeError(id,"slot_not_open");
        var paths=new List<string>();
        var items=rawPaths as System.Collections.IEnumerable;
        if(items==null||rawPaths is string)return BridgeError(id,"invalid_file_paths");
        var seq=items.Cast<object>().ToArray();
        if((seq.Length<1&&!inspectOnly)||seq.Length>8)return BridgeError(id,"invalid_file_paths");
        long total=0;
        foreach(object p in seq){
            string path=p as string;
            if(String.IsNullOrWhiteSpace(path)||path.Length>1024||!Path.IsPathRooted(path)||
               path.StartsWith(@"\\")||path.StartsWith(@"//"))
                return BridgeError(id,"invalid_file_path");
            string full;
            try{
                full=Path.GetFullPath(path);
                if(!File.Exists(full))return BridgeError(id,"file_missing");
                var info=new FileInfo(full);
                string sizeError=SlotUploadSizeError691(info.Length,total);
                if(sizeError.Length!=0)return BridgeError(id,sizeError);
                if((info.Attributes&FileAttributes.ReparsePoint)!=0)return BridgeError(id,"file_link_denied");
                total+=info.Length;
            }catch{return BridgeError(id,"file_unreadable");}
            paths.Add(full);
        }
        if(key.StartsWith("telegram:")&&!inspectOnly&&await core.ExecuteScriptAsync("!!(window.__neonaArticle36?.ed?.isConnected && window.__neonaArticle36.ed.matches('.chat-input-editor-expanded,[data-neona-article]') && window.__neonaArticle36.channel.startsWith(location.href+'|'))")=="true"){
              if(paths.Count!=1)return BridgeError(id,"article_one_image_required");
              var bytes=new byte[12];using(var f=File.OpenRead(paths[0]))f.Read(bytes,0,12);
              if(!(bytes[0]==255&&bytes[1]==216&&bytes[2]==255)&&!(bytes[0]==137&&bytes[1]==80&&bytes[2]==78&&bytes[3]==71)&&!(bytes[0]==82&&bytes[8]==87&&bytes[9]==69&&bytes[10]==66&&bytes[11]==80))return BridgeError(id,"article_image_required");
              return await Article36(id,key,core,"upload",paths[0]);
          }
          if(key.StartsWith("telegram:")&&!inspectOnly&&paths.Count==1&&new[]{".png",".jpg",".jpeg",".webp"}.Contains(Path.GetExtension(paths[0]).ToLowerInvariant())){
              var bytes=new byte[12];using(var f=File.OpenRead(paths[0]))f.Read(bytes,0,12);
              if(!(bytes[0]==255&&bytes[1]==216&&bytes[2]==255)&&!(bytes[0]==137&&bytes[1]==80&&bytes[2]==78&&bytes[3]==71)&&!(bytes[0]==82&&bytes[8]==87&&bytes[9]==69&&bytes[10]==66&&bytes[11]==80))return BridgeError(id,"telegram_image_required");
              return await Article36(id,key,core,"upload",paths[0],normal:true);
          }
          string initialUrl=core.Source;
        bool hidden=selected!=key||frames[key].Visibility!=Visibility.Visible;
        using(var surface=new BridgeSlotSurface(frames[key],hidden)){
            if(hidden)await Task.Delay(180);
            string listJs="(()=>{const a=[...document.querySelectorAll('input[type=file]')];"+
               "return {url:location.href,inputs:a.slice(0,20).map((e,i)=>({index:i,accept:e.accept||'',multiple:e.multiple,disabled:e.disabled,name:(e.name||'').slice(0,100),classes:(e.className||'').toString().slice(0,150),outer:e.outerHTML.slice(0,450),parents:[e.parentElement,e.parentElement?.parentElement,e.parentElement?.parentElement?.parentElement].filter(Boolean).map(p=>({tag:p.tagName,cls:(p.className||'').toString().slice(0,140),outer:p.outerHTML.slice(0,650)}))})),"+
               "controls:[...document.querySelectorAll('button,[role=button]')].map(e=>({aria:(e.getAttribute('aria-label')||'').slice(0,60),title:(e.getAttribute('title')||'').slice(0,60),text:(e.innerText||'').trim().slice(0,60),className:(e.className||'').toString().slice(0,80)})).filter(x=>/attach|file|photo|clip|прикреп|фото|файл/i.test([x.aria,x.title,x.text,x.className].join(' '))).slice(0,20)}})()";
            Dictionary<string,object> inventory=null;
            try{inventory=json.Deserialize<Dictionary<string,object>>(await core.ExecuteScriptAsync(listJs));}
            catch{return BridgeError(id,"upload_inspection_failed");}
            if(inspectOnly){
                return new Dictionary<string,object>{{"id",id},{"ok",true},{"slot_id",key},
                    {"service",key.Split(':')[0]},{"profile",key.Split(':')[1]},
                    {"inspection",inventory},{"file_names",paths.Select(Path.GetFileName).ToArray()},
                    {"attached",false}};
            }
            if(inventory==null||core.Source!=initialUrl)return BridgeError(id,"slot_changed_before_upload");
            // Prefer a file input whose accept field matches the actual file type.
            string ext=Path.GetExtension(paths[0]).ToLowerInvariant();
            bool media=new[]{".png",".jpg",".jpeg",".webp",".gif",".bmp",".mp4",".mov",".webm"}.Contains(ext);
            if(key.StartsWith("vk:") && await core.ExecuteScriptAsync(@"[...document.querySelectorAll('button[aria-label]')].some(e=>e.getClientRects().length&&/^(Удалить: Вложение|Remove: Attachment) /i.test(e.ariaLabel))")!="false")return BridgeError(id,"vk_existing_attachments_check_before_retry");
            bool wa70=key.StartsWith("whatsapp:")&&media;
            bool max70=key.StartsWith("max:");
            string markerId="neona-file-"+Guid.NewGuid().ToString("N");
            string pickJs="(()=>{const a=[...document.querySelectorAll('input[type=file]')];const media="+(media?"true":"false")+";"+
               "const rate=e=>{const s=(e.accept||'').toLowerCase();return media?(/image|video|\\.png|\\.jpg|\\.jpeg/.test(s)?10:s?1:5):(!s?10:/\\*\\/\\*/.test(s)?9:1);};"+
               "a.sort((x,y)=>rate(y)-rate(x));const n=a.find(x=>!x.disabled&&(media?x.multiple:true)&&("+paths.Count+"===1||x.multiple))||a.find(x=>!x.disabled&&("+paths.Count+"===1||x.multiple));"+
               "if(!n&&"+(wa70?"true":"false")+")return {found:true,menu:true};if(!n)return {found:false,inputs:a.length};n.setAttribute('data-neona-upload-node',"+json.Serialize(markerId)+");window.__neonaMcpUploadInput=n;"+
               "return {found:true,accept:n.accept||'',multiple:n.multiple,inputs:a.length};})()";
            string originalPick654=pickJs;if(key.StartsWith("vk:")&&media){
  string kind=paths[0].EndsWith(".mp4",StringComparison.OrdinalIgnoreCase)?"video":"image";
  pickJs="(()=>{const ds=[...document.querySelectorAll('[role=dialog]')].filter(d=>d.getClientRects().length&&d.querySelector('[contenteditable=true],textarea')&&d.innerText.includes('Далее'));if(!ds.length)return null;if(ds.length!==1)return {found:false};const kind='"+kind+"';const a=[...ds[0].querySelectorAll('input[type=file]:not(:disabled)')].filter(e=>!e.accept||e.accept.includes(kind)||e.accept.includes('*/*')||(kind==='image'&&/png|jpe?g/i.test(e.accept))||(kind==='video'&&/mp4/i.test(e.accept)));const score=e=>(e.accept.includes(kind)?10:0)+(e.closest('label')?.innerText.includes('Загрузить')?3:0)+(e.multiple?1:0);a.sort((x,y)=>score(y)-score(x));let n=a.find(e=>e.multiple||"+paths.Count+"===1);if(!n)return {found:false};n.setAttribute('data-neona-upload-node',"+json.Serialize(markerId)+");window.__neonaMcpUploadInput=n;return {found:true,accept:n.accept,multiple:n.multiple,inputs:a.length}})()";
  if(await core.ExecuteScriptAsync("!![...document.querySelectorAll('[role=dialog]')].find(d=>d.getClientRects().length&&d.querySelector('[contenteditable=true],textarea')&&d.innerText.includes('Далее'))")!="true")pickJs=originalPick654;
}
Dictionary<string,object> pick=null;
            try{pick=json.Deserialize<Dictionary<string,object>>(await core.ExecuteScriptAsync(pickJs));}
            catch{return BridgeError(id,"upload_input_selection_failed");}
            if(pick==null||!pick.ContainsKey("found")||!(pick["found"] is bool)||(bool)pick["found"]==false)
               return new Dictionary<string,object>{{"id",id},{"ok",false},{"error","file_input_missing"},
                   {"slot_id",key},{"inspection",inventory}};
            if(core.Source!=initialUrl)return BridgeError(id,"slot_changed_before_upload");
            // CDP manipulates Chromium's real FileList and triggers the site's input/change
            // handling without requesting an OS-native picker.
            string expression="document.querySelector('input[data-neona-upload-node=\""+markerId+"\"]')";
            string runtimeResult;
            try{runtimeResult=await core.CallDevToolsProtocolMethodAsync("Runtime.evaluate",
                 json.Serialize(new Dictionary<string,object>{{"expression",expression},
                     {"returnByValue",false},{"objectGroup","neona-slot-upload"}}));}
            catch{return BridgeError(id,"devtools_runtime_failed");}
            Dictionary<string,object> eval=null;
            try{eval=json.Deserialize<Dictionary<string,object>>(runtimeResult);}catch{}
            var remote=eval!=null&&eval.ContainsKey("result")?eval["result"] as Dictionary<string,object>:null;
            string objectId=remote!=null&&remote.ContainsKey("objectId")?Convert.ToString(remote["objectId"]):null;
            if(!wa70&&String.IsNullOrWhiteSpace(objectId))return BridgeError(id,"file_input_not_resolved");
            bool injected=false,chooserIntercepted=false,attachClicked=false,mediaClicked=false,modernChooser=false;
            object chooserDiagnostics=null;
            string chooserError="";
            var receiver=core.GetDevToolsProtocolEventReceiver("Page.fileChooserOpened");
            var signal=new TaskCompletionSource<Dictionary<string,object>>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            EventHandler<CoreWebView2DevToolsProtocolEventReceivedEventArgs> handler=(sender,eventArgs)=>{
                try{
                    var data=json.Deserialize<Dictionary<string,object>>(eventArgs.ParameterObjectAsJson);
                    if(data!=null)signal.TrySetResult(data);
                }catch{}
            };
            receiver.DevToolsProtocolEventReceived+=handler;
            try{
                try{await core.CallDevToolsProtocolMethodAsync("Page.enable","{}");}catch{}
                try{
                    await core.CallDevToolsProtocolMethodAsync("Page.setInterceptFileChooserDialog",
                        "{\"enabled\":true,\"mode\":\"handle\"}");
                    modernChooser=true;
                }catch{
                    await core.CallDevToolsProtocolMethodAsync("Page.setInterceptFileChooserDialog","{\"enabled\":true}");
                }
                if(wa70||max70){
                    // Открываем системный выбор только при включённом перехвате WebView.
                    string locate=@"(()=>{const e=[...document.querySelectorAll('button,[role=button],[role=menuitem],li')].find(x=>x.getClientRects().length&&/^(?:PATTERN)$/i.test((x.getAttribute('aria-label')||x.title||x.innerText||'').trim()));if(!e)return null;const r=e.getBoundingClientRect();return {x:r.x+r.width/2,y:r.y+r.height/2}})()";
                    string item=locate.Replace("PATTERN",wa70?"Фото и видео|Photos and videos|Photos & videos":"Фото и видео|Фото или видео|Фото, видео|Фото и видеофайлы|Photos and videos|Файл");
                    mediaClicked=await BridgeDevToolsClick(core,item);
                    if(!mediaClicked){
                        attachClicked=await BridgeDevToolsClick(core,locate.Replace("PATTERN",wa70?"Прикрепить|Attach":"Загрузить файл|Прикрепить файл|Attach"));
                        await Task.Delay(420);
                        if(!signal.Task.IsCompleted)mediaClicked=await BridgeDevToolsClick(core,item);
                    }
                }else if(key.StartsWith("telegram:",StringComparison.Ordinal)){
                    var attachRect="(()=>{const e=document.querySelector('[aria-label=\"Attach\"]');"+
                        "if(!e)return null;const r=e.getBoundingClientRect();return {x:r.x+r.width/2,y:r.y+r.height/2};})()";
                    attachClicked=await BridgeDevToolsClick(core,attachRect);
                    await Task.Delay(250);
                    string probe="(()=>{const sel='[role=menuitem],.btn-menu-item,[class*=menu-item]';"+
                        "const a=[...document.querySelectorAll(sel)].filter(e=>{const r=e.getBoundingClientRect();const s=getComputedStyle(e);return r.width>4&&r.height>4&&s.visibility!=='hidden'&&s.display!=='none'});"+
                        "return {items:a.slice(0,40).map(e=>({text:(e.innerText||'').trim().slice(0,90),aria:(e.getAttribute('aria-label')||'').slice(0,60),classes:(e.className||'').toString().slice(0,90)})),"+
                        "attachExpanded:document.querySelector('[aria-label=\"Attach\"]')?.getAttribute('aria-expanded'),bodyTail:(document.body?.innerText||'').slice(-400)};})()";
                    try{chooserDiagnostics=json.Deserialize<Dictionary<string,object>>(await core.ExecuteScriptAsync(probe));}catch{}
                    string menuRect="(()=>{const a=[...document.querySelectorAll('[role=menuitem],.btn-menu-item,[class*=menu-item]')].filter(e=>{const r=e.getBoundingClientRect();return r.width>4&&r.height>4});"+
                        "const re=/photo|video|image|фото|видео|изображ|document|file|файл|документ/i;"+
                        "const hit=a.find(e=>re.test((e.innerText||'').trim()+' '+(e.getAttribute('aria-label')||'')));"+
                        "if(!hit)return null;const r=hit.getBoundingClientRect();return {x:r.x+r.width/2,y:r.y+r.height/2};})()";
                    mediaClicked=await BridgeDevToolsClick(core,menuRect);
                    await Task.Delay(200);
                    try{
                        var endProbe=await core.ExecuteScriptAsync("(()=>({attachExpanded:document.querySelector('[aria-label=\\\"Attach\\\"]')?.getAttribute('aria-expanded'),tail:(document.body?.innerText||'').slice(-360),files:[...document.querySelectorAll('input[type=file]')].map(e=>({multiple:e.multiple,files:e.files.length}))}))()");
                        var obj=chooserDiagnostics as Dictionary<string,object>;
                        if(obj!=null)obj["after_media_click"]=json.Deserialize<object>(endProbe);
                    }catch{}
                    if(!mediaClicked){
                        // No site-specific menu item: try a real user-gesture click
                        // on the input. FileChooser interception remains enabled.
                        var trigger="(()=>{const e=window.__neonaMcpUploadInput;"+
                           "if(!e)return {found:false};e.click();return {found:true};})()";
                        await core.CallDevToolsProtocolMethodAsync("Runtime.evaluate",
                            json.Serialize(new Dictionary<string,object>{
                                {"expression",trigger},{"userGesture",true},{"returnByValue",true}}));
                    }
                }else{
                    var trigger="(()=>{const e=window.__neonaMcpUploadInput;"+
                        "if(!e)return {found:false};e.click();return {found:true};})()";
                    await core.CallDevToolsProtocolMethodAsync("Runtime.evaluate",
                        json.Serialize(new Dictionary<string,object>{
                            {"expression",trigger},{"userGesture",true},{"returnByValue",true}}));
                }
                if(await Task.WhenAny(signal.Task,Task.Delay(3000))==signal.Task){
                    var chooser=await signal.Task;
                    object rawBackend;
                    object rawRequest;
                    if(chooser.TryGetValue("requestId",out rawRequest)&&rawRequest is string){
                        await core.CallDevToolsProtocolMethodAsync("Page.handleFileChooser",
                            json.Serialize(new Dictionary<string,object>{{"requestId",rawRequest},
                                {"action","accept"},{"paths",paths.ToArray()}}));
                        chooserIntercepted=true;injected=true;
                    }else if(chooser.TryGetValue("backendNodeId",out rawBackend) && rawBackend!=null){
                        int backend=Convert.ToInt32(rawBackend,System.Globalization.CultureInfo.InvariantCulture);
                        await core.CallDevToolsProtocolMethodAsync("DOM.setFileInputFiles",
                            json.Serialize(new Dictionary<string,object>{{"files",paths.ToArray()},{"backendNodeId",backend}}));
                        chooserIntercepted=true;injected=true;
                    }else{chooserError="file_chooser_has_no_request_or_backend_node";}
                }else{chooserError="file_chooser_not_opened";}
            }catch(Exception ex){chooserError="cdp_chooser_failed:"+ex.GetType().Name;}
            finally{
                try{await core.CallDevToolsProtocolMethodAsync("Page.setInterceptFileChooserDialog",
                    "{\"enabled\":false}");}catch{}
                receiver.DevToolsProtocolEventReceived-=handler;
            }
            if(!injected&&(wa70||max70||key.StartsWith("telegram:",StringComparison.Ordinal))){
                return new Dictionary<string,object>{{"id",id},{"ok",false},{"error",chooserError},
                    {"slot_id",key},{"attach_clicked",attachClicked},{"media_clicked",mediaClicked},{"modern_chooser",modernChooser},
                    {"menu_probe",chooserDiagnostics},{"file_names",paths.Select(Path.GetFileName).ToArray()},
                    {"message_sent",false}};
            }
            if(!injected){
                try{
                    await core.CallDevToolsProtocolMethodAsync("DOM.setFileInputFiles",
                        json.Serialize(new Dictionary<string,object>{{"files",paths.ToArray()},{"objectId",objectId}}));
                    injected=true;
                }catch{return BridgeError(id,"devtools_file_input_failed");}
            }
            try{await core.CallDevToolsProtocolMethodAsync("Runtime.releaseObjectGroup",
                json.Serialize(new Dictionary<string,object>{{"objectGroup","neona-slot-upload"}}));}catch{}
            if(!injected)return BridgeError(id,"file_not_selected");
            // CDP fills FileList, but some Telegram K attach controls do not
            // process the selection until the real DOM change event fires.
            // Keep a reference to the original input across Telegram rerenders.
            Dictionary<string,object> eventResult=null;
            string eventJs="(()=>{const e=window.__neonaMcpUploadInput;if(!e)return {found:false};"+
                "const names=[...(e.files||[])].map(f=>f.name);if(names.length){e.dispatchEvent(new Event('input',{bubbles:true}));e.dispatchEvent(new Event('change',{bubbles:true}));}"+
                "const connected=e.isConnected;delete window.__neonaMcpUploadInput;return {found:true,names,event_dispatched:!!names.length,connected};})()";
            if(!wa70&&!max70&&!key.StartsWith("vk:"))try{eventResult=json.Deserialize<Dictionary<string,object>>(await core.ExecuteScriptAsync(eventJs));}
            catch{}
            await Task.Delay(1600);
            bool ready670=BridgeSlotReady(key,out view,out core);
            if(!ready670||core.Source!=initialUrl) {
                if(ready670&&key.StartsWith("vk:")&&paths.Count==1&&ext==".mp4"&&ExpectedVkClipUpload670(initialUrl,core.Source)) {
                    string clipUrl=core.Source;
                    string check670=@"(()=>({text:(document.body?.innerText||'').slice(-6500),url:location.href}))()";
                    Dictionary<string,object> state670=null;
                    try{var j=core.ExecuteScriptAsync(check670);if(await Task.WhenAny(j,Task.Delay(3000))==j)state670=json.Deserialize<Dictionary<string,object>>(await j);}catch{}
                    string body670=state670!=null&&state670.ContainsKey("text")?Convert.ToString(state670["text"]):"";
                    var clipMatch=System.Text.RegularExpressions.Regex.Match(body670,@"https://(?:www\.)?vk\.(?:ru|com)/clip-"+VkGroupId670(initialUrl)+@"_[0-9]+");
                    bool fileSeen=body670.Contains(Path.GetFileName(paths[0]));
                    return new Dictionary<string,object>{{"id",id},{"ok",true},{"slot_id",key},{"cdp_selected",true},{"navigation_expected",true},{"state",fileSeen?"clip_upload_page":"clip_upload_pending"},{"file_names",paths.Select(Path.GetFileName).ToArray()},{"file_seen",fileSeen},{"clip_url",clipMatch.Success?clipMatch.Value:null},{"prepared",false},{"message_sent",false},{"retry_safe",false},{"next","Expected VK clip upload navigation. Read this slot until the exact file and 'Клип загружен и обработан' are visible; do not attach again."}};
                }
                return new Dictionary<string,object>{{"id",id},{"ok",false},{"error","slot_changed_after_upload"},{"cdp_selected",true},{"retry_safe",false},{"file_names",paths.Select(Path.GetFileName).ToArray()},{"message_sent",false},{"next","Selection was dispatched; inspect destination before any retry."}};
            }
            string verifyJs="(()=>{const a=[...document.querySelectorAll('input[type=file]')];"+
                "const own=a.find(x=>x.getAttribute('data-neona-upload-node')==="+json.Serialize(markerId)+");"+
                "const names=own?[...own.files].map(f=>f.name):[];"+
                "const v=e=>{const s=getComputedStyle(e),r=e.getBoundingClientRect();return s.display!=='none'&&s.visibility!=='hidden'&&r.width>1&&r.height>1};"+
                "const overlays=[...document.querySelectorAll('[role=dialog],.popup,.popup-container,.media-editor,.send-file-popup,.chat-input-attached-media,.document-preview')].filter(v).slice(0,8).map(e=>({classes:(e.className||'').toString().slice(0,110),text:(e.innerText||'').replace(/\\s+/g,' ').slice(0,550),images:e.querySelectorAll('img,video').length,buttons:[...e.querySelectorAll('button,[role=button]')].slice(0,12).map(b=>({aria:(b.getAttribute('aria-label')||'').slice(0,70),text:(b.innerText||'').trim().slice(0,70)}))}));"+
                "const candidates=[...document.querySelectorAll('[class*=popup],[class*=attach],[class*=media],[class*=preview]')].filter(v).slice(-20).map(e=>({cls:(e.className||'').toString().slice(0,100),text:(e.innerText||'').replace(/\\s+/g,' ').slice(-300),images:e.querySelectorAll('img,video').length}));"+
                "return {url:location.href,input_file_names:names,input_count:own?own.files.length:0,overlays,candidates,tail:(document.body?.innerText||'').slice(-1500),dialogs:document.querySelectorAll('[role=dialog]').length};})()";
            Dictionary<string,object> preview=null;
            try{preview=json.Deserialize<Dictionary<string,object>>(await core.ExecuteScriptAsync(verifyJs));}
            catch{return BridgeError(id,"upload_preview_inspection_failed");}
            if(preview==null)return BridgeError(id,"upload_preview_unavailable");
            // Do not mistake successful CDP selection for a confirmed Telegram preview.
            var overlays=preview.ContainsKey("overlays")?preview["overlays"] as System.Collections.IEnumerable:null;
            bool prepared=overlays!=null&&overlays.Cast<object>().Any();
            // Сверяем превью в открытом редакторе. Успешный выбор файлов не равен отправке.
            string proof70=@"(files=>{
              const visible=e=>e.getClientRects().length&&getComputedStyle(e).visibility==='visible';
              const labels=[...document.querySelectorAll('[aria-label],button')].filter(visible).map(e=>(e.getAttribute('aria-label')||e.innerText||'').trim());
              const count=files.length;
              if(/(^|\.)vk\.(ru|com)$/.test(location.hostname)){
                const a=labels.filter(l=>/^(Удалить: Вложение|Remove: Attachment) \d+$/i.test(l));
                return a.length===count&&new Set(a).size===count&&[...document.querySelectorAll('button')].some(e=>visible(e)&&!e.disabled&&e.ariaDisabled!=='true'&&/^(Отправить сообщение|Send message)$/i.test(e.ariaLabel));
              }
              if(location.hostname==='web.whatsapp.com')return labels.some(l=>/^(Отправить выбранные объекты|Send selected items)/i.test(l)&&l.endsWith('('+count+')'))&&labels.some(l=>/подпись|caption/i.test(l));
              if(location.hostname==='web.max.ru')return labels.includes('Вложения сообщения')&&files.every(f=>labels.includes(f))&&labels.includes('Отправить сообщение');
              if(location.hostname==='web.telegram.org')return [...document.querySelectorAll('[role=dialog],.popup')].some(e=>visible(e)&&/send|отправ/i.test(e.innerText)&&e.querySelector('[aria-label=Send],[aria-label=Отправить],button.btn-primary'));
              return false
            })("+json.Serialize(paths.Select(Path.GetFileName).ToArray())+")";
            if(wa70||max70||key.StartsWith("vk:")||key.StartsWith("telegram:")){
                try{prepared=await core.ExecuteScriptAsync(proof70)=="true";
                  for(int wait73=0;!prepared&&wait73<10&&key.StartsWith("vk:")&&core.Source==initialUrl;wait73++){
                    await System.Threading.Tasks.Task.Delay(350);
                    prepared=core.Source==initialUrl&&await core.ExecuteScriptAsync(proof70)=="true";
                  }}catch{prepared=false;}
            }
            return new Dictionary<string,object>{
                {"id",id},{"ok",true},{"slot_id",key},{"service",key.Split(':')[0]},{"profile",key.Split(':')[1]},
                {"file_names",paths.Select(Path.GetFileName).ToArray()},
                {"cdp_selected",true},{"chooser_intercepted",chooserIntercepted},{"attach_clicked",attachClicked},{"media_clicked",mediaClicked},{"modern_chooser",modernChooser},{"menu_probe",chooserDiagnostics},{"prepared",prepared},{"next",prepared?"Verify destination, captions and files before sending.":"Selection dispatched. Inspect browser_slot_read and preview before any retry. Do not duplicate."},
                {"preview",preview},{"file_input",pick},{"file_events",eventResult},
                {"message_sent",false}
            };
        }
    }


    private static string BridgePasteDigest(string value)
    {
        using(var sha=System.Security.Cryptography.SHA256.Create()){
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value)))
                .Replace("-","").ToLowerInvariant();
        }
    }

    private void BridgePasteExpire()
    {
        foreach(string token in bridgePasteTransfers.Where(p=>
            (DateTime.UtcNow-p.Value.Created).TotalMinutes>4).Select(p=>p.Key).ToArray())
            bridgePasteTransfers.Remove(token);
    }

    private async Task<Dictionary<string,object>> BridgePasteBegin(Dictionary<string,object> cmd,string id)
    {
        BridgePasteExpire();
        string key=BridgeSlotKey(AgentString(cmd,"service"),AgentString(cmd,"profile"));
        if(key==null)return BridgeError(id,"slot_missing");
        string token=AgentString(cmd,"transfer");
        string hash=AgentString(cmd,"sha256");
        string elementId=AgentString(cmd,"element_id")??"active";
        object bytesValue;
        if(!cmd.TryGetValue("utf8_bytes",out bytesValue))return BridgeError(id,"paste_missing_bytes");
        int bytes;
        try{bytes=Convert.ToInt32(bytesValue,System.Globalization.CultureInfo.InvariantCulture);}
        catch{return BridgeError(id,"paste_bad_size");}
        if(String.IsNullOrEmpty(token)||token.Length!=32||!token.All(c=>"0123456789abcdef".IndexOf(c)>=0)||
            String.IsNullOrWhiteSpace(hash)||hash.Length!=64||!hash.All(c=>"0123456789abcdef".IndexOf(c)>=0)||
            bytes<0||bytes>524288||elementId.Length>100||
            (elementId!="active"&&elementId!="active_editable"&&
            !System.Text.RegularExpressions.Regex.IsMatch(elementId,@"^neona-[a-f0-9]{10}-[0-9]+$")))
            return BridgeError(id,"paste_invalid_metadata");
        if(bridgePasteTransfers.Count>=3||bridgePasteTransfers.ContainsKey(token))
            return BridgeError(id,"paste_transfer_busy");
        WebView2 view;CoreWebView2 core;
        if(!await BridgeEnsureSlotReady(key)||!BridgeSlotReady(key,out view,out core))
            return BridgeError(id,"slot_not_open");
        bridgePasteTransfers[token]=new BridgePasteTransfer{
            Token=token,Slot=key,Url=core.Source,ElementId=elementId,
            ExpectedHash=hash,ExpectedBytes=bytes,ActualBytes=0,NextSeq=0
        };
        return new Dictionary<string,object>{{"id",id},{"ok",true},{"slot_id",key},
            {"transfer",token},{"expected_utf8_bytes",bytes}};
    }

    private Dictionary<string,object> BridgePasteChunk(Dictionary<string,object> cmd,string id)
    {
        string token=AgentString(cmd,"transfer");
        BridgePasteTransfer entry;
        if(token==null||!bridgePasteTransfers.TryGetValue(token,out entry))
            return BridgeError(id,"paste_transfer_missing");
        object seqObj;
        if(!cmd.TryGetValue("seq",out seqObj))return BridgeError(id,"paste_sequence_missing");
        int seq;
        try{seq=Convert.ToInt32(seqObj,System.Globalization.CultureInfo.InvariantCulture);}
        catch{return BridgeError(id,"paste_bad_sequence");}
        if(seq!=entry.NextSeq)return BridgeError(id,"paste_wrong_sequence");
        object txt;
        if(!cmd.TryGetValue("text",out txt)||!(txt is string))
            return BridgeError(id,"paste_chunk_missing");
        string fragment=(string)txt;
        if(fragment.Length>1400)return BridgeError(id,"paste_chunk_too_large");
        int size=Encoding.UTF8.GetByteCount(fragment);
        if(entry.ActualBytes+size>entry.ExpectedBytes){
            bridgePasteTransfers.Remove(token);
            return BridgeError(id,"paste_size_overrun");
        }
        entry.Buffer.Append(fragment);
        entry.ActualBytes+=size;entry.NextSeq++;
        return new Dictionary<string,object>{{"id",id},{"ok",true},
            {"transfer",token},{"received_utf8_bytes",entry.ActualBytes},
            {"next_seq",entry.NextSeq}};
    }

    private async Task<Dictionary<string,object>> BridgePasteCommit(Dictionary<string,object> cmd,string id)
    {
        string token=AgentString(cmd,"transfer");
        BridgePasteTransfer entry;
        if(token==null||!bridgePasteTransfers.TryGetValue(token,out entry))
            return BridgeError(id,"paste_transfer_missing");
        bridgePasteTransfers.Remove(token);
        string key=BridgeSlotKey(AgentString(cmd,"service"),AgentString(cmd,"profile"));
        if(key!=entry.Slot)return BridgeError(id,"paste_profile_mismatch");
        string value=entry.Buffer.ToString();
        if(entry.ActualBytes!=entry.ExpectedBytes||BridgePasteDigest(value)!=entry.ExpectedHash)
            return BridgeError(id,"paste_integrity_mismatch");
        WebView2 view;CoreWebView2 core;
        if(!BridgeSlotReady(key,out view,out core)||core.Source!=entry.Url)
            return BridgeError(id,"paste_slot_changed");
        if(key.StartsWith("telegram:")&&entry.ElementId.StartsWith("neona-")&&await core.ExecuteScriptAsync("!!document.querySelector('.ProseMirror[data-neona-article][data-neona-mcp-id="+entry.ElementId+"],.tiptap[data-neona-article][data-neona-mcp-id="+entry.ElementId+"]')")=="true")return await Article36(id,key,core,"paste",value,entry.ElementId);
          bool temporary=selected!=key||frames[key].Visibility!=Visibility.Visible;
        using(var surface=new BridgeSlotSurface(frames[key],temporary))
        {
            if(temporary)await Task.Delay(170);
            if(key.StartsWith("instagram:"))return await IgWrite629(core,key,id,entry.ElementId,value);
// Select the exact already-active editor (or an explicitly found element).
            // No OS clipboard, keyboard simulation, foreground changes or submit.
            string prepare=@"(()=>{
                const id=__ELEMENT_ID__,text=__TEXT__,nonce=__NONCE__;
                const overlay='[role=dialog],[aria-modal=true],.popup,.popup-container,.media-editor,.send-file-popup,.chat-input-attached-media';
                const editable=e=>!!e&&!e.matches('input[type=password],input[type=hidden]')&&
                    !e.disabled&&!e.readOnly&&e.getAttribute('aria-readonly')!=='true'&&
                    (e.isContentEditable||e.matches('input,textarea,[role=textbox]'));
                const shown=e=>{if(!e)return false;const r=e.getBoundingClientRect();if(r.width<1||r.height<1)return false;
                    for(let p=e;p&&p!==document;p=p.parentElement){
                        const s=getComputedStyle(p);if(p.hidden||s.display==='none'||s.visibility==='hidden')return false;
                    }return true;};
                let e=null,mode='element_id';
                if(id==='active'||id==='active_editable'){
                    if(editable(document.activeElement)&&shown(document.activeElement)){
                        e=document.activeElement;mode='active';
                    }else{
                        const candidates=[...new Set([...document.querySelectorAll(overlay)].filter(shown)
                            .flatMap(p=>[...p.querySelectorAll('input,textarea,[contenteditable],[role=textbox]')]))]
                            .filter(x=>editable(x)&&shown(x));
                        if(candidates.length===1){e=candidates[0];mode='unique_modal';}
                    }
                }else{e=[...document.querySelectorAll('[data-neona-mcp-id]')]
                    .find(x=>x.getAttribute('data-neona-mcp-id')===id)||null;}
                if(!editable(e)||!shown(e))return {ready:false,reason:'editable_not_identified'};
                const tag=e.tagName.toLowerCase();
                if(tag==='input'&&text.includes('\n'))return {ready:false,reason:'multiline_html_input_unsupported'};
                try{e.focus({preventScroll:true});}catch{e.focus();}
                if(tag==='input'||tag==='textarea'){try{e.setSelectionRange(0,e.value.length);}catch{}}
                else{
                    const sel=getSelection(),range=document.createRange();range.selectNodeContents(e);
                    sel.removeAllRanges();sel.addRange(range);
                }
                window.__neonaPaste={nonce,editor:e};
                let prevented=false;
                try{
                    const dt=new DataTransfer();dt.setData('text/plain',text);
                    const event=new ClipboardEvent('paste',{bubbles:true,cancelable:true,composed:true,clipboardData:dt});
                    prevented=!e.dispatchEvent(event);
                }catch{}
                return {ready:true,mode,kind:tag,prevented,modal:!!e.closest(overlay)};
            })()".Replace("__ELEMENT_ID__",json.Serialize(entry.ElementId))
                .Replace("__TEXT__",json.Serialize(value)).Replace("__NONCE__",json.Serialize(token));
            Dictionary<string,object> prepared;
            try{prepared=json.Deserialize<Dictionary<string,object>>(await core.ExecuteScriptAsync(prepare));}
            catch{return BridgeError(id,"paste_editor_prepare_failed");}
            object ready;
            if(prepared==null||!prepared.TryGetValue("ready",out ready)||!(ready is bool)||!(bool)ready)
                return new Dictionary<string,object>{{"id",id},{"ok",false},{"error","paste_editor_unavailable"},
                    {"detail",prepared??new Dictionary<string,object>()}};
            string verify=@"(()=>{
                const state=window.__neonaPaste,expected=__TEXT__;
                if(!state||state.nonce!==__NONCE__||!state.editor||!state.editor.isConnected)
                    return {ready:false};
                const e=state.editor,tag=e.tagName.toLowerCase();
                let actual=(tag==='input'||tag==='textarea')?e.value:e.innerText;
                if(actual!==expected&&e.isContentEditable){
                  const copy=e.cloneNode(true);
                  for(const node of copy.querySelectorAll('[data-lexical-emoji]')){
                    const t=[node.dataset.lexicalEmoji,node.querySelector('img')?.alt,node.textContent].find(x=>x&&/\p{Extended_Pictographic}/u.test(x));
                    if(t)node.replaceWith(t);
                  }
                  for(const img of copy.querySelectorAll('img,[data-emoji],[data-emoji-native],[role=img],custom-emoji')){
                    const t=[img.alt,img.dataset.emoji,img.dataset.emojiNative,img.ariaLabel,img.title].find(x=>x&&/\p{Extended_Pictographic}/u.test(x));
                    if(t)img.replaceWith(t);
                  }
                  if(copy.lastChild?.nodeName==='BR')copy.lastChild.remove();
                  for(const br of copy.querySelectorAll('br'))br.replaceWith('\n');
                  if(copy.textContent===expected)actual=expected;
                  else if(location.hostname==='web.max.ru'&&e.querySelector('[data-lexical-emoji]')){
                    const c=e.cloneNode(true);
                    for(const n of c.querySelectorAll('[data-lexical-decorator]')){
                      const em=n.querySelector('[data-lexical-emoji]');
                      if(!em)continue;
                      const val=[em.querySelector('img')?.alt,em.dataset.lexicalEmoji,em.textContent].find(x=>x&&/\p{Extended_Pictographic}/u.test(x));
                      if(val)n.replaceWith(val);
                    }
                    const tail=c.lastElementChild?.lastChild;
                    if(tail?.nodeName==='BR'&&tail.previousSibling&&tail.previousSibling.nodeName!=='BR'&&!expected.endsWith('\n'))tail.remove();
                    for(const br of c.querySelectorAll('br'))br.replaceWith('\n');
                    const rendered=[...c.childNodes].map(x=>x.textContent).join('\n');
                    const norm=x=>x.replace(/\u00a0/g,' ').replace(/[\u200b\ufeff\ufe0f]/g,'');
                    if(rendered===expected)actual=expected;
                    else return {ready:true,matched:false,rendered:rendered.slice(0,80),emoji:[...e.querySelectorAll('[data-lexical-emoji]')].slice(0,6).map(x=>[x.dataset.lexicalEmoji?.slice(0,16),x.querySelector('img')?.alt,x.textContent.slice(0,12)])};
                  }
                }
                let mismatch=-1;
                if(actual!==expected){
                    const limit=Math.min(actual.length,expected.length);
                    for(let i=0;i<limit;i++){if(actual[i]!==expected[i]){mismatch=i;break;}}
                    if(mismatch<0)mismatch=limit;
                }
                return {ready:true,matched:mismatch<0,mismatch_at:mismatch,
                    length_utf16:actual.length,codepoints:[...actual].length,
                    newline_count:(actual.match(/\n/g)||[]).length,
                    last_character:[...actual].slice(-1)[0]||'',
                    first:actual.slice(0,120),last:actual.slice(-120),
                    expected_utf16:expected.length};
            })()".Replace("__TEXT__",json.Serialize(value)).Replace("__NONCE__",json.Serialize(token));
            Dictionary<string,object> result;
            try{result=json.Deserialize<Dictionary<string,object>>(await core.ExecuteScriptAsync(verify));}
            catch{return BridgeError(id,"paste_verify_failed");}
            object matched;
            bool exact=result!=null&&result.TryGetValue("matched",out matched)&&matched is bool&&(bool)matched;
                if(!exact&&key.StartsWith("max:")&&core.Source==entry.Url){
                   await System.Threading.Tasks.Task.Delay(450);
                   if(core.Source!=entry.Url)return BridgeError(id,"paste_slot_changed");
                   result=json.Deserialize<Dictionary<string,object>>(await core.ExecuteScriptAsync(verify));
                   exact=result!=null&&result.TryGetValue("matched",out matched)&&matched is bool&&(bool)matched;
                }
            bool protectMax=key.StartsWith("max:")&&value.Any(ch=>Char.IsSurrogate(ch)||ch>=0x2600&&ch<=0x27BF||ch==0xFE0F);
            string method="paste_event";
            if(!exact&&!protectMax){
                // Reset selection without changing the user-visible tab before native Chromium insertion.
                string select=@"(()=>{
                    const s=window.__neonaPaste;if(!s||s.nonce!==__NONCE__)return false;
                    const e=s.editor;if(!e||!e.isConnected)return false;const tag=e.tagName.toLowerCase();
                    e.focus({preventScroll:true});
                    if(tag==='textarea'||tag==='input'){e.setSelectionRange(0,e.value.length);}
                    else{const r=document.createRange(),sel=getSelection();r.selectNodeContents(e);sel.removeAllRanges();sel.addRange(r);}
                    return true;
                })()".Replace("__NONCE__",json.Serialize(token));
                if(await core.ExecuteScriptAsync(select)!="true")return BridgeError(id,"paste_selection_lost");
                try{
                    await core.CallDevToolsProtocolMethodAsync("Input.insertText",
                        json.Serialize(new Dictionary<string,object>{{"text",value}}));
                    method="chromium_insert_text";
                }catch{return BridgeError(id,"paste_chromium_insert_failed");}
                await Task.Delay(120);
                result=json.Deserialize<Dictionary<string,object>>(await core.ExecuteScriptAsync(verify));
                exact=result!=null&&result.TryGetValue("matched",out matched)&&matched is bool&&(bool)matched;
                if(!exact&&key.StartsWith("max:")&&core.Source==entry.Url){
                   await System.Threading.Tasks.Task.Delay(450);
                   if(core.Source!=entry.Url)return BridgeError(id,"paste_slot_changed");
                   result=json.Deserialize<Dictionary<string,object>>(await core.ExecuteScriptAsync(verify));
                   exact=result!=null&&result.TryGetValue("matched",out matched)&&matched is bool&&(bool)matched;
                }
            }
            if(!exact&&!protectMax){
                string fallback=@"(()=>{
                    const s=window.__neonaPaste;if(!s||s.nonce!==__NONCE__)return false;
                    const e=s.editor;if(!e||!e.isConnected)return false;
                    e.focus({preventScroll:true});const tag=e.tagName.toLowerCase();
                    if(tag==='input'||tag==='textarea'){
                        const proto=tag==='input'?HTMLInputElement.prototype:HTMLTextAreaElement.prototype;
                        const setter=Object.getOwnPropertyDescriptor(proto,'value')?.set;
                        setter?.call(e,__TEXT__);
                        e.dispatchEvent(new InputEvent('beforeinput',{bubbles:true,composed:true,inputType:'insertFromPaste',data:__TEXT__}));
                        e.dispatchEvent(new InputEvent('input',{bubbles:true,composed:true,inputType:'insertFromPaste',data:__TEXT__}));
                    }else{
                        const sel=getSelection(),r=document.createRange();r.selectNodeContents(e);sel.removeAllRanges();sel.addRange(r);
                        const html=__TEXT__.split('\n').map(x=>x.replace(/&/g,'&amp;')
                            .replace(/</g,'&lt;').replace(/>/g,'&gt;')).join('<br>');
                        const inserted=document.execCommand('insertHTML',false,html);
                        if(!inserted){
                            e.innerHTML=html;
                            e.dispatchEvent(new InputEvent('input',{bubbles:true,composed:true,
                                inputType:'insertFromPaste',data:__TEXT__}));
                        }
                    }
                    return true;
                })()".Replace("__NONCE__",json.Serialize(token)).Replace("__TEXT__",json.Serialize(value));
                try{await core.ExecuteScriptAsync(fallback);}
                catch{return BridgeError(id,"paste_fallback_failed");}
                result=json.Deserialize<Dictionary<string,object>>(await core.ExecuteScriptAsync(verify));
                exact=result!=null&&result.TryGetValue("matched",out matched)&&matched is bool&&(bool)matched;
                if(!exact&&key.StartsWith("max:")&&core.Source==entry.Url){
                   await System.Threading.Tasks.Task.Delay(450);
                   if(core.Source!=entry.Url)return BridgeError(id,"paste_slot_changed");
                   result=json.Deserialize<Dictionary<string,object>>(await core.ExecuteScriptAsync(verify));
                   exact=result!=null&&result.TryGetValue("matched",out matched)&&matched is bool&&(bool)matched;
                }
                method="html_linebreak_insert";
            }
            // Clear our transient reference; never expose text in the status response.
            try{await core.ExecuteScriptAsync("(()=>{delete window.__neonaPaste;return true;})()");}catch{}
            if(core.Source!=entry.Url)return BridgeError(id,"paste_slot_changed");
            if(result==null)return BridgeError(id,"paste_verification_missing");
            result["id"]=id;result["ok"]=exact;result["service"]=key.Split(':')[0];
            result["profile"]=key.Split(':')[1];result["slot_id"]=key;
            result["method"]=method;result["source_sha256"]=entry.ExpectedHash;
            result["source_utf8_bytes"]=entry.ExpectedBytes;result["message_sent"]=false;
            if(!exact){result["error"]="paste_text_mismatch";if(protectMax)result["next"]="Do not send or retry automatically. Check the draft for missing emoji."; }
            return result;
        }
    }


    private Dictionary<string,object> MessengerDenied672(string id,string service){
        return new Dictionary<string,object>{{"id",id},{"ok",false},{"error","ordinary_messenger_only"},{"messenger_only",true},
            {"service",service},{"action_performed",false},{"next_tool","browser_slot_read"},{"next_arguments",new{service=service}},{"profile_required",true},{"allowed_profiles",new[]{"work","personal"}},{"hint","Это не ошибка загрузки: Владелец включил режим «Только блок мессенджеров». Иди в выделенный блок мессенджеров. Вызови browser_slot_read с service="+service+" и указанным в задании profile=work или personal, затем browser_slot_find/click/file_upload/paste_text. Не открывай обычную вкладку повторно и не снимай галочку."}};
    }
    private Dictionary<string,object> MessengerBridgeGuard672(string id,string op,Dictionary<string,object> cmd){
        if(!ordinaryMessengerOnly672)return null;
        string action=AgentString(cmd,"action"),tid=AgentString(cmd,"tab_id");
        if(op=="open_tab"||op=="work4"&&(action=="navigate"||action=="new_tab")){
            string service=MessengerService672(AgentString(cmd,"url"));
            if(service!="")return MessengerDenied672(id,service);
        }
        if(!String.IsNullOrEmpty(tid)&&tid.StartsWith("ordinary:",StringComparison.Ordinal)){
            // Closing/moving a saved tab is not interacting with the site; no automatic removal.
            if(op=="work4"&&(action=="close_tab"||action=="move_tab"))return null;
            var tab=publicAgentTabs.Values.FirstOrDefault(t=>t.Id==tid);
            if(MessengerTabBlocked672(tab)){
                string service=MessengerService672(tab.Url);
                if(service==""){try{service=MessengerService672(tab.View.CoreWebView2.Source);}catch{}}
                return MessengerDenied672(id,service);
            }
        }
        return null;
    }

    private async Task<Dictionary<string,object>> HandleAgentBridgeCommand(Dictionary<string,object> cmd){
         if(cmd==null)return BridgeError("","browser_not_ready");
         string id=AgentString(cmd,"id"),op=AgentString(cmd,"op");
         vaultBridgeActive678++;
         try{
             var guard=await VaultBridgeGuard678(id,op,cmd);if(guard!=null)return guard;
             return await HandleAgentBridgeCommand678Core(cmd);
         }
         finally{vaultBridgeActive678--;}
     }
     private async Task<Dictionary<string,object>> HandleAgentBridgeCommand678Core(Dictionary<string,object> cmd){
        window.Dispatcher.VerifyAccess();
        if(stopping||!ready||!workspaceTabsReady||cmd==null)return BridgeError("","browser_not_ready");
        string id=AgentString(cmd,"id"),op=AgentString(cmd,"op");
        if(paused57)return BridgeError(id,"owner_paused");
        if(!ValidAgentId(id))return BridgeError("","invalid_request_id");
        if(!agentBridgeRequests.Add(id))return BridgeError(id,"duplicate_request");
        if(agentBridgeRequests.Count>2048)agentBridgeRequests.Clear();
        if(AgentString(cmd,"tab_id")=="mira:dot")return await Dot68(id,op,cmd);
        var messengerGuard672=MessengerBridgeGuard672(id,op,cmd);
        if(messengerGuard672!=null)return messengerGuard672;
        if(op=="tabs"&&AgentString(cmd,"group")=="mira")return new Dictionary<string,object>{{"id",id},{"ok",true},{"group",DotTitle620},{"tabs",new[]{new{tab_id="mira:dot",title=DotTitle620,state=DotState36(),use="browser_read → browser_tab_paste_text → browser_tab_click with send_element_id only on request"}}}};
        if(op=="activity_aux")return await ActivityAux694(id,cmd);
        if(op=="work4")return await Work4(id,cmd);
        if(!new[]{"groups","tabs","open_tab","read_tab","account_tab","slots","slot_read","slot_find","slot_click","slot_type","slot_screenshot","slot_file_upload","paste_begin","paste_chunk","paste_commit","paste_abort","tab_find","tab_click","tab_type","tab_file_upload","tab_screenshot","tab_paste_text"}.Contains(op))return BridgeError(id,"unsupported_operation");
        if(cmd.Keys.Any(k=>!new[]{"id","op","group","url","tab_id","service","profile","query","element_id","text","paths","inspect_only","transfer","utf8_bytes","sha256","seq"}.Contains(k)))return BridgeError(id,"invalid_fields");
        if(op=="groups" && cmd.Count==2){var reply620=BridgeGroups(id);reply620["dot_title"]=DotTitle620;reply620["messenger_only"]=ordinaryMessengerOnly672;reply620["messenger_only_services"]=new[]{"vk","instagram","telegram","whatsapp"};return reply620;}
        if(op=="slots" && cmd.Count==2){var reply620=BridgeSlots(id);reply620["dot_title"]=DotTitle620;return reply620;}
        if(op=="slot_read"&&cmd.Count==4){
            string key=BridgeSlotKey(AgentString(cmd,"service"),AgentString(cmd,"profile"));
            return key==null?BridgeError(id,"slot_missing"):await BridgeSlotRead(id,key);
        }
        if(op=="slot_screenshot"&&cmd.Count==4){
            string key=BridgeSlotKey(AgentString(cmd,"service"),AgentString(cmd,"profile"));
            return key==null?BridgeError(id,"slot_missing"):await BridgeSlotCaptureVisual(id,key);
        }
        if(op=="slot_find"&&cmd.Count==5){
            string key=BridgeSlotKey(AgentString(cmd,"service"),AgentString(cmd,"profile"));
            string query=AgentString(cmd,"query");
            return key==null?BridgeError(id,"slot_missing"):await BridgeSlotFind(id,key,query);
        }
        if(op=="slot_click"&&cmd.Count==5){
            string key=BridgeSlotKey(AgentString(cmd,"service"),AgentString(cmd,"profile"));
            string elementId=AgentString(cmd,"element_id");
            return key==null?BridgeError(id,"slot_missing"):await BridgeSlotClick(id,key,elementId);
        }
        if(op=="paste_begin"&&cmd.Count==8)return await BridgePasteBegin(cmd,id);
        if(op=="paste_chunk"&&cmd.Count==5)return BridgePasteChunk(cmd,id);
        if(op=="paste_commit"&&cmd.Count==5)return await BridgePasteCommit(cmd,id);
        if(op=="paste_abort"&&cmd.Count==3){
            string token=AgentString(cmd,"transfer");
            if(token!=null)bridgePasteTransfers.Remove(token);
            return new Dictionary<string,object>{{"id",id},{"ok",true},{"aborted",true}};
        }
        if(op=="slot_file_upload"&&(cmd.Count==5||cmd.Count==6)){
            string key=BridgeSlotKey(AgentString(cmd,"service"),AgentString(cmd,"profile"));
            bool inspect=cmd.ContainsKey("inspect_only") && cmd["inspect_only"] is bool && (bool)cmd["inspect_only"];
            return key==null?BridgeError(id,"slot_missing"):await BridgeSlotFileUpload(id,key,cmd["paths"],inspect);
        }
        if(op=="slot_type"&&(cmd.Count==5||cmd.Count==6)){
            string key=BridgeSlotKey(AgentString(cmd,"service"),AgentString(cmd,"profile"));
            string elementId=cmd.ContainsKey("element_id")?AgentString(cmd,"element_id"):"active";
            string value=AgentString(cmd,"text");
            if(cmd.ContainsKey("text")&&cmd["text"] is string)value=(string)cmd["text"];
            return key==null?BridgeError(id,"slot_missing"):await BridgeSlotType(id,key,elementId,value);
        }
        if(op=="tab_screenshot"&&cmd.Count==3)return await CaptureTab(id,AgentString(cmd,"tab_id"));
        if(op=="tab_file_upload"&&cmd.Count==6&&cmd.ContainsKey("paths")&&cmd["inspect_only"] is bool)
            return await UploadTab(id,AgentString(cmd,"tab_id"),cmd["paths"],(bool)cmd["inspect_only"],AgentString(cmd,"element_id"));
        if(op=="tab_paste_text"&&cmd.Count==5)return await BridgeTabType(id,AgentString(cmd,"tab_id"),AgentString(cmd,"element_id"),AgentString(cmd,"text"),true);
        if(op=="tab_find"&&cmd.Count==4) {
            string tabId=AgentString(cmd,"tab_id"),query=AgentString(cmd,"query");
            return tabId==null?BridgeError(id,"missing_tab"):await BridgeTabFind(id,tabId,query);
        }
        if(op=="tab_click"&&cmd.Count==4) {
            string tabId=AgentString(cmd,"tab_id"),eid=AgentString(cmd,"element_id");
            return tabId==null?BridgeError(id,"missing_tab"):await BridgeTabClick(id,tabId,eid);
        }
        if(op=="tab_type"&&cmd.Count==5) {
            string tabId=AgentString(cmd,"tab_id"),eid=AgentString(cmd,"element_id"),value=AgentString(cmd,"text");
            return tabId==null?BridgeError(id,"missing_tab"):await BridgeTabType(id,tabId,eid,value);
        }
        if(op=="read_tab"&&cmd.Count==3){
            var tabId=AgentString(cmd,"tab_id");
            return tabId==null?BridgeError(id,"missing_tab"):await BridgeReadTab(id,tabId);
        }
        if(op=="account_tab"&&cmd.Count==3){
            var tabId=AgentString(cmd,"tab_id");
            return tabId==null?BridgeError(id,"missing_tab"):await BridgeAccountTab(id,tabId);
        }
        string name=AgentString(cmd,"group");
        var group=BridgeGroup(name);
        if(group==null)return BridgeError(id,"group_missing");
        if(op=="tabs"&&cmd.Count==3){
            await Task.WhenAll(publicAgentTabs.Values.Where(t=>t.Workspace==group.Id&&t.State=="failed").ToArray().Select(Reconcile619));
            var reply672=BridgeTabs(id,group);reply672["messenger_only"]=ordinaryMessengerOnly672;
            reply672["blocked_tab_ids"]=publicAgentTabs.Values.Where(t=>t.Workspace==group.Id&&MessengerTabBlocked672(t)).Select(t=>t.Id).ToArray();
            return reply672;
        }
        if(op=="open_tab"&&cmd.Count==4){
            if(group.Id==OwnerWorkspace)return BridgeError(id,"ungrouped_open_denied");
            string url=AgentString(cmd,"url");
            return await BridgeOpenTab(id,group,url);
        }
        return BridgeError(id,"invalid_parameters");
    }
    private async Task<Dictionary<string,object>> CaptureTab(string id,string tid){
        var tab=await RegularTabReady(tid);
        if(tab==null)return BridgeError(id,"tab_not_ready");
        var core=tab.View.CoreWebView2;
        long epoch=tab.NavigationEpoch;
        string original=core.Source;
        using(var surface=new RegularTabSurface(tab)){
            await Task.Delay(350);
            try
            {
                var check=core.ExecuteScriptAsync("(()=>!!document.querySelector('input[type=password],input[autocomplete=current-password],input[autocomplete=new-password]'))()");
                if(await Task.WhenAny(check,Task.Delay(3000))!=check)
                    return BridgeError(id,"capture_safety_timeout");
                if(await check!="false")
                    return BridgeError(id,"capture_sensitive_page_denied");
                var shot=core.CallDevToolsProtocolMethodAsync(
                    "Page.captureScreenshot",
                    "{\"format\":\"jpeg\",\"quality\":76,\"captureBeyondViewport\":false}");
                if(await Task.WhenAny(shot,Task.Delay(12000))!=shot)
                    return BridgeError(id,"capture_timeout");
                if(core.Source!=original||!OwnerTabStillPresent(tab)||tab.NavigationEpoch!=epoch||tab.View.CoreWebView2!=core)
                    return BridgeError(id,"tab_changed_during_capture");
                var obj=json.Deserialize<Dictionary<string,object>>(await shot);
                if(obj==null||!obj.ContainsKey("data")||!(obj["data"] is string))
                    return BridgeError(id,"capture_no_data");
                byte[] bytes=Convert.FromBase64String((string)obj["data"]);
                if(bytes.Length<500||bytes.Length>6*1024*1024||bytes[0]!=255||bytes[1]!=216)
                    return BridgeError(id,"capture_invalid_jpeg");
                string root=Path.Combine(Path.GetTempPath(),"neona-browser-mcp-visual");
                Directory.CreateDirectory(root);
                string dest=Path.Combine(root,"NeonaVisual-"+Guid.NewGuid().ToString("N")+".jpg");
                File.WriteAllBytes(dest,bytes);
                return new Dictionary<string,object>{
                    {"id",id},{"ok",true},{"tab_id",tid},
                    {"image_path",dest},{"mime_type","image/jpeg"},{"image_bytes",bytes.Length},
                    {"capture_source","webview2-cdp"},{"url",original}
                };
            }
            catch{ return BridgeError(id,"capture_failed"); }
        }
    }

    // Ordinary tabs use local path-only CDP file selection; limit is 512 MiB total.
    private const long OrdinaryUploadMax683=536870912L;
    private static string OrdinaryUploadSizeError683(long length,long already){
        if(length<=0||length>OrdinaryUploadMax683)return "invalid_file_size";
        if(already<0||already>OrdinaryUploadMax683-length)return "files_too_large";
        return "";
    }
    // Вкладки: выбор конкретного элемента без системного диалога
    private async Task<Dictionary<string,object>> UploadTab(string id,string tid,object rawPaths,bool inspect,string target){
        var tab=await RegularTabReady(tid);
        if(tab==null)return BridgeError(id,"tab_not_ready");
        var core=tab.View.CoreWebView2;
        long epoch=tab.NavigationEpoch;
        string original=core.Source;
        var paths=new List<string>();
        var items=rawPaths as System.Collections.IEnumerable;
        if(items==null||rawPaths is string)return BridgeError(id,"invalid_file_paths");
        var seq=items.Cast<object>().ToArray();
        if((!inspect&&seq.Length<1)||seq.Length>8)return BridgeError(id,"invalid_file_paths");
        long total=0;
        foreach(object p in seq){
            string path=p as string;
            if(String.IsNullOrWhiteSpace(path)||path.Length>1024||!Path.IsPathRooted(path)||
               path.StartsWith(@"\\")||path.StartsWith(@"//"))
                return BridgeError(id,"invalid_file_path");
            string full;
            try{
                full=Path.GetFullPath(path);
                if(!File.Exists(full))return BridgeError(id,"file_missing");
                var info=new FileInfo(full);
                string sizeError=OrdinaryUploadSizeError683(info.Length,total);
                 if(sizeError.Length!=0)return BridgeError(id,sizeError);
                if((info.Attributes&FileAttributes.ReparsePoint)!=0)return BridgeError(id,"file_link_denied");
                total+=info.Length;
                // Sum is bounded before addition by OrdinaryUploadSizeError683.
            }catch{return BridgeError(id,"file_unreadable");}
            paths.Add(full);
        }
        using(var surface=new RegularTabSurface(tab)){
            await Task.Delay(150);
            Func<bool> same=()=>OwnerTabStillPresent(tab)&&tab.NavigationEpoch==epoch&&tab.View.CoreWebView2==core&&core.Source==original;
            if(!same())return BridgeError(id,"tab_changed");
            string prefix="nbfile-"+Guid.NewGuid().ToString("N")+"-";
            string scan=@"(()=>Array.from(document.querySelectorAll('input[type=file]')).slice(0,40).map((e,i)=>{
                let k=e.getAttribute('data-nb-file');
                if(!k){k='__PREFIX__'+i;e.setAttribute('data-nb-file',k)}
                return {element_id:k,accept:e.accept.slice(0,160),multiple:e.multiple,disabled:e.matches(':disabled'),label:(e.getAttribute('aria-label')||e.querySelector('[data-test-id],[data-testid],[data-icon]')?.getAttribute('data-test-id')||e.querySelector('[data-testid]')?.dataset.testid||e.querySelector('[data-icon]')?.dataset.icon||e.closest('[data-test-id]')?.getAttribute('data-test-id')||e.name||e.id||(e.matches('input[type=checkbox],input[type=radio]')&&e.nextSibling?.nodeType===3&&e.nextSibling.textContent.trim())||'').slice(0,100)}
            }))()".Replace("__PREFIX__",prefix);
            var fields=json.Deserialize<Dictionary<string,object>[]>(await core.ExecuteScriptAsync(scan));
            if(!same()||fields==null)return BridgeError(id,"tab_changed");
            if(inspect)return new Dictionary<string,object>{{"ok",true},{"id",id},{"tab_id",tid},{"inputs",fields},{"attached",false}};
            var choices=fields.Where(f=>!(bool)f["disabled"]&&(paths.Count==1||(bool)f["multiple"])&&(String.IsNullOrEmpty(target)||(string)f["element_id"]==target)).ToArray();
            if(choices.Length!=1)return BridgeError(id,choices.Length==0?"file_input_missing":"select_file_element_id");
            string expr="(()=>{let a=Array.from(document.querySelectorAll('input[type=file]:not(:disabled)')).filter(e=>e.getAttribute('data-nb-file')==="+json.Serialize(choices[0]["element_id"])+");return a.length===1?a[0]:null})()";
            var obj=json.Deserialize<Dictionary<string,object>>(await core.CallDevToolsProtocolMethodAsync("Runtime.evaluate",json.Serialize(new {expression=expr})));
            var node=obj["result"] as Dictionary<string,object>;
            if(node==null||!node.ContainsKey("objectId"))return BridgeError(id,"file_input_changed");
            string oid=(string)node["objectId"];
            try{
                if(!same())return BridgeError(id,"tab_changed");
                await core.CallDevToolsProtocolMethodAsync("DOM.setFileInputFiles",json.Serialize(new {objectId=oid,files=paths.ToArray()}));
                string verify="function(){return Array.from(this.files,f=>[f.name,f.size])}";
                var proof=json.Deserialize<Dictionary<string,object>>(await core.CallDevToolsProtocolMethodAsync("Runtime.callFunctionOn",json.Serialize(new {objectId=oid,functionDeclaration=verify,returnByValue=true})));
                var got=(Dictionary<string,object>)proof["result"];
                var expected=paths.Select(p=>new object[]{Path.GetFileName(p),new FileInfo(p).Length}).ToArray();
                if(!same()||!got.ContainsKey("value")||json.Serialize(got["value"])!=json.Serialize(expected))return BridgeError(id,"attachment_unconfirmed_check_preview");
                return new Dictionary<string,object>{{"ok",true},{"id",id},{"tab_id",tid},{"attached",true},{"files",expected}};
            }finally{try{await core.CallDevToolsProtocolMethodAsync("Runtime.releaseObject",json.Serialize(new {objectId=oid}));}catch{}}
        }
    }
}
