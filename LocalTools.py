"""Локальная консоль владельца. Не импортируется из MCP."""
import os,json,sys,re,hashlib,uuid,urllib.request,getpass,stat
from pathlib import Path
ROOT=Path(os.environ['LOCALAPPDATA'])/'NeonaBrowserControl'
JOBS=ROOT/'checks693.json'
CLIENTS={k:Path(os.environ['APPDATA'])/k/'User'/'mcp.json' for k in ('Code','Code - Insiders')}
END='http://127.0.0.1:18787/mcp'
entry={'type':'http','url':END}
def pairs(ps):
    o=dict(ps)
    if len(o)!=len(ps):raise ValueError('duplicate')
    return o
def safe(p):
    for q in (p,*p.parents):
        if q.is_symlink() or q.exists() and q.stat().st_file_attributes&stat.FILE_ATTRIBUTE_REPARSE_POINT:raise ValueError('reparse')
    if p.exists() and (not p.is_file() or p.stat().st_size>1048576):raise ValueError('size')
def encode(x):return (json.dumps(x,ensure_ascii=False,indent=2)+'\n').encode()
def replace(p,before,after):
    safe(p)
    if p.read_bytes()!=before:raise ValueError('changed')
    temp=p.with_name(uuid.uuid4().hex+'.tmp')
    with temp.open('xb') as f:f.write(after)
    try:
        if p.read_bytes()!=before:raise ValueError('changed')
        os.replace(temp,p)
    finally:temp.unlink(missing_ok=True)
def config(client,mode,confirm=input):
    p=CLIENTS[client];safe(p)
    if not p.exists():return 'Нет существующего mcp.json. Создание не поддерживается.'
    b=p.read_bytes();cfg=json.loads(b.decode('utf-8-sig'),object_pairs_hook=pairs)
    servers=cfg.setdefault('servers',{})
    if type(servers)!=dict:raise ValueError()
    backup=p.with_name('mcp.neona693.bak');receipt=p.with_name('mcp.neona693.sha256')
    for f in [backup,receipt]:safe(f)
    digest=lambda data:hashlib.sha256(data).hexdigest()
    if mode=='rollback':
        old=backup.read_bytes()
        if receipt.read_text()!=digest(old)+' '+digest(b):return 'Конфигурация изменилась. Отказ.'
        if confirm('Восстановить '+str(p)+'? Введите ROLLBACK: ')!='ROLLBACK':return 'Отмена'
        replace(p,b,old);return 'Восстановлено'
    if 'neona' in servers:return 'Уже подключён' if servers['neona']==entry else 'Конфликт имени'
    if any(isinstance(x,dict) and x.get('url')==END for x in servers.values()):return 'Endpoint уже указан'
    print(p,'+ servers.neona',entry)
    if mode!='apply':return 'Preview. Только строгий JSON. Закройте редактор перед записью.'
    if backup.exists() or receipt.exists():return 'Сохранена предыдущая копия. Отказ перезаписи.'
    if confirm('Записать '+str(p)+'? Введите APPLY: ')!='APPLY':return 'Отмена'
    servers['neona']=entry;after=encode(cfg)
    with backup.open('xb') as f:f.write(b)
    with receipt.open('x') as f:f.write(digest(b)+' '+digest(after))
    replace(p,b,after);return 'Записано'
class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self,*a):return None
def rpc(method,params):
    req=urllib.request.Request(END,encode(dict(jsonrpc='2.0',id=1,method=method,params=params)),{'Content-Type':'application/json'})
    with urllib.request.build_opener(urllib.request.ProxyHandler({}),NoRedirect()).open(req,timeout=5) as r:
        return json.loads(r.read(1048576))['result']
def health():
    info=rpc('initialize',dict(protocolVersion='2025-06-18',capabilities={},clientInfo={'name':'NeonaLocal','version':'693'}))['serverInfo']
    if info.get('name')!='neona-browser-real-webview2' or info.get('version')!='2.0.0':raise ValueError()
    names={x['name'] for x in rpc('tools/list',{})['tools']}
    if not {'browser_ops','browser_action','browser_page'}<=names:raise ValueError()
    print('Local MCP 2.0.0 ·',len(names),'tools · доступность WebView проверяется отдельно')
def assist():
    health()
    def op(**kw):return rpc('tools/call',dict(name='browser_ops',arguments=kw))['structuredContent']
    key=input('Нужна помощь · ticket: ').strip()
    h=op(action='status',ticket=key)
    print(h.get('tab_id') or h.get('slot_id'),h.get('reason'),h.get('state'))
    if h.get('state')!='pending' or input('Принять? Введите ACCEPT: ')!='ACCEPT':return
    x=op(action='accept',ticket=key,claim=getpass.getpass('Одноразовый код: '))
    if not x.get('ok'):raise ValueError()
    print('Выполните проверку в браузере вручную. Доступ 120 с.')
    a='resume' if input('Продолжить? Введите RESUME или Enter для отмены: ')=='RESUME' else 'cancel'
    z=op(action=a,ticket=key,lease=x['lease'])
    print(z.get('state'),z.get('next_tool'),z.get('next_arguments'))
    if z.get('state')=='resumed' and not x.get('slot_id') and x.get('lease'):
        rpc('tools/call',dict(name='browser_action',arguments=dict(action='release',group=x['group'],lease=x['lease'])))
from datetime import datetime
TOOLS=['browser_groups', 'browser_tabs', 'browser_open', 'browser_read', 'browser_account', 'browser_tab_find', 'browser_tab_click', 'browser_tab_type', 'browser_slots', 'browser_slot_screenshot', 'browser_slot_read', 'browser_slot_find', 'browser_slot_click', 'browser_slot_type', 'browser_slot_paste_text', 'browser_slot_file_upload', 'browser_tab_screenshot', 'browser_tab_paste_text', 'browser_tab_file_upload', 'browser_page', 'browser_action', 'browser_diagnostics', 'browser_ops']
TAB693=r'ordinary:(?:owner|[a-f0-9]{32}):[a-f0-9]{32}'
ID693=r'[a-f0-9]{32}'
MCP_MONITOR_SERVICES={"telegram","whatsapp","max","vk","instagram"}
ACT4="activate_tab download cancel_download feed format insert point_click point_double point_hover point_drag accept_dialog dismiss_dialog cleanup scroll click double hover drag key fill clear check select verify document resource full crop navigate reload back forward close_tab move_tab new_tab create_group rename_group close_group acquire release".split()
READ4="frames opened dialog transfers viewport downloads read search controls links images headings tables errors status wait_text wait_gone wait_element wait_enabled wait_loaded".split()
OPS693='state snapshot timeline preview request accept resume cancel status'.split()
MCP_MONITOR_ACTIONS=set(READ4+ACT4)
MCP_MONITOR_ACTIONS.update(OPS693+["tab_state"])
SAFE_ERRORS=frozenset(['accept_first', 'account_script_unavailable', 'action_missing', 'activation_not_visible', 'activation_required', 'activation_requires_live_tab', 'already_submitted_check_queue', 'article_chooser_changed', 'article_editor_missing', 'article_editor_not_detected', 'article_file_chooser_timeout', 'article_image_required', 'article_not_ready', 'article_one_image_required', 'article_paste_mismatch_inspect_draft', 'article_profile_mismatch', 'article_step_failed', 'assignment_required', 'attachment_unconfirmed_check_preview', 'audio_decode_failed', 'blocked', 'blocked_type', 'browser_bridge_unavailable', 'browser_stopping', 'busy', 'button_obstructed', 'calendar_changed_refind', 'cancelled', 'captcha', 'capture_failed', 'capture_invalid_jpeg', 'capture_no_data', 'capture_safety_timeout', 'capture_sensitive_page_denied', 'capture_timeout', 'capture_too_large', 'caret_stale_reselect', 'changed_or_stopped', 'close_failed', 'comment_not_unique', 'completed_job_required', 'context_changed', 'create_missing', 'devtools_file_input_failed', 'devtools_runtime_failed', 'dialog', 'dialog_open', 'dialog_pending', 'dispatch_not_confirmed', 'dispatch_unconfirmed', 'dot_capture_invalid', 'dot_capture_not_ready_or_sensitive', 'dot_changed_during_capture', 'dot_loading', 'dot_tab_missing', 'dot_url_mismatch', 'dot_webview_pending', 'download_busy', 'download_folder_unavailable', 'download_pending', 'draft_already_open', 'duplicate_request', 'editor_changed_refind', 'editor_not_ready', 'editor_read_only', 'editor_required', 'editor_selection_lost', 'effect_unconfirmed', 'effect_unknown', 'element_missing', 'element_not_editable', 'empty_form_required', 'empty_search', 'error_page', 'exchange_only', 'failed', 'ffmpeg_missing', 'figure_pending_or_misplaced', 'file_input_changed', 'file_input_not_resolved', 'file_link_denied', 'file_missing', 'file_not_selected', 'file_unreadable', 'file_verify_failed', 'files_too_large', 'focus_lost', 'frame_gone', 'frame_timeout', 'frame_uninspectable', 'group_busy', 'group_id_required', 'group_limit', 'group_missing', 'group_missing_or_ambiguous', 'group_unavailable', 'handoff_busy', 'handoff_closed', 'handoff_scope', 'handoff_waiting', 'history_empty', 'http_error', 'human_check', 'instagram_navigation_unconfirmed', 'invalid_claim', 'invalid_element', 'invalid_fields', 'invalid_file_path', 'invalid_file_paths', 'invalid_file_size', 'invalid_format', 'invalid_https_url', 'invalid_input', 'invalid_job', 'invalid_key', 'invalid_offset', 'invalid_or_duplicate_label', 'invalid_parameters', 'invalid_pdf', 'invalid_query', 'invalid_seconds', 'job_missing', 'lease_expired', 'lease_required', 'list_media_first', 'live_tab_required', 'login_required', 'managed_tab_missing', 'manual_access_denied', 'manual_access_revoked', 'max_pdf_interrupted', 'max_pdf_native_failed', 'max_pdf_navigation_denied', 'max_pdf_response_unverified', 'max_pdf_timeout', 'max_pdf_type', 'max_pdf_type_or_size', 'max_pdf_unverified', 'media_changed', 'media_transfer_failed', 'menu_not_unique', 'menu_script_unavailable', 'message_not_in_view', 'mira_dom_failed', 'mira_draft_busy_or_stale', 'mira_login_required', 'mira_stale_or_busy', 'mira_unknown_editor', 'mira_unsupported', 'mira_verify_draft', 'mira_wrong_page', 'missing_tab', 'monaco_not_ready', 'move_agent_running', 'move_core_missing', 'move_core_unavailable', 'move_failed', 'move_no_tab', 'move_not_owner_tab', 'move_popup_blank', 'move_popup_pending', 'move_profile_mismatch', 'move_queue_busy', 'move_same_group', 'move_source_busy', 'move_source_closed', 'move_source_group_missing', 'move_stopping', 'move_tab_loading', 'move_tab_missing', 'move_tab_quarantined', 'move_target_busy', 'move_target_closed', 'move_target_key_collision', 'move_target_missing', 'navigation_scheme_denied', 'no_cards', 'no_direct_source', 'no_visible_media', 'no_visible_message_text', 'nonempty_editor', 'nonempty_or_changed_editor', 'not_checkbox', 'not_complete_file', 'not_editable', 'not_found', 'not_image', 'not_link', 'not_owner_tab', 'not_replayable', 'not_rich_editor', 'not_seekable', 'not_select', 'not_verified', 'not_vk_post_search', 'offset_out_of_range', 'only_empty_inactive_agent_groups', 'only_idle_background_agent_tabs', 'open_failed', 'open_groups_first', 'open_managed_first', 'open_slot_required', 'operation_failed', 'option_missing', 'owner_or_unknown_tab', 'owner_paused', 'owner_profile_forbidden', 'owner_read_only', 'owner_selected_tab', 'owner_stopped', 'page_changed', 'page_changed_during_close_check', 'page_changed_during_read', 'page_close_check_unavailable', 'page_read_timeout', 'page_script_failed', 'page_unavailable', 'paragraph_missing', 'password', 'paste_bad_sequence', 'paste_bad_size', 'paste_chromium_insert_failed', 'paste_chunk_missing', 'paste_chunk_too_large', 'paste_editor_prepare_failed', 'paste_fallback_failed', 'paste_integrity_mismatch', 'paste_invalid_metadata', 'paste_missing_bytes', 'paste_profile_mismatch', 'paste_selection_lost', 'paste_sequence_missing', 'paste_size_overrun', 'paste_slot_changed', 'paste_text_mismatch', 'paste_transfer_busy', 'paste_transfer_missing', 'paste_verification_missing', 'paste_verify_failed', 'paste_wrong_sequence', 'pdf_or_link_required', 'pinned_tab', 'popup_not_ready', 'post_changed_refresh_posts', 'post_choice_missing', 'post_not_loaded', 'post_not_visible', 'preserve_existing_draft', 'preview_needed', 'preview_required', 'profile_inspection_failed', 'profile_mismatch', 'profile_or_origin_mismatch', 'protected_capture', 'protected_or_disabled', 'protected_or_missing', 'queue_full', 'read_timeout', 'recheck_required', 'refresh_viewport', 'resource_type_mismatch', 'resource_unavailable', 'same_origin_only', 'save_failed', 'schedule_dialog_missing', 'schedule_unconfirmed_check_queue', 'scheduled_time_not_explicit', 'scheduled_view_required', 'scoped_media_unverified', 'scroll_failed', 'search_field_missing', 'search_focus_failed', 'seek_timeout', 'select_managed_first', 'selection_changed', 'send_unconfirmed_check_history', 'sensitive_page', 'size_mismatch', 'slot_changed', 'slot_changed_before_upload', 'slot_changed_during_capture', 'slot_changed_during_find', 'slot_changed_during_read', 'slot_changed_during_type', 'slot_click_timeout', 'slot_find_timeout', 'slot_missing', 'slot_not_open', 'slot_read_timeout', 'slot_script_failed', 'slot_type_timeout', 'stale_element', 'stream_or_access_restricted', 'surrounding_text_changed', 'switch_unknown', 'tab_busy', 'tab_changed', 'tab_changed_during_capture', 'tab_close_blocked', 'tab_closed', 'tab_limit_32', 'tab_load_failed', 'tab_loading', 'tab_missing', 'tab_not_initialized', 'tab_not_loaded', 'tab_not_ready', 'tab_quarantined', 'tab_unavailable', 'target_missing', 'target_not_visible', 'target_obstructed', 'telegram_image_required', 'text_not_applied', 'timeout', 'transfer_error', 'unavailable', 'unexpected_calendar_action', 'unexpected_group', 'unexpected_submit', 'ungrouped_open_denied', 'unknown_article_action', 'unknown_command', 'unknown_tab', 'unknown_ticket', 'unsafe_folder', 'unsupported_audio_source', 'unsupported_media_type', 'unsupported_operation', 'unsupported_or_large_document', 'unsupported_site', 'upload_input_selection_failed', 'upload_inspection_failed', 'upload_preview_inspection_failed', 'upload_preview_unavailable', 'upload_settling_wait', 'upload_still_running', 'upload_unconfirmed', 'use_browser_tab_find_monaco_then_tab_paste_text', 'use_file_upload', 'use_viewport', 'verification_required', 'verify_effect', 'verify_menu_target', 'vk_busy', 'vk_clip_draft_present', 'vk_dialog_or_draft_present', 'vk_dm_changed_check_history_no_retry', 'vk_dm_failed_check_history_no_retry', 'vk_dm_invalid_command', 'vk_dm_timeout_check_dialog_no_retry', 'vk_dm_unverified', 'vk_existing_attachments_check_before_retry', 'vk_navigation_denied', 'vk_navigation_verify', 'vk_no_result', 'vk_page_required', 'vk_profile_mismatch', 'vk_required', 'vk_wall_delete_changed_check_wall_no_retry', 'vk_wall_delete_failed_check_wall_no_retry', 'vk_wall_delete_invalid_command', 'vk_wall_delete_timeout_check_wall_no_retry', 'vk_wall_delete_unverified', 'vk_wrong_group', 'vk_wrong_slot_profile', 'wait_timeout', 'window_focus_required', 'workspace_busy', 'workspace_denied', 'workspace_operation_failed', 'wrong_group', 'zoom_percent_expected_50_to_200', 'zoom_unavailable'])
VERIFY_ERRORS=frozenset(['already_submitted_check_queue', 'attachment_unconfirmed_check_preview', 'dispatch_not_confirmed', 'dispatch_unconfirmed', 'effect_unconfirmed', 'effect_unknown', 'instagram_navigation_unconfirmed', 'schedule_unconfirmed_check_queue', 'send_unconfirmed_check_history', 'slot_click_timeout', 'slot_type_timeout', 'upload_unconfirmed', 'verify_effect', 'vk_dm_changed_check_history_no_retry', 'vk_dm_failed_check_history_no_retry', 'vk_dm_timeout_check_dialog_no_retry', 'vk_wall_delete_changed_check_wall_no_retry', 'vk_wall_delete_failed_check_wall_no_retry', 'vk_wall_delete_timeout_check_wall_no_retry'])
journal_keys='id tool action tab_id group_id service profile status started_utc finished_utc duration_ms error recovered_utc'.split()
def journal_check(x):
    if type(x)!=dict or set(x)!=set(journal_keys):raise ValueError()
    for k in journal_keys:
        if k not in ('finished_utc','duration_ms','recovered_utc') and type(x[k])!=str:raise ValueError()
    if x['tool'] not in TOOLS or x['action'] not in MCP_MONITOR_ACTIONS|{''}:raise ValueError()
    if not re.fullmatch(ID693,x['id']) or not re.fullmatch(ID693+'|owner|',x['group_id']):raise ValueError()
    t=x['tab_id']
    if t not in ('','mira:dot') and (not re.fullmatch(TAB693,t) or t.split(':')[1]!=x['group_id']):raise ValueError()
    if x['service'] not in MCP_MONITOR_SERVICES|{''} or x['profile'] not in ('','work','personal'):raise ValueError()
    if x['error'] and x['error'] not in SAFE_ERRORS:raise ValueError()
    if x['status'] not in ('running','ok','error','invalid','interrupted'):raise ValueError()
    for k in ('started_utc','finished_utc','recovered_utc'):
        v=x[k]
        if v is None and k!='started_utc':continue
        if not re.fullmatch(r'\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d\.\d{3}\+00:00',v):raise ValueError()
        datetime.fromisoformat(v)
    ms=x['duration_ms']
    if x['finished_utc'] is None:
        if ms is not None or (x['status'],bool(x['recovered_utc'])) not in [('running',False),('interrupted',True)]:raise ValueError()
    elif type(ms)!=int or not 0<=ms<10**12 or x['recovered_utc'] or x['status']=='running':raise ValueError()
    return x
# Экспорт только проверенных полей локального журнала.
def export694():
    p=ROOT/'journal693'/'events.json'
    safe(p)
    events=json.loads(p.read_bytes(),object_pairs_hook=pairs)
    if type(events)!=list or len(events)>300:raise ValueError()
    rows=[]
    for r in events:
        journal_check(r)
        rows.append(dict(r,slot_id=r['service']+':'+r['profile'] if r['profile'] else '',correlation_id=r['id']))
    return dict(version='2.0.0',range='all_retained',count=len(rows),first_utc=rows[0]['started_utc'] if rows else None,last_start_utc=rows[-1]['started_utc'] if rows else None,events=rows)
def desktop694(mode):
    runtime=Path(__file__).resolve().parent/'runtime'
    os.environ['TCL_LIBRARY']=str(runtime/'tcl'/'tcl8.6')
    os.environ['TK_LIBRARY']=str(runtime/'tcl'/'tk8.6')
    import tkinter as tk
    from tkinter import filedialog,messagebox,ttk
    root=tk.Tk();root.withdraw();root.title('Neona · Помощь')
    try:
        if mode=='gui-test':
            ttk.Button(root,text='Test');root.update_idletasks();root.destroy();return
        if mode=='export':
            raw=encode(export694())
            name=filedialog.asksaveasfilename(title='Весь технический журнал · до 300 событий · новый файл',defaultextension='.json',initialfile='Neona-history.json',filetypes=[('JSON','*.json')])
            if name:
                p=Path(name)
                if p.suffix.lower()!='.json' or str(p).startswith('\\\\') or ':' in str(p)[2:]:raise ValueError()
                safe(p)
                with p.open('xb') as f:f.write(raw)
                messagebox.showinfo('Neona','Журнал сохранён локально.')
            return
        key,route=sys.stdin.readline(256).strip().split(' ')
        if not re.fullmatch(ID693,key):raise ValueError()
        def call(action,**kw):
            x=rpc('tools/call',dict(name='browser_ops',arguments=dict(action=action,ticket=key,**kw)))['structuredContent']
            if not x.get('ok') or (x.get('tab_id') or x.get('slot_id'))!=route:raise ValueError()
            return x
        health()
        h=call('status')
        if h['state']!='pending':raise ValueError()
        root.geometry('460x285');root.resizable(False,False);root.deiconify()
        panel=ttk.Frame(root,padding=20);panel.pack(fill='both',expand=True)
        prompt=tk.StringVar(value='Введите частный код от помощника для выбранного запроса.\\nНе вводите пароль сайта или код входа.'.replace('\\n','\n'))
        ttk.Label(panel,text='Передача управления',font=('Segoe UI',15,'bold')).pack(anchor='w')
        ttk.Label(panel,textvariable=prompt,wraplength=416).pack(anchor='w',pady=12)
        field=ttk.Entry(panel,show='•',width=44);field.pack(anchor='w')
        buttons=ttk.Frame(panel);buttons.pack(anchor='w',pady=15)
        accepted={}
        def press(a):
            try:
                if a=='accept':
                    code=field.get().strip();field.delete(0,'end')
                    if not re.fullmatch(ID693,code):raise ValueError()
                    x=call('accept',claim=code)
                    if x['state']!='accepted':raise ValueError()
                    accepted.update(x);field.destroy()
                    prompt.set('Принято. Выполните проверку вручную в выбранной вкладке. Затем нажмите «Продолжить». Доступ до 120 с.')
                    yes.config(text='Продолжить',command=lambda:press('resume'));no.config(text='Отмена',command=lambda:press('cancel'))
                else:
                    x=call(a,lease=accepted['lease'])
                    if x['state']!=('resumed' if a=='resume' else 'cancelled'):raise ValueError()
                    if a=='resume' and not accepted.get('slot_id'):
                        rpc('tools/call',dict(name='browser_action',arguments=dict(action='release',group=accepted['group'],lease=accepted['lease'])))
                    messagebox.showinfo('Neona','Продолжение разрешено. Помощник увидит статус при следующем обращении.' if a=='resume' else 'Запрос отменён.')
                    root.destroy()
            except Exception:prompt.set('Проверьте код, срок запроса и состояние вкладки. Обновите список помощи.')
        yes=ttk.Button(buttons,text='Принять',command=lambda:press('accept'));yes.pack(side='left')
        no=ttk.Button(buttons,text='Закрыть без принятия',command=root.destroy);no.pack(side='left',padx=10)
        root.mainloop()
    except Exception:
        if mode=='gui-test':raise
        messagebox.showerror('Neona','Операция недоступна. Проверьте статус запроса или выберите новое имя файла.')

def scenarios():
    safe(JOBS)
    old=JOBS.read_bytes() if JOBS.exists() else None
    rows=json.loads(old) if old else []
    for i,j in enumerate(rows):print(i,j['tab_id'],j['seconds'],j['enabled'])
    a=input('new / run / enable / disable: ')
    if a=='new':
        t=input('Точный tab_id: ').strip()
        if not re.fullmatch('ordinary:[a-f0-9]{32}:[a-f0-9]{32}',t) or any(j['tab_id']==t for j in rows) or len(rows)>=8:raise ValueError()
        n=int(input('Секунды 0 (вручную), 300, 900, 3600, 86400: '))
        if n not in (0,300,900,3600,86400):raise ValueError()
        j=dict(id=uuid.uuid4().hex,tab_id=t,seconds=n,kind='tab_state',enabled=False);rows.append(j)
    elif a in ('run','enable','disable'):
        j=rows[int(input('Номер: '))]
        if a=='run':
            if j['seconds']!=0:raise ValueError()
            j['id']=uuid.uuid4().hex
        if a=='enable' and not j['seconds']:raise ValueError()
        j['enabled']=a!='disable'
    else:return
    print('Preview · проверка статуса без открытия',j)
    if input('Сохранить? Введите SAVE: ')!='SAVE':return
    ROOT.mkdir(exist_ok=True)
    if old is None:
        with JOBS.open('xb') as f:f.write(encode(rows))
    else:replace(JOBS,old,encode(rows))
if __name__=='__main__':
    if len(sys.argv)==2 and sys.argv[1] in ('export','respond','gui-test'):
        desktop694(sys.argv[1]);sys.exit()
    try:
        a=sys.argv[1] if len(sys.argv)==2 else input('preview / apply / rollback / health / help / jobs: ').strip()
        if a=='connect':
            for client in CLIENTS:
                try:print(client,config(client,'preview'))
                except Exception:print(client,'Недоступно')
            a=input('apply / rollback / health / Enter: ').strip()
        if a=='health':health()
        elif a=='help':assist()
        elif a=='jobs':scenarios()
        elif a in ('apply','rollback'):print(config(input('Code / Code - Insiders: '),a))
        elif a=='preview':
            for client in CLIENTS:
                try:print(client,config(client,a))
                except Exception:print(client,'Недоступно или неподдерживаемый формат')
        else:print('Без изменений')
    except Exception as e:print('Операция не завершена:',type(e).__name__)
    finally:input('Enter — закрыть окно ')
