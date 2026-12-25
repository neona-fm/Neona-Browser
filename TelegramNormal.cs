using System;
public sealed partial class NeonaCommunicationHost {
private const string TgNormalJs660=@"(a=>{
 const vis=e=>!!e&&e.isConnected&&e.getClientRects().length&&e.getBoundingClientRect().width>1&&e.getBoundingClientRect().height>1&&getComputedStyle(e).visibility==='visible'&&!e.closest('[hidden],[aria-hidden=true],[inert]');
 const all=(q,r=document)=>[...r.querySelectorAll(q)].filter(vis);
 const label=e=>(e.getAttribute('aria-label')||e.title||e.innerText||e.textContent||'').trim().replace(/\s+/g,' ').replace(/[\uE000-\uF8FF]/g,'').trim().slice(0,150);
 const actual=e=>e?e.innerText.replace(/\r\n/g,'\n').trim():'';
 const id=e=>{let i=e.getAttribute('data-neona-mcp-id');if(!/^neona-[a-f0-9]{10}-\d+$/.test(i)){i='neona-'+crypto.randomUUID().replaceAll('-','').slice(0,10)+'-1';e.setAttribute('data-neona-mcp-id',i)}return i};
 const channel=location.href+'|'+(all('.chat-info .title,.chat-info .peer-title,.ChatInfo .title,.chat-title').at(-1)?.innerText||'');
 const fail=error=>({ok:false,error,step:a.op,observed:{channel,menu:menu.map(label),photo:!!photo,calendar:!!calendar}});
 const inner=xs=>xs.filter(x=>!xs.some(y=>x!==y&&x.contains(y)));
 const ds=all('[role=dialog],.popup,.popup-container,.Modal,.modal-dialog,.popup-schedule,.popup-date,.popup-schedule-message');
 const photoNodes=inner(ds.filter(d=>/^(?:Отправить|Send)\s+\d+\s+(?:фото|photo|photos|изображени|медиа|media)/i.test((d.innerText||'').replace(/^[\s\uE000-\uF8FF]+/,'').trim())&&all('button,[role=button]',d).some(e=>/^(Отправить|Send)$/i.test(label(e)))));
 const photo=photoNodes.length===1?photoNodes[0]:null;
 const calendarNodes=inner(ds.filter(d=>/отправить сегодня|отправить завтра|запланировать отправку|запланировать сообщение|отложенная отправка|отправить \d{1,2}(?:[.]\d{1,2}| (?:января|февраля|марта|апреля|мая|июня|июля|августа|сентября|октября|ноября|декабря))(?:\s|$)|schedule message|send on|schedule for|send today|send tomorrow/i.test(d.innerText||'')&&all('input:not([type=hidden]),.calendar-day,[data-date],[role=gridcell],.calendar-month',d).length));
 const calendar=calendarNodes.length===1?calendarNodes[0]:null;
 const menu=all('.btn-menu .btn-menu-item,[role=menuitem],.btn-menu-item,.MenuItem,.menu-item,[role=menu] button');
 const isArticle=e=>e.matches('.chat-input-editor-expanded,[data-neona-article]')||!!e.closest('[data-type=article],.article-editor,.ArticleEditor');
 const editables=all('[contenteditable=true],textarea').filter(e=>!e.readOnly&&!e.disabled&&!isArticle(e));
 const peds=photo?editables.filter(e=>photo.contains(e)):[], main=editables.filter(e=>!ds.some(d=>d.contains(e))&&!!e.closest('.chat-input,.input-message-container,.chat-input-main'));
 const ed=photo?(peds.length===1?peds[0]:null):(main.length===1?main[0]:null);
 const media=photo?all('img,canvas,video',photo).filter(e=>!e.closest('button,[role=button],[contenteditable=true]')&&!/emoji|avatar|sticker/i.test(e.className?.toString()||'')&&Math.min(e.clientWidth,e.clientHeight)>100&&(e.tagName==='IMG'?e.complete&&e.naturalWidth>0:e.tagName==='CANVAS'?e.width>0&&e.height>0:e.videoWidth>0)): [];
 const busy=!!photo&&all('[aria-busy=true],.uploading,[role=progressbar],.preloader-container:not(.is-hidden)',photo).some(e=>e.getAttribute('aria-valuenow')!=='100');
 const photoReady=!!photo&&peds.length===1&&media.length>=1&&!busy;
 const controls=calendar?all('.calendar-day,.btn-icon,.popup-button,.btn-primary,.calendar-row span,.input-field-input,[contenteditable=true],.btn-confirm,.btn-circle,.calendar-month button,button,[role=button],input,[role=gridcell],time,[data-date],.day,.time-picker-item',calendar).filter(e=>!e.disabled&&e.getAttribute('aria-disabled')!=='true'):[];
 const confirm=e=>/^(отправить сообщение \d|отправить сообщение завтра|запланировать отправку|отправить в |отправить, |schedule message|отправить позже|запланировать|send on |отправить \d|schedule for |отправить сегодня|отправить завтра|send today|send tomorrow)/i.test(label(e));
 const digest=s=>{let h=2166136261;for(let i=0;i<s.length;i++)h=Math.imul(h^s.charCodeAt(i),16777619);return (h>>>0).toString(16)};
 const signature=channel+'|'+(calendar?.innerText||'')+'|'+controls.map(e=>e.value||(e.isContentEditable?e.innerText:'')).join(',');
 const token=e=>digest(signature+id(e)).padStart(8,'0')+digest(label(e)).padStart(8,'0').slice(0,4);
 const hit=(e,right=false)=>{if(!e||!vis(e)||e.disabled||e.getAttribute('aria-disabled')==='true')return fail('target_not_visible');e.scrollIntoView({block:'nearest'});const r=e.getBoundingClientRect(),x=(Math.max(0,r.left)+Math.min(innerWidth,r.right))/2,y=(Math.max(0,r.top)+Math.min(innerHeight,r.bottom))/2;if(!e.contains(document.elementFromPoint(x,y)))return fail('target_obstructed');return {ok:true,x,y,right,target:label(e)}};
 const scheduled=all('.scheduled-messages,.chat.scheduled,.chat[data-type=scheduled],.chat.scheduled-messages').length>0||/отложенные сообщения|отложенная отправка|scheduled messages/i.test(all('.chat-info,.topbar,.chat-utils,.chat-title,.sidebar-header').map(e=>e.innerText).join(' '));
 const ready=()=>!!ed&&actual(ed).length>0&&(photo?photoReady:!ds.length)&&!isArticle(ed);
 const guard=()=>{const p=window.__neonaTgSchedule660;return !!p&&p.channel===channel&&p.ed?.isConnected&&actual(p.ed)===p.text&&(!p.photo||p.photo.isConnected)&&!p.submitted};
 if(a.op==='state'){
   const msgs=all('[data-message-id],.Message,.bubble[data-mid]').slice(-12);
   return {ok:true,channel,scheduled,photo:!!photo,photo_ready:photoReady,media:media.map(e=>({tag:e.tagName,width:e.naturalWidth||e.width||e.videoWidth,height:e.naturalHeight||e.height||e.videoHeight})),busy,caption_length:ed?actual(ed).length:null,caption:ed?actual(ed).slice(0,4000):'',editor:ed?id(ed):null,calendar:!!calendar,dialog:calendar?.innerText?.slice(-500)||null,menu:menu.map(label),controls:controls.slice(0,90).map(e=>({text:label(e),value:e.value,date:e.getAttribute('data-date'),selected:e.getAttribute('aria-selected')||e.classList.contains('selected'),element_id:e.matches('input,[contenteditable=true]')?id(e):'@tg:'+(confirm(e)?'confirm:':'pick:')+token(e)})),messages:scheduled?msgs.map(e=>({id:e.dataset.mid||e.dataset.messageId,text:e.innerText.slice(0,100),stamp:e.querySelector('time,[title*="":""]')?.title})):[]};
 }
 if(a.op==='restore'){
   if(photo||calendar||ds.length||all('.chat-input-editor-expanded,[data-neona-article]').some(e=>vis(e)))return fail('preserve_existing_draft');
   if(!ed)return fail('composer_not_unique');
   const p=window.__neonaTgUpload660;
   if(p&&p.channel===channel){if(p.ed!==ed||p.text!==actual(ed))return fail('composer_changed_before_file_selection')}
   else window.__neonaTgUpload660={channel,ed,text:actual(ed)};
   return {ok:true};
 }
 if(a.op==='attach'){
   if(!window.__neonaTgUpload660||window.__neonaTgUpload660.channel!==channel||photo||calendar)return fail('upload_context_changed');
   const a=all('#attach-menu-button,attach-menu-button,[aria-label=""Attach""],[aria-label=""Add attachment""],[aria-label=""Прикрепить""]');
   return a.length===1?hit(a[0]):fail('attach_not_unique');
 }
 if(a.op==='media'){
   const m=menu.filter(e=>/^(photo or video|фото или видео|фото и видео|photo or video file|photos and videos)$/i.test(label(e)));
   return m.length===1?hit(m[0]):fail('media_menu_missing');
 }
 if(a.op==='verify'){
   if(!window.__neonaTgUpload660||window.__neonaTgUpload660.channel!==channel)return fail('upload_context_changed');
   if(!photoReady||!/(Отправить 1 фото|Send 1 photo)/i.test(photo.innerText))return fail('photo_preview_not_ready');
   window.__neonaTgUpload660=null;return {ok:true,verified:true,prepared:true,message_sent:false,media_count:media.length,channel};
 }
 if(a.op==='schedule'){
   if(calendar)return fail('calendar_already_open');
   if(!ready())return fail('article_not_ready');
   let scope=photo||ed.closest('.chat-input,.input-message-container,.chat-input-main');
   if(!scope)return fail('composer_scope_missing');
   const bs=all('button,[role=button],.btn-send',scope).filter(e=>/^(Отправить|Send|Отправить сообщение|Send message)$/i.test(label(e))||e.matches('.btn-send.is-send,.btn-send.send,.btn-send:not(.is-voice):not(.is-record)'));
   let uniq=inner(bs);if(uniq.length!==1)return fail('send_button_not_unique');
   const r=hit(uniq[0],true);if(r.ok)window.__neonaTgSchedule660={channel,ed,photo,text:actual(ed),submitted:false};return r;
 }
 if(a.op==='calendar'){
   if(!guard())return fail('schedule_context_missing');
   const m=menu.filter(e=>/^(schedule message|schedule send|отправить позже|запланировать сообщение|запланировать отправку|запланировать)$/i.test(label(e)));
   return m.length===1?hit(m[0]):fail('schedule_menu_missing');
 }
 if(a.op.startsWith('pick:')||a.op.startsWith('confirm:')){
   if(!calendar||!guard())return fail('calendar_or_draft_changed');
   const matches=controls.filter(e=>token(e)===a.op.split(':')[1]);if(matches.length!==1)return fail('calendar_changed_refind');
   const e=matches[0],isConfirm=confirm(e),s=label(e);
   if(isConfirm!==a.op.startsWith('confirm:')||/^(send|отправить)( now| сейчас)?$/i.test(s))return fail('unexpected_submit');
   if(!isConfirm&&!/^([0-9]{1,4}|следующий месяц|предыдущий месяц|next month|previous month)$/i.test(s))return fail('unexpected_calendar_action');
   if(isConfirm&&!/\d{1,2}:\d{2}/.test(s))return fail('scheduled_time_not_explicit');
   const r=hit(e);if(r.ok&&isConfirm)window.__neonaTgSchedule660.submitted=true;return r;
 }
 if(a.op==='queue'){
   const b=all('button,[role=button],.btn-scheduled,.btn-schedule,.btn-scheduled-messages').filter(e=>/open scheduled messages|scheduled messages|отложенные сообщения|отложенная отправка|открыть отложенные/i.test(label(e))||e.matches('.btn-scheduled,.btn-schedule,.btn-scheduled-messages'));
   const u=inner(b);return u.length===1?hit(u[0]):fail('scheduled_queue_not_unique');
 }
 return fail('unknown_tg_action')
})";
}
