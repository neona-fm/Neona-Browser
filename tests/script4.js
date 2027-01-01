(a=>{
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

if(action==='feed'){let v=a.ref&&/^[a-f0-9-]{36}$/.test(a.ref)?roots.map(d=>d.querySelector('[data-neona-v4="'+a.ref+'"]')).find(Boolean):document.scrollingElement;if(!v)return fail('stale_element');let before=v.scrollTop,height=v.scrollHeight;v.scrollBy(0,a.delta||Math.max(300,v.clientHeight-85));return ok({before,height,y:v.scrollTop,end:v.scrollTop+v.clientHeight>=v.scrollHeight-2})}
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

const by=id=>id&&/^[a-f0-9-]{36}$/.test(id)&&roots.map(d=>d.querySelector('[data-neona-v4="'+id+'"]')).find(Boolean);

let e=by(a.ref);

if(action==='wait_element'||action==='wait_enabled')return ok({ready:!!(a.ref?e&&visible(e)&&!e.matches(':disabled,[aria-disabled=true]'):all(selectors.controls).find(x=>desc(x).includes(q)&&(action==='wait_element'||!x.matches(':disabled,[aria-disabled=true]'))))});

if(action==='scroll'&&!a.ref){scrollBy(0,a.delta||650);return ok({y:scrollY,height:document.documentElement.scrollHeight})}

if(!e||!visible(e)||roots.reduce((n,d)=>n+d.querySelectorAll('[data-neona-v4="'+a.ref+'"]').length,0)!==1)return fail('stale_element');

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

else if(action==='click'){if(e.matches("input[type=file]"))return fail("use_file_upload");{let before693=e.getAttribute('aria-expanded');if(before693!==null&&!e.ownerDocument.hasFocus())return fail('activation_required');e.click();let after693=e.getAttribute('aria-expanded');return ok({dispatched:true,verified:false,expanded:after693,effect:after693!==before693?'aria_changed':'unconfirmed'})}}

else if(action==='key'){e.focus();if(a.key==='SelectAll'){if(!e.select)return fail('not_editable');e.select()}return ok({focused:e.ownerDocument.activeElement===e})}

else if(['hover','double','drag','crop'].includes(action)){let point=x=>{let b=x.getBoundingClientRect(),w=x.ownerDocument.defaultView,l=b.left,t=b.top;while(w!==top){let f=w.frameElement,z=f.getBoundingClientRect();l+=z.left+f.clientLeft;t+=z.top+f.clientTop;w=w.parent}return {x:l+b.width/2,y:t+b.height/2,width:b.width,height:b.height}};

e.scrollIntoView({block:'center'});let end=by(a.target);return ok({from:point(e),to:end?point(end):null})}

else return fail('unsupported');

for(let type of ['input','change'])e.dispatchEvent(new Event(type,{bubbles:true,composed:true}));e.blur();

return ok({valid:e.validity?.valid,selected:e.selectedIndex,matches:action==='select'?e.selectedOptions[0]?.text.trim()===a.value:(e.isContentEditable?(e.innerText==='\n'?'':e.innerText):e.value)===(action==='clear'?'':a.value||'')})

})