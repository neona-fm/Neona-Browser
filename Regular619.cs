// Neona Browser ordinary owner-group tab interaction bridge, 2026-12-16.
// Works only against an exact, real, owner-persistent tab id. No desktop focus,
// cookies, tokens, arbitrary JavaScript from MCP callers, or global browser UI.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Web.WebView2.Core;

public sealed partial class NeonaCommunicationHost
{
    private sealed class RegularTabSurface : IDisposable {
        private readonly Border frame;private readonly bool changed;
        private readonly double width,height,opacity;
        private readonly Visibility visibility;
        private readonly bool hit;
        private readonly HorizontalAlignment horizontal;
        private readonly VerticalAlignment vertical;
        private readonly int z;
        public RegularTabSurface(PublicAgentTab tab) {
            frame=tab.Frame;
            if(frame==null || (frame.Opacity>0.5&&frame.IsHitTestVisible))return;
            changed=true;
            width=frame.Width;height=frame.Height;opacity=frame.Opacity;
            visibility=frame.Visibility;hit=frame.IsHitTestVisible;
            horizontal=frame.HorizontalAlignment;vertical=frame.VerticalAlignment;
            z=Panel.GetZIndex(frame);
            frame.Width=1100;frame.Height=760;frame.Opacity=0;
            frame.IsHitTestVisible=false;
            frame.HorizontalAlignment=HorizontalAlignment.Left;
            frame.VerticalAlignment=VerticalAlignment.Top;
            Panel.SetZIndex(frame,-2000);frame.Visibility=Visibility.Visible;
        }
        public void Dispose() {
            if(!changed||frame==null)return;
            frame.Width=width;frame.Height=height;frame.Opacity=opacity;
            frame.IsHitTestVisible=hit;
            frame.HorizontalAlignment=horizontal;frame.VerticalAlignment=vertical;
            Panel.SetZIndex(frame,z);frame.Visibility=visibility;
        }
    }

    private async Task<PublicAgentTab> RegularTabReady(string tabId) {
        if(String.IsNullOrEmpty(tabId)||tabId.Length>110)return null;
        var tab=publicAgentTabs.Values.FirstOrDefault(x=>x.Id==tabId);
        if(tab==null||!tab.Manual||!tab.OwnerPersistent||
            tab.PopupPending||tab.PopupBlankAllowed)return null;
        if(!agentWorkspaces.ContainsKey(tab.Workspace)||MessengerTabBlocked672(tab))return null;
        if(tab.View==null||tab.View.CoreWebView2==null) {
            agentBridgeObserved.Add(tab.Id);
            if(tab.Frame.Visibility!=Visibility.Visible)AgentTabVisibility(tab,false);
            await EnsurePublicTab(tab);
        }
        await Reconcile619(tab);
        return OwnerTabStillPresent(tab)&&tab.View!=null&&tab.View.CoreWebView2!=null&&
            tab.State=="loaded"&&!MessengerTabBlocked672(tab)?tab:null;
    }

    private static bool ValidRegularElement(string value) {
        if(String.IsNullOrEmpty(value)||value.Length>80||!value.StartsWith("neona-tab-",StringComparison.Ordinal))return false;
        return System.Text.RegularExpressions.Regex.IsMatch(value,
            @"^neona-tab-[a-f0-9]{10}-[0-9]{1,2}$");
    }
    private async Task<Dictionary<string,object>> BridgeTabFind(string id,string tabId,string query) {
        if(String.IsNullOrWhiteSpace(query)||query.Length>200)return BridgeError(id,"invalid_query");
        var tab=await RegularTabReady(tabId);
        if(tab==null)return BridgeError(id,"tab_not_ready");
        var core=tab.View.CoreWebView2;
        string original=core.Source;
        using(var surface=new RegularTabSurface(tab)){
            await Task.Delay(160);
            string prefix="neona-tab-"+Guid.NewGuid().ToString("N").Substring(0,10)+"-";
            string script=@"(()=>{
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
 if(o.apply)return {found:true,matched:v===m.getValue()||o.apply(v),verify631:true,saved:false};if(v!==m.getValue()){
 ed.pushUndoStop();ed.executeEdits('neona',[{range:m.getFullModelRange(),text:v,forceMoveMarkers:true}]);ed.pushUndoStop();
 }
 return {found:true,matched:m.getValue()===v.replace(/\r\n?|\n/g,m.getEOL()),length:m.getValueLength(),saved:false};
}

const q=__QUERY__.toLocaleLowerCase(),prefix=__PREFIX__;
              const clean=(s,n=180)=>(typeof s==='string'?s:'').replace(/\s+/g,' ').trim().slice(0,n);
              const visible=e=>{if(!e)return false;const r=e.getBoundingClientRect();if(r.width<1||r.height<1)return false;
                for(let p=e;p&&p!==document;p=p.parentElement){if(p.hasAttribute('hidden')||p.getAttribute('aria-hidden')==='true')return false;
                const z=getComputedStyle(p);if(z.display==='none'||z.visibility==='hidden')return false;}return true;};
              const isEditable=e=>!!e&&!e.disabled&&!e.readOnly&&
                (e.isContentEditable||e.matches('input:not([type=password]):not([type=hidden]),textarea,[role=textbox]'));
              const mo=mon631();
if(mo?.m){
 const val=mo.m.getValue(),idx=val.toLowerCase().indexOf(q);
 if(idx>=0||['monaco','@monaco','editor','редактор','textarea','editable'].includes(q)){
 const root=mo.root;root.__n631m=mo.m;root.__n631v=mo.m.getVersionId();
 root.setAttribute('data-neona-ordinary-id',prefix+'1');
 return {count:1,matches:[{tag:'monaco',element_id:prefix+'1',editable:!mo.ro,text:val.slice(Math.max(0,idx-100),Math.max(0,idx-100)+1300),length:val.length,lines:mo.m.getLineCount(),language:mo.m.getLanguageId?.(),offset:idx}],hint:'browser_page read + offset for chunks. browser_tab_paste_text replaces buffer only. Save separately.'};
 }}
 const nodes=[...new Set([document.activeElement,...document.querySelectorAll(
                'button,a,input,textarea,[contenteditable],[role=button],[role=textbox],[aria-label],[placeholder],[title],[data-test-id]')])].slice(0,5000);
              const matches=[];
              for(const e of nodes){
                if(e.closest('.monaco-editor')||!visible(e)||e.matches('input[type=password],input[type=hidden],input[type=file],input[autocomplete=one-time-code],[autocomplete=current-password],[autocomplete=new-password]'))continue;
                const d={tag:e.tagName.toLowerCase(),role:clean(e.getAttribute('role'),40),
                    text:clean(e.innerText,150),aria:clean(e.getAttribute('aria-label'),150),
                    placeholder:clean(e.getAttribute('placeholder')||e.getAttribute('aria-placeholder'),130),
                    title:clean(e.getAttribute('title'),130),editable:isEditable(e),
                    disabled:!!e.disabled,href:e.tagName==='A'?clean(e.getAttribute('href'),180):''};
                const hay=[d.text,d.aria,d.placeholder,d.title,d.role,d.tag,d.href,
                    d.editable?'editable input textbox contenteditable':''].join(' ').toLocaleLowerCase();
                if(!hay.includes(q))continue;
                d.element_id=prefix+(matches.length+1);e.setAttribute('data-neona-ordinary-id',d.element_id);
                matches.push(d);if(matches.length>=25)break;
              }
              return {matches,count:matches.length,title:clean(document.title),host:location.hostname};
            })()".Replace("__QUERY__",json.Serialize(query.Trim()))
                 .Replace("__PREFIX__",json.Serialize(prefix));
            var job=core.ExecuteScriptAsync(script);
            if(await Task.WhenAny(job,Task.Delay(6000))!=job)return BridgeError(id,"tab_find_timeout");
            Dictionary<string,object> result;
            try{result=json.Deserialize<Dictionary<string,object>>(await job);}
            catch{return BridgeError(id,"tab_find_script_failed");}
            if(result==null||!OwnerTabStillPresent(tab)||tab.View.CoreWebView2!=core||
                core.Source!=original)return BridgeError(id,"tab_changed_during_find");
            result["id"]=id;result["ok"]=true;result["tab_id"]=tabId;
            result["group"]=agentWorkspaces[tab.Workspace].Label;
            result["query"]=query;
            return result;
        }
    }

    private async Task<Dictionary<string,object>> BridgeTabClick(string id,string tabId,string elementId) {
        if(!ValidRegularElement(elementId))return BridgeError(id,"invalid_element");
        var tab=await RegularTabReady(tabId);
        if(tab==null)return BridgeError(id,"tab_not_ready");
        var core=tab.View.CoreWebView2;string original=core.Source;
        using(var surface=new RegularTabSurface(tab)){
            await Task.Delay(100);
            string script=@"(()=>{
              const el=[...document.querySelectorAll('[data-neona-ordinary-id]')].find(
                e=>e.getAttribute('data-neona-ordinary-id')===__ID__);
              if(!el||el.disabled||el.getAttribute('aria-disabled')==='true')return {found:false};
              const r=el.getBoundingClientRect();if(r.width<1||r.height<1)return {found:false};
              try{el.scrollIntoView({block:'nearest',inline:'nearest'});}catch{}
              try{el.dispatchEvent(new PointerEvent('pointerdown',{bubbles:true,button:0,buttons:1,pointerType:'mouse',isPrimary:true}));}catch{}
              try{el.dispatchEvent(new MouseEvent('mousedown',{bubbles:true,button:0,buttons:1}));
                  el.dispatchEvent(new MouseEvent('mouseup',{bubbles:true,button:0,buttons:0}));}catch{}
              try{el.click();}catch{return {found:false,reason:'click_failed'};}
              return {found:true,tag:el.tagName.toLowerCase(),
                text:(el.innerText||'').replace(/\s+/g,' ').trim().slice(0,140),
                aria:(el.getAttribute('aria-label')||'').slice(0,130)};
            })()".Replace("__ID__",json.Serialize(elementId));
            var job=core.ExecuteScriptAsync(script);
            if(await Task.WhenAny(job,Task.Delay(5500))!=job)return BridgeError(id,"tab_click_timeout");
            Dictionary<string,object> result;
            try{result=json.Deserialize<Dictionary<string,object>>(await job);}
            catch{return BridgeError(id,"tab_click_script_failed");}
            if(result==null||!result.ContainsKey("found")||!(result["found"] is bool)||
                !(bool)result["found"])return BridgeError(id,"tab_element_not_found");
            if(!OwnerTabStillPresent(tab)||tab.View.CoreWebView2!=core)
                return BridgeError(id,"tab_changed_during_click");
            return new Dictionary<string,object>{{"id",id},{"ok",true},{"tab_id",tabId},
                {"element_id",elementId},{"result",result},{"url",core.Source??""},
                {"navigation_started",core.Source!=original}};
        }
    }

    private async Task<Dictionary<string,object>> BridgeTabType(string id,string tabId,string elementId,string value,bool paste=false) {
        if(!ValidRegularElement(elementId)||value==null||value.Length>(paste?262144:1600))
            return BridgeError(id,"invalid_text_or_element");
        var tab=await RegularTabReady(tabId);
        if(tab==null)return BridgeError(id,"tab_not_ready");
        var core=tab.View.CoreWebView2;string original=core.Source;
        using(var surface=new RegularTabSurface(tab)){
            await Task.Delay(100);
            if(!OwnerTabStillPresent(tab)||tab.View.CoreWebView2!=core||core.Source!=original)return BridgeError(id,"tab_changed_before_type");
            string script=@"(()=>{
              const e=[...document.querySelectorAll('[data-neona-ordinary-id]')].find(
                x=>x.getAttribute('data-neona-ordinary-id')===__ID__);
              const value=__TEXT__;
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
if(e?.closest('.monaco-editor')){const o=mon631();return o?.root===e?set631(o,value):{found:false,error:'editor_refind'}}
              if(!e||e.disabled||e.readOnly||e.getAttribute('aria-readonly')==='true'||
                  e.matches('input[type=password],input[type=hidden]')||
                  !(e.isContentEditable||e.matches('input,textarea,[role=textbox]')))
                    return {found:false};
              const r=e.getBoundingClientRect();if(r.width<1||r.height<1)return {found:false};
              try{e.focus({preventScroll:true});}catch{e.focus();}
              const tag=e.tagName.toLowerCase();
              if(tag==='input'||tag==='textarea'){
                const proto=tag==='input'?HTMLInputElement.prototype:HTMLTextAreaElement.prototype;
                const setter=Object.getOwnPropertyDescriptor(proto,'value')?.set;
                if(setter)setter.call(e,value);else e.value=value;
                e.dispatchEvent(new InputEvent('input',{bubbles:true,composed:true,inputType:'insertReplacementText',data:value}));
                e.dispatchEvent(new Event('change',{bubbles:true}));
              }else{
                const sel=getSelection(),range=document.createRange();
                range.selectNodeContents(e);sel.removeAllRanges();sel.addRange(range);
                let inserted=false;
                try{inserted=document.execCommand('insertText',false,value);}catch{}
                if(!inserted || (e.innerText||'')!==value){
                    e.textContent=value;
                    e.dispatchEvent(new InputEvent('input',{bubbles:true,composed:true,inputType:'insertReplacementText',data:value}));
                }
              }
              const actual=(tag==='input'||tag==='textarea')?e.value:(e.innerText||'');
              return {found:true,matched:actual===value,length:actual.length,
                 expected_length:value.length,tag};
            })()".Replace("__ID__",json.Serialize(elementId))
                 .Replace("__TEXT__",json.Serialize(value));
            var job=core.ExecuteScriptAsync(script);
            if(await Task.WhenAny(job,Task.Delay(6000))!=job)return BridgeError(id,"tab_type_timeout");
            Dictionary<string,object> result;
            try{result=json.Deserialize<Dictionary<string,object>>(await job);}
            catch{return BridgeError(id,"tab_type_script_failed");}
            if(result==null||!OwnerTabStillPresent(tab)||tab.View.CoreWebView2!=core||
                core.Source!=original)return BridgeError(id,"tab_changed_during_type");
            bool found=result.ContainsKey("found")&&result["found"] is bool&&(bool)result["found"];
            if(result.ContainsKey("verify631")&&true.Equals(result["matched"])){
 // Monaco завершает обработку вставки после события paste. Проверяем без повторного ввода.
 result["matched"]=false;
 string verify=@"(()=>{function buffer631(root){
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

 const o=mon631();return !!o?.m&&o.root.getAttribute('data-neona-ordinary-id')===__ID__&&o.m.getValue()===__TEXT__;})()".Replace("__ID__",json.Serialize(elementId)).Replace("__TEXT__",json.Serialize(value.Replace("\r\n","\n")));
 for(int i=0;i<5;i++){
 await Task.Delay(180);
 if(!OwnerTabStillPresent(tab)||core.Source!=original||tab.View.CoreWebView2!=core)return BridgeError(id,"tab_changed_during_type");
 if(await core.ExecuteScriptAsync(verify)=="true"){result["matched"]=true;break;}
 }
 result.Remove("verify631");
}
if(result.ContainsKey("error"))return BridgeError(id,Convert.ToString(result["error"]));
bool matched=result.ContainsKey("matched")&&result["matched"] is bool&&(bool)result["matched"];
            return new Dictionary<string,object>{{"id",id},{"ok",found&&matched},
                {"error",found?(matched?"":"text_not_applied"):"tab_element_not_editable"},
                {"tab_id",tabId},{"element_id",elementId},{"result",result}};
        }
    }
}