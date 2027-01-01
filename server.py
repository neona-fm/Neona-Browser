"""Neona Browser MCP HTTP endpoint. Independent Windows WebView2 agent port.
Only loopback listener. No desktop automation and no user credentials in HTTP.
"""
import base64
import tempfile
import ctypes
from ctypes import wintypes
import hashlib
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import json
from pathlib import Path
import re
import socket
import struct
import threading
import time
import uuid
from urllib.parse import urlsplit

PORT=18787
PIPE=r"\\.\pipe\Neona.Browser.Public.v1"
EXPECTED_EXE=Path(__file__).resolve().with_name("NeonaBrowser.exe")
EXPECTED_SHA256=EXPECTED_EXE.with_suffix(".sha256").read_text("ascii").strip()
VERSION="2.0.1"
VERSIONS=("2025-03-26","2025-06-18","2025-11-25")
MODERN="2026-07-28"
MAX_BODY=524288
K=ctypes.WinDLL("kernel32",use_last_error=True)
W=wintypes
K.CreateFileW.argtypes=[W.LPCWSTR,W.DWORD,W.DWORD,ctypes.c_void_p,W.DWORD,W.DWORD,W.HANDLE]
K.CreateFileW.restype=W.HANDLE
K.GetNamedPipeServerProcessId.argtypes=[W.HANDLE,ctypes.POINTER(W.ULONG)]
K.GetNamedPipeServerProcessId.restype=W.BOOL
K.OpenProcess.argtypes=[W.DWORD,W.BOOL,W.DWORD]
K.OpenProcess.restype=W.HANDLE
K.QueryFullProcessImageNameW.argtypes=[W.HANDLE,W.DWORD,W.LPWSTR,ctypes.POINTER(W.DWORD)]
K.QueryFullProcessImageNameW.restype=W.BOOL
K.CloseHandle.argtypes=[W.HANDLE]
K.CloseHandle.restype=W.BOOL
K.ReadFile.argtypes=[W.HANDLE,ctypes.c_void_p,W.DWORD,ctypes.POINTER(W.DWORD),ctypes.c_void_p]
K.ReadFile.restype=W.BOOL
K.WriteFile.argtypes=K.ReadFile.argtypes
K.WriteFile.restype=W.BOOL
K.WaitNamedPipeW.argtypes=[W.LPCWSTR,W.DWORD]
K.WaitNamedPipeW.restype=W.BOOL
INVALID=ctypes.c_void_p(-1).value

def process_path(pid):
    h=K.OpenProcess(0x1000,False,pid)
    if not h:
        raise RuntimeError("Browser not accessible")
    try:
        buf=ctypes.create_unicode_buffer(32768)
        size=W.DWORD(len(buf))
        if not K.QueryFullProcessImageNameW(h,0,buf,ctypes.byref(size)):
            raise RuntimeError("Browser process path unavailable")
        return Path(buf.value).resolve()
    finally:
        K.CloseHandle(h)

def pipe_read(handle,n):
    out=bytearray()
    while len(out)<n:
        b=ctypes.create_string_buffer(n-len(out))
        read=W.DWORD()
        if not K.ReadFile(handle,b,len(b),ctypes.byref(read),None) or not read.value:
            raise RuntimeError("Browser pipe disconnected")
        out.extend(b.raw[:read.value])
    return bytes(out)

_pipe_guard=threading.RLock()
def bridge(command):
    with _pipe_guard:
        return _bridge4(command)
def _bridge4(command):
    # Повтор допустим только до передачи первого байта команды.
    until=time.monotonic()+4.0
    while True:
        handle=K.CreateFileW(PIPE,0xC0000000,0,None,3,0,None)
        if handle and handle!=INVALID:break
        if time.monotonic()>=until:raise RuntimeError('bridge_connect_timeout')
        K.WaitNamedPipeW(PIPE,120)
        time.sleep(0.025)
    try:
        pid=W.ULONG()
        if not K.GetNamedPipeServerProcessId(handle,ctypes.byref(pid)):
            raise RuntimeError("Browser pipe identity unavailable")
        image=process_path(pid.value)
        if image!=EXPECTED_EXE.resolve() or hashlib.sha256(image.read_bytes()).hexdigest()!=EXPECTED_SHA256:
            raise RuntimeError("Wrong browser process")
        raw=json.dumps(command,ensure_ascii=False,separators=(",",":")).encode("utf-8")
        if not 2<=len(raw)<=524288:
            raise ValueError("Invalid browser command")
        packet=struct.pack("<I",len(raw))+raw
        buf=ctypes.create_string_buffer(packet)
        wrote=W.DWORD()
        if not K.WriteFile(handle,buf,len(packet),ctypes.byref(wrote),None) or wrote.value!=len(packet):
            raise RuntimeError("Browser pipe write failed")
        count=struct.unpack("<I",pipe_read(handle,4))[0]
        if count<=0 or count>32768:
            raise RuntimeError("Bad browser response")
        answer=json.loads(pipe_read(handle,count).decode("utf-8"))
        if not isinstance(answer,dict) or answer.get("id")!=command["id"] or type(answer.get("ok")) is not bool:
            raise RuntimeError("Unexpected browser response")
        return answer
    finally:
        K.CloseHandle(handle)

TOOLS={
    "browser_groups":{
        "title":"Neona Browser — группы",
        "description":"List the real local Neona Browser tab groups without activating any window or changing the owner's current tab.",
        "inputSchema":{"type":"object","properties":{},"additionalProperties":False},
        "annotations":{"readOnlyHint":True,"destructiveHint":False,"openWorldHint":False}},
    "browser_tabs":{
        "title":"Neona Browser — вкладки группы",
        "description":"List tabs of any named Neona Browser group or the ungrouped browser tray. No OS mouse or keyboard.",
        "inputSchema":{"type":"object","properties":{"group":{"type":"string","description":"Visible group name or exact group ID."}},"required":["group"],"additionalProperties":False},
        "annotations":{"readOnlyHint":True,"destructiveHint":False,"openWorldHint":False}},
    "browser_open":{
        "title":"Neona Browser — открыть вкладку",
        "description":"Open or reuse an HTTPS website in a named Neona Browser group without changing the selected group or window foreground. This is a real WebView2 tab.",
        "inputSchema":{"type":"object","properties":{"group":{"type":"string","description":"Visible group name or exact group ID; not ungrouped."},"url":{"type":"string","description":"HTTPS page to open."}},"required":["group","url"],"additionalProperties":False},
        "annotations":{"readOnlyHint":False,"destructiveHint":False,"idempotentHint":True,"openWorldHint":True}},
    "browser_read":{
        "title":"Neona Browser — читать открытую вкладку",
        "description":"Read rendered text and visible account UI of any owner WebView2 tab, including tabs opened before the agent connection, without switching the browser foreground. Never reads form values, passwords, cookies or tokens.",
        "inputSchema":{"type":"object","properties":{"tab_id":{"type":"string","description":"Exact tab ID from browser_open."}},"required":["tab_id"],"additionalProperties":False},
        "annotations":{"readOnlyHint":True,"destructiveHint":False,"openWorldHint":True}},
    "browser_account":{
        "title":"Neona Browser — аккаунт вкладки",
        "description":"Read the currently signed-in account identity from the visible ChatGPT profile menu of an existing owner tab. Briefly opens and closes only the in-page account menu; no OS mouse, passwords, cookies or tokens.",
        "inputSchema":{"type":"object","properties":{"tab_id":{"type":"string","description":"Exact tab ID from browser_tabs."}},"required":["tab_id"],"additionalProperties":False},
        "annotations":{"readOnlyHint":False,"destructiveHint":False,"openWorldHint":False}},

    "browser_tab_find":{
        "title":"Neona Browser — поиск элементов обычной вкладки",
        "description":"Find visible buttons, links and editable fields in an exact ordinary owner WebView2 tab, without switching the owner's window.",
        "inputSchema":{"type":"object","properties":{
            "tab_id":{"type":"string"},
            "query":{"type":"string","maxLength":200}
        },"required":["tab_id","query"],"additionalProperties":False},
        "annotations":{"readOnlyHint":True,"destructiveHint":False,"openWorldHint":True}},
    "browser_tab_click":{
        "title":"Neona Browser — нажатие в обычной вкладке",
        "description":"Click exactly one previously found visible element in an exact ordinary owner WebView2 tab, without OS mouse or keyboard.",
        "inputSchema":{"type":"object","properties":{
            "tab_id":{"type":"string"},
            "element_id":{"type":"string"}
        },"required":["tab_id","element_id"],"additionalProperties":False},
        "annotations":{"readOnlyHint":False,"destructiveHint":True,"openWorldHint":True}},
    "browser_tab_type":{
        "title":"Neona Browser — ввод текста в обычной вкладке",
        "description":"Replace the content of a previously found editable field in a selected ordinary WebView2 tab, without submitting.",
        "inputSchema":{"type":"object","properties":{
            "tab_id":{"type":"string"},
            "element_id":{"type":"string"},
            "text":{"type":"string","maxLength":1600}
        },"required":["tab_id","element_id","text"],"additionalProperties":False},
        "annotations":{"readOnlyHint":False,"destructiveHint":False,"openWorldHint":True}},

    "browser_slots":{
        "title":"Neona Browser — слоты «Связи»",
        "description":"List all communication slots by explicit service and profile (work/personal), including state, URL and isolated WebView2 profile, without switching the owner's foreground or selected surface.",
        "inputSchema":{"type":"object","properties":{},"additionalProperties":False},
        "annotations":{"readOnlyHint":True,"destructiveHint":False,"openWorldHint":False}},
    "browser_slot_screenshot":{
        "title":"Neona Browser — снимок рабочего слота",
        "description":"Capture JPEG pixels of an explicitly addressed real WebView2 communication slot without changing desktop focus. Returns an image, not just text. Denies password pages.",
        "inputSchema":{"type":"object","properties":{
            "service":{"type":"string","enum":["telegram","whatsapp","max","vk","instagram"]},
            "profile":{"type":"string","enum":["work","personal"]}
        },"required":["service","profile"],"additionalProperties":False},
        "annotations":{"readOnlyHint":True,"destructiveHint":False,"openWorldHint":True}},
    "browser_slot_read":{
        "title":"Neona Browser — читать слот «Связи»",
        "description":"Read rendered visible text and interactive element descriptors from one explicit communication slot. Requires service and profile, never reads cookies, tokens, passwords or field values, and does not switch the owner's foreground.",
        "inputSchema":{"type":"object","properties":{
            "service":{"type":"string","enum":["telegram","whatsapp","max","vk","instagram"]},
            "profile":{"type":"string","enum":["work","personal"]}
        },"required":["service","profile"],"additionalProperties":False},
        "annotations":{"readOnlyHint":True,"destructiveHint":False,"openWorldHint":True}},
    "browser_slot_find":{
        "title":"Neona Browser — найти элемент в слоте",
        "description":"Telegram Web K: @article returns editor, paragraphs, controls and scheduled messages. @article:message:ID reads one message. VK: @posts or @posts:text or @posts:wall-123_45 returns post URLs and menu element_ids. @viewport reports dimensions. @zoom:85 sets slot zoom (50-200 percent, reset @zoom:100). @media lists numbered images, audio and videos. @seek:N:seconds pauses and seeks. @file:N saves accessible full source up to 32 MiB, @audio:job returns WAV up to 90 seconds from completed media. Use @stories for visible Instagram story circles on home. Use @attachment for JPEG of dominant visible photo or video frame including Instagram stories, @save for image plus verified permanent path (check capture_source, visible_frame is a crop), @visual.screenshot for full view, @downloads for verified paths and status after clicking Download. Find visible interactive elements in one explicit communication slot by text, aria-label, placeholder, title or role. Returns temporary element_id values for click/type.",
        "inputSchema":{"type":"object","properties":{
            "service":{"type":"string","enum":["telegram","whatsapp","max","vk","instagram"]},
            "profile":{"type":"string","enum":["work","personal"]},
            "query":{"type":"string","maxLength":200}
        },"required":["service","profile","query"],"additionalProperties":False},
        "annotations":{"readOnlyHint":True,"destructiveHint":False,"openWorldHint":True}},
    "browser_slot_click":{
        "title":"Neona Browser — нажать элемент в слоте",
        "description":"Telegram slot: @article:new, @article:caret:3 then one image upload, @article:calendar, verify date and use fresh confirm ID, @article:queue. VK post search: after typing use submit_element_id from search field as element_id to press Enter. Instagram: pass a canonical HTTPS post or reel URL as element_id to navigate in the chosen profile. Otherwise click exactly one previously found element in an explicitly addressed communication slot. This can trigger normal website actions, including sending if the selected control is a send button.",
        "inputSchema":{"type":"object","properties":{
            "service":{"type":"string","enum":["telegram","whatsapp","max","vk","instagram"]},
            "profile":{"type":"string","enum":["work","personal"]},
            "element_id":{"type":"string","maxLength":100}
        },"required":["service","profile","element_id"],"additionalProperties":False},
        "annotations":{"readOnlyHint":False,"destructiveHint":True,"openWorldHint":True}},
    "browser_slot_type":{
        "title":"Neona Browser — ввести текст в слоте",
        "description":"Replace text in a found editable element, or in the active editable of a specific communication slot when element_id is omitted or 'active'. Handles modal captions without submitting.",
        "inputSchema":{"type":"object","properties":{
            "service":{"type":"string","enum":["telegram","whatsapp","max","vk","instagram"]},
            "profile":{"type":"string","enum":["work","personal"]},
            "element_id":{"type":"string","maxLength":100},
            "text":{"type":"string","maxLength":4000}
        },"required":["service","profile","text"],"additionalProperties":False},
        "annotations":{"readOnlyHint":False,"destructiveHint":False,"openWorldHint":True}},

    "browser_slot_paste_text":{
        "title":"Neona Browser — вставить длинный текст без потери абзацев",
        "description":"Paste complete Unicode text (including Cyrillic, emoji and blank lines) into the active editable of a specifically addressed communication slot. In-memory chunked transport bypasses the 8 KiB named-pipe command limit. No OS clipboard, keyboard simulation or sending. Returns exact-match verification.",
        "inputSchema":{"type":"object","properties":{
            "service":{"type":"string","enum":["telegram","whatsapp","max","vk","instagram"]},
            "profile":{"type":"string","enum":["work","personal"]},
            "text":{"type":"string","maxLength":50000},
            "element_id":{"type":"string","maxLength":100,"description":"Optional element ID from browser_slot_find. Defaults to active editor."}
        },"required":["service","profile","text"],"additionalProperties":False},
        "annotations":{"readOnlyHint":False,"destructiveHint":False,"openWorldHint":True}},
    "browser_slot_file_upload":{
        "title":"Neona Browser — прикрепить файл в слоте «Связь»",
        "description":"Attach 1–8 existing absolute local files (up to 512 MiB total) to an explicitly selected communication slot via its own WebView2 file input and Chromium DevTools. Does not open native dialogs or send the message. inspect_only=true with paths=[] previews file input candidates without attaching anything. Check actual attachment or processing before sending.",
        "inputSchema":{"type":"object","properties":{
            "service":{"type":"string","enum":["telegram","whatsapp","max","vk","instagram"]},
            "profile":{"type":"string","enum":["work","personal"]},
            "paths":{"oneOf":[{"type":"string"},{"type":"array","items":{"type":"string"},"minItems":0,"maxItems":8}]},
            "inspect_only":{"type":"boolean","description":"Report file input candidates without selecting files."}
        },"required":["service","profile","paths"],"additionalProperties":False},
        "annotations":{"readOnlyHint":False,"destructiveHint":False,"openWorldHint":True}},
}
# Обычные вкладки: отдельная адресация, без выбора профиля мессенджера
def tab_schema(name,desc,props,required,read=False):
    TOOLS["browser_tab_"+name]={"title":"Neona Browser · "+name,"description":desc,
        "inputSchema":{"type":"object","properties":{"tab_id":{"type":"string"},**props},
        "required":["tab_id",*required],"additionalProperties":False},
        "annotations":{"readOnlyHint":read,"destructiveHint":False,"openWorldHint":True}}
tab_schema("screenshot","JPEG видимой области выбранной вкладки без снимка рабочего стола.",{},[],True)
tab_schema("paste_text","Заменить текст в поле из browser_tab_find без отправки, до 262144 байт UTF-8.",
    {"element_id":{"type":"string"},"text":{"type":"string"}},["element_id","text"])
tab_schema("file_upload","Прикрепить 1–8 локальных файлов к обычной вкладке (до 512 МиБ суммарно). Сначала inspect_only=true без paths. Для выбора поля передать element_id из inputs. Сайт может сразу начать загрузку.",
    {"paths":TOOLS["browser_slot_file_upload"]["inputSchema"]["properties"]["paths"],"inspect_only":{"type":"boolean"},"element_id":{"type":"string"}},[])
SERVER_INFO={"name":"neona-browser-real-webview2","version":VERSION}
CAPS={"tools":{"listChanged":True}}


# Команды чтения, работы с вкладками и управления сессиями
from collections import deque
import os
ROOT4=Path(os.environ["LOCALAPPDATA"])/"NeonaBrowserControl"
EXCHANGE=Path.home()/"Downloads"/"NeonaPublicExchange"
LOCK4=threading.RLock()
leases={}
recent=deque(maxlen=80)
READ4="frames opened dialog transfers viewport downloads read search controls links images headings tables errors status wait_text wait_gone wait_element wait_enabled wait_loaded".split()
ACT4="activate_tab download cancel_download feed format insert point_click point_double point_hover point_drag accept_dialog dismiss_dialog cleanup scroll click double hover drag key fill clear check select verify document resource full crop navigate reload back forward close_tab move_tab new_tab create_group rename_group close_group acquire release".split()
for key,actions,desc in [
 ("browser_page",READ4,"Read ordinary tab text in chunks, search, list controls and refs, links, images, tables, errors or wait. offset starts at 0. Use exact tab_id. frames gives frame IDs for frame parameter. viewport returns shot for point actions. transfers tracks downloads. opened gives popup tab. dialog checks JS dialog."),
 ("browser_action",ACT4,"activate_tab selects an already loaded exact named-group tab. Confirm focused then refresh controls. dispatched is never proof of effect. document without ref saves current .pdf up to 8 MiB. Manage named groups and ordinary tabs. Use ref from browser_page, target for drag. group is exact group ID. acquire returns a lease token for exclusive changes. Use browser_tabs first: title, agent_opened (own unadopted temporary provenance), close_reason and next_arguments. A null close_reason permits an attempt; the action still checks the page for active work and unsaved input. Only close own temporary tabs or empty agent groups. Never close owner or unknown tabs. point_click/hover/double/drag need viewport shot and image x,y, plus x2,y2 for drag. download uses link/button ref, cancel_download uses job. format value bold/italic/underline/strikeThrough/undo/redo/insertOrderedList/insertUnorderedList/removeFormat. feed scrolls up to limit steps.")]:
    props={k:{"type":"string"} for k in "tab_id group label url query ref target key value lease agent frame shot job".split()}
    props.update(action={"type":"string","enum":actions},checked={"type":"boolean"})
    for k in ("delta","limit","offset","timeout_ms","x","y","x2","y2"):props[k]={"type":"integer"}
    TOOLS[key]={"description":desc,"inputSchema":{"type":"object","properties":props,"required":["action"],"additionalProperties":False},"annotations":{"readOnlyHint":key=="browser_page","destructiveHint":key=="browser_action","openWorldHint":True}}
TOOLS["browser_diagnostics"]={"description":"Live Neona version, server tool names, leases and recent actions without page data","inputSchema":{"type":"object","properties":{},"additionalProperties":False},"annotations":{"readOnlyHint":True,"openWorldHint":False}}
_vk_lock=threading.Lock()
TOOLS['browser_slot_paste_text']['description']+=' VK: element_id @vk:send:GROUP_ID, text JSON {"text":"...","paths":[],"publish":true}. Open target community first. Never retry an uncertain submission.'
def vk_groups(cmd):
    base=dict(service="vk",profile=cmd["profile"])
    def call(n,**kw):
        name="browser_slot_"+n
        return run628(name,prepare4(name,dict(base,**kw)))
    seen={}
    last=-1
    for attempt in range(10):
        d=call("find",query="@vk:groups")
        if not d.get("selected"):return fail4("select_managed_first")
        for path,title in d["links"]:seen[path]=title
        if d["path"]=="/groups/my_admin" and len(seen)==last:break
        last=len(seen)
        if not call("click",element_id="@vk:more").get("ok"):return fail4("scroll_failed")
        time.sleep(1.7)
    return dict(ok=True,count=len(seen),groups=list(seen.items()),role_verified=False,compare_with_vk_total=True)
VK_HELP=dict(ok=True,version=VERSION,read_only=True,
    dm="Открыть точный диалог: @vk:dm или @vk:dm:PEER_ID. Сверить получателя, message_id и весь текст; click prepare_element_id, подтвердить только delete_for_all=true и выбранное сообщение через confirm_element_id. Отмена: cancel_element_id. Никогда только у себя. Не повторять неопределённую отправку.",
    post_media="find @vk:post-media → posts. @vk:post-media:POST_ID → attachments. @vk:post-file:POST_ID:REF → path. REF привязан к профилю и карточке, 5 минут, 32 MiB. complete=false — часть фото недоступна; downloadable=true — подтверждённый источник. Не публиковать и не писать автору на основании неполных фото. Глобальный @media не использовать для оценки конкретной записи.",
    find="browser_slot_find @vk:GROUP_ID:state — home, admin, dialogs, editor, attachments, busy. @vk:GROUP_ID:comments:POST_ID. @vk:groups — список; @vk:managed / @vk:sync — управляемые.",
    send="Открыть сообщество, проверить home/admin и dialogs=0. browser_slot_paste_text element_id=@vk:send:GROUP_ID, text — JSON строкой.",
    params={"text":"1–3900 символов","paths":["один абсолютный путь Windows PNG/JPG/MP4 или пустой список"],"publish":False},
    flow="Вставка → проверка текста → загрузка → проверка вложения → Далее → сверка. publish=false оставляет предпросмотр. true отправляет. При ошибке проверить step, upload и @posts, не повторять вслепую.")
for _n in ("find","paste_text","click"):
    _spec=TOOLS["browser_slot_"+_n]
    _spec["description"]="VK: browser_slot_find @vk:help, @vk:GROUP_ID:state. browser_slot_paste_text @vk:send:GROUP_ID JSON text, paths, publish=false for preview. "+_spec["description"]

def vk_send(cmd):
    if not _vk_lock.acquire(False):return fail4("vk_busy")
    stage="input"
    sent=False
    trace={}
    info=dict(ok=None,prepared=None,selected=None)
    reason=None
    def stop(code):
        nonlocal reason
        reason=code
        raise ValueError()
    def norm(t):
        import unicodedata
        return unicodedata.normalize("NFC",t.replace("\r\n","\n").replace("\r","\n").replace("\xa0"," ").replace("\ufe0f","")).strip()
    try:
        g=cmd["element_id"].split(":")[-1]
        args=json.loads(cmd["text"])
        if not isinstance(args,dict) or set(args)-{"text","paths","publish"}:raise ValueError()
        msg=args["text"].strip()
        paths=args.get("paths",[])
        if not 1<=len(msg)<=3900 or not isinstance(paths,list) or len(paths)>1 or any(not re.search(r"(?i)\.(jpg|jpeg|png|mp4)$",p) for p in paths):raise ValueError()
        base=dict(service="vk",profile=cmd["profile"])
        def make(n,**kw):return prepare4("browser_slot_"+n,dict(base,**kw))
        if paths:upload=make("file_upload",paths=paths)
        def call(n,**kw):
            d=run628("browser_slot_"+n,make(n,**kw))
            if not d.get("ok"):stop(d.get("error","bridge_error"))
            return d
        prefix="@vk:"+g+":"
        def state():
            d=call("find",query=prefix+"state")
            if not d.get("home"):stop("wrong_group")
            return d
        def button(label):
            a=[x for x in call("find",query=label)["matches"] if x.get("modal") and x.get("text")==label and not x.get("editable")]
            if len(a)!=1:stop("button_not_unique")
            call("click",element_id=a[0]["element_id"])
        # Ожидаем переходы формы, повторяем только чтение.
        def wait_open(label,seconds,predicate):
            nonlocal stage
            stage=label
            start=time.monotonic()
            while True:
                d=state()
                o=d.get("opening",{})
                trace[label]=dict(o,elapsed_ms=int((time.monotonic()-start)*1000))
                if not d.get("admin"):stop("management_missing")
                if predicate(o):return d
                if time.monotonic()-start>=seconds:stop(label+"_timeout")
                time.sleep(.32)
        d=wait_open("create_ready",6,lambda o:o.get("create") or o.get("forms"))
        if d["dialogs"]:stop("dialog_already_open")
        initial=d["opening"]
        if initial.get("expanded")=="true" or initial.get("scoped"):stop("menu_already_open")
        stage="compose"
        call("click",element_id=prefix+"compose")
        d=wait_open("menu_open",8,lambda o:o.get("forms") or o.get("choice") and
                    (o.get("scoped") or not initial.get("choice") or o.get("expanded")=="true"))
        # VK represents the Create menu itself as a dialog. Only skip selecting
        # Post if a genuine editor has already opened; a menu is not a form.
        if d["opening"].get("choice") and not d["opening"].get("editors"):
            stage="post_choice"
            button("Пост")
        elif not d["opening"].get("editors"):
            stop("post_choice_missing")
        d=wait_open("form_open",14,lambda o:o.get("editors") and not o.get("choice"))
        if d["dialogs"]!=1:stop("multiple_dialogs")
        d=wait_open("editor_ready",10,lambda o:o.get("ready"))
        if len(d["editor"])!=1 or d["editor"][0][2]:stop("editor_not_unique_or_not_empty")
        stage="focus"
        if not d["opening"]["focused"]:call("click",element_id=prefix+"focus")
        d=wait_open("editor_focus",4,lambda o:o.get("focused"))
        if len(d["editor"])!=1 or d["editor"][0][2]:stop("editor_changed_before_paste")
        stage="paste"
        call("paste_text",text=msg)
        def editor_ok(d):
            return len(d["editor"])==1 and norm(d["editor"][0][2])==norm(msg)
        for _ in range(6):
            time.sleep(.35)
            d=state()
            if editor_ok(d):break
        else:stop("editor_text_mismatch")
        before={x[0] for x in d["attachments"]}
        isvideo=bool(paths and paths[0].lower().endswith(".mp4"))
        expected=None
        def media_ready(d,ref=None):
            if d.get("busy"):return None
            rows={x[0]:x for x in d["attachments"] if x[0] not in before and (isvideo or x[3]!="VIDEO")}
            if len(rows)!=1:return None
            a=next(iter(rows.values()))
            if expected and abs(a[1]/a[2]/expected-1)>.035:return None
            if ref and a[0]!=ref[0] and not expected and abs(a[1]/a[2]/(ref[1]/ref[2])-1)>.035:return None
            return a
        ref=None
        if paths:
            stage="upload"
            if paths[0].lower().endswith(".png"):
                with open(upload["paths"][0],"rb") as f:head=f.read(24)
                if head[:8]!=b"\x89PNG\r\n\x1a\n":stop("invalid_png")
                w,h=struct.unpack(">II",head[16:24])
                expected=w/h
            u=run628("browser_slot_file_upload",upload)
            info.update(ok=u.get("ok"),prepared=u.get("prepared"),selected=u.get("cdp_selected"))
            if not info["ok"]:stop(u.get("error","file_selection_failed"))
            stage="attachment_before_next"
            end=time.monotonic()+25
            prev=None
            while time.monotonic()<end:
                time.sleep(.65)
                d=state()
                if not editor_ok(d):stop("editor_changed")
                ref=media_ready(d)
                if ref and ref==prev:break
                prev=ref
            else:stop("upload_busy" if d["busy"] else "attachment_missing_or_mismatched")
            info["composition_verified"]=True
        stage="next"
        button("Далее")
        stage="preview"
        def preview_ok(d):
            # VK preview adds whitespace-only blank lines between paragraphs.
            # Compare content and paragraph boundaries, not redundant blank lines.
            def preview_norm(text):
                return re.sub(r"\n(?:[ \t]*\n)+","\n\n",norm(text))
            p=preview_norm(d.get("preview",""))
            return "Опубликовать" in p and ("\n"+preview_norm(msg)+"\n") in ("\n"+p+"\n")
        end=time.monotonic()+16
        while time.monotonic()<end:
            time.sleep(.55)
            d=state()
            if preview_ok(d) and (not paths or media_ready(d,ref)):break
        else:stop("preview_text_mismatch" if not preview_ok(d) else "preview_attachment_missing_or_mismatched")
        if paths:info["preview_verified"]=True
        if args.get("publish") is not True:return dict(ok=True,step=stage,submitted=False,upload=info)
        stage="story_settings"
        call("click",element_id=prefix+"nostory")
        time.sleep(.6)
        def check(label,want):
            rows=[o for o in state()["options"] if o[3].startswith(label)]
            if len(rows)!=1 or rows[0][1] is not want:raise ValueError()
        check("Опубликовать в истории",False)
        stage="submit"
        d=state()
        if not preview_ok(d) or "ошибка" in d["preview"].lower():stop("preview_changed")
        if paths and not media_ready(d,ref):stop("attachment_lost_before_submit")
        if paths and paths[0].lower().endswith(".mp4") and not re.search(r"(?m)^\d+:\d\d$",d["preview"]):raise ValueError()
        sent=True
        call("click",element_id=prefix+"publish")
        time.sleep(2)
        stage="verify_with_posts"
        hits=call("find",query="@posts:"+msg[:70]).get("posts",[])
        hits=[p for p in hits if p.get("post_id","").startswith("-"+g+"_") and msg[:70] in p.get("text","") and "только что" in p["text"]]
        return dict(ok=True,submitted=True,verified=False,step=stage,upload=info,candidate=hits[0]["post_id"] if len(hits)==1 else None)
    except Exception:return dict(ok=False,error=reason or "vk_"+stage+"_failed",error_code=reason or "VK_"+stage.upper(),step=stage,opening=trace,upload=info,submission_uncertain=sent)
    finally:_vk_lock.release()

VK_HELP["scheduling"]="VK: use normal Create → Post/Clip. For date picker find date labels/Изменить час/минуту; close calendar via browser_slot_click @vk:calendar-close, recheck future time, then click scheduling button once. Open exact current community clips via @vk:clips:GROUP_ID only from its own page. If MP4 navigation_expected=true, read upload editor; never retry the upload blindly."
VK_HELP["post_delete"]="Удаление опубликованной записи стены: find @vk:post-delete:-GROUP_POST в открытой управляемой группе. Сверить post_id, url, полный post_text; после явного разрешения click prepare_element_id (открывает только меню). Сверить повторно запись и action; click confirm_element_id ровно один раз. Отмена cancel_element_id. При submitted=true/verified=false или timeout НЕ повторять, проверить стену. Не удаляет предложки или личные сообщения." 
TG_HELP=dict(ok=True,read_only=True,flow="Открой нужный канал, прикрепи один PNG/JPG штатным browser_slot_file_upload; проверь фото и весь текст. Вызови browser_slot_find @tg:state, browser_slot_click @tg:calendar; сверяй свежие controls/time и подтверждай только @tg:confirm:id при явно выбранной дате/времени. @tg:queue — открытие отложенных (click); @tg:state и @article:message:ID — проверка записи. Редактирование отложки: @article:context:ID, найти точный пункт Изменить (не Редактировать, не Изменить время), проверить активный редактор и заголовок Редактирование, вставить полный текст, выбрать кнопку Изменить tag=button (не attach-menu-button), сверить тот же ID и время. Не нажимай обычную отправку и не повторяй неизвестную отправку.",guard="Только выбранный Telegram профиль, фоновые CDP действия, без ОС мыши/клавиатуры.")
TOOLS['browser_slot_find']['description']+=" VK wall deletion: @vk:post-delete:-GROUP_POST; inspect exact target, prepare then confirm only explicit deletion. VK scoped @vk:post-media:POST_ID, @vk:post-file:POST_ID:REF; @vk:dm:PEER_ID. Never use global @media for proposed posts. Telegram обычная отложка: @tg:help, @tg:state."
TOOLS['browser_slot_click']['description']+=" VK wall delete: exact @vk:post-delete-prepare/confirm/cancel IDs; confirm only explicitly authorized target. VK DM: exact prepare/confirm/cancel token from listing; confirm only explicit delete_for_all=true. Telegram обычные посты: @tg:calendar opens native schedule; use fresh @tg:pick/confirm IDs and verify date/time, then @tg:queue. Never immediate send."
def prepare4(name,args):
    if name=="browser_ops":return valid693(args)
    if name not in ("browser_page","browser_action","browser_diagnostics"):
        if not isinstance(args,dict):raise ValueError()
        args=args.copy();token=args.pop("lease",None)
        dot=args.get("tab_id")=="mira:dot"
        if dot:
            if name not in ("browser_read","browser_tab_find","browser_tab_click","browser_tab_paste_text","browser_tab_type","browser_tab_screenshot"):raise ValueError()
            args["tab_id"]="ordinary:"+"0"*32+":"+"0"*32
        x=normalized_args(name,args)
        if dot:x["tab_id"]="mira:dot"
        if token is not None:x["lease"]=token
        return x
    if name=="browser_diagnostics" and args=={}:return dict(op="diagnostics",id=uuid.uuid4().hex)
    props=TOOLS[name]["inputSchema"]["properties"]
    if not isinstance(args,dict) or set(args)-set(props):raise ValueError()
    for k,v in args.items():
        if type(v)!={"string":str,"integer":int,"boolean":bool}[props[k]["type"]] or isinstance(v,str) and len(v)>16000:raise ValueError()
    op=args.get("action")
    if op not in props["action"]["enum"]:raise ValueError()
    if op not in ("cleanup","create_group","rename_group","close_group","new_tab","acquire","release") and not re.fullmatch("ordinary:(?:owner|[a-f0-9]{32}):[a-f0-9]{32}" if name=="browser_page" else "ordinary:[a-f0-9]{32}:[a-f0-9]{32}",args.get("tab_id","")):raise ValueError()
    if op in ("cleanup","rename_group","close_group","new_tab","move_tab","acquire","release") and not re.fullmatch("[a-f0-9]{32}",args.get("group","")):raise ValueError()
    if op in ("create_group","rename_group") and not args.get("label","").strip():raise ValueError()
    if op in ("navigate","new_tab"):
        u=urlsplit(args.get("url",""))
        if u.scheme!="https" or not u.hostname or u.username or u.password:raise ValueError()
    if op in ("search","wait_text","wait_gone") and not args.get("query"):raise ValueError()
    if op.startswith("point_"):
        if not re.fullmatch(r"[a-f0-9]{32}",args.get("shot","")) or not all(0<=args.get(k,-1)<65536 for k in (("x","y","x2","y2") if op=="point_drag" else ("x","y"))):raise ValueError()
    if "frame" in args and not re.fullmatch("[a-f0-9]{32}",args["frame"]):raise ValueError()
    if op in ("fill","select","verify","insert","format") and "value" not in args:raise ValueError()
    if not 0<=args.get("offset",0)<=100000000 or not 1<=args.get("limit",1)<=6000 or abs(args.get("delta",0))>100000:raise ValueError()
    return dict(args,id=uuid.uuid4().hex,op="work4")
def fail4(err):return dict(ok=False,error=err)
def diagnostics4():
    now=time.monotonic()
    active=[dict(group=g,agent='unknown',seconds=int(v[2]-now)) for g,v in list(leases.items()) if v[2]>now]
    return dict(ok=True,version=VERSION,tools=list(TOOLS),active=active,summary=f"MCP {VERSION} · {len(TOOLS)} команд · 127.0.0.1:{PORT}\n"+", ".join(TOOLS)+"\nЗанятые группы "+json.dumps(active,ensure_ascii=False),journal="\n".join(list(recent)[-25:][::-1]))
def folder5(g):
    f=ROOT4/(g+".folder")
    return Path(f.read_text(encoding="utf-8-sig")) if f.exists() else EXCHANGE
def audio57(cmd):
    import shutil,subprocess
    job=cmd["query"].split(":",1)[1]
    if not re.fullmatch("[a-f0-9]{32}",job):return fail4("invalid_job")
    r=bridge(dict(cmd,query="@downloads",id=uuid.uuid4().hex))
    if not r.get("ok"):return r
    item=next((x for x in r.get("jobs",[]) if x.get("id")==job and x.get("state")=="completed"),None)
    if not item:return fail4("completed_job_required")
    p=Path(item["path"])
    folder=Path.home()/"Downloads"/"NeonaBrowser"/(cmd["service"]+"-"+cmd["profile"])
    if p.resolve().parent!=folder or p.suffix.lower() not in (".mp4",".webm",".m4a",".ogg",".mp3",".wav",".mov") or p.stat().st_size>64*1024*1024:return fail4("unsupported_audio_source")
    ff=str(Path(__file__).parent/"VideoLib63"/"ffmpeg.exe")
    if not ff:return fail4("ffmpeg_missing")
    dest=folder/("voice-"+uuid.uuid4().hex+".wav")
    try:
        proc=subprocess.run([ff,"-nostdin","-v","error","-protocol_whitelist","pipe","-format_whitelist","mov,mp4,m4a,3gp,3g2,mj2,matroska,webm,ogg,mp3,wav","-i","pipe:0","-vn","-t","90","-ac","1","-ar","16000","-c:a","pcm_s16le","-n",str(dest)],input=p.read_bytes(),capture_output=True,timeout=12,creationflags=subprocess.CREATE_NO_WINDOW)
        if proc.returncode or not dest.exists() or dest.stat().st_size<120:raise ValueError()
        return dict(ok=True,path=str(dest),source_job=job,bytes=dest.stat().st_size,max_seconds=90,slot_id=r["slot_id"])
    except Exception:
        dest.unlink(missing_ok=True)
        return fail4("audio_decode_failed")

# Восстановленные вкладки. Ждём загрузку вне блокировки записи.
TAB_WRITES = {"browser_tab_click","browser_tab_type","browser_tab_paste_text"}
TAB_READS = {"browser_tab_find","browser_read"}
NOT_READY = {"tab_not_ready","tab_not_loaded","tab_not_initialized"}

def loading628(tid):
    return dict(ok=False, error="tab_loading", state="loading", tab_id=tid,
                retryable=True, retry_after_ms=1000, action_performed=False,
                hint="Вкладка ещё загружается. Повторите запрос через секунду без перезагрузки. Перед вводом или нажатием заново найдите элемент.")

def run628(name,cmd,wait_seconds=10):
    if name=="browser_ops":return ops693(cmd)
    tid=cmd.get("tab_id","")
    op=cmd.get("action","")
    ordinary=tid.startswith("ordinary:")
    write=name in TAB_WRITES
    page=name=="browser_page" and op in {"controls","read","search","links","tables","images","headings","errors","frames","viewport"}
    if not ordinary or not (page or write or name in TAB_READS):
        return once628(name,cmd)
    end=time.monotonic()+wait_seconds
    # Для записи сначала только опрашиваем статус. Действие выполняется максимум один раз.
    probe=write
    while True:
        if probe:
            status=dict(id=uuid.uuid4().hex,op="work4",action="status",tab_id=tid)
            if "lease" in cmd:status["lease"]=cmd["lease"]
            state=dispatch4("browser_page",status)
            if not state.get("ok") and state.get("error") not in NOT_READY:return state
            if state.get("state")=="failed":
                return dict(ok=False,error="tab_load_failed",tab_id=tid,state="failed",
                            last_navigation=state.get("last_navigation"),retryable=False)
            probe=state.get("state")!="loaded"
        if not probe:
            result=once628(name,dict(cmd,id=uuid.uuid4().hex))
            if write:
                if result.get("error") in NOT_READY:return loading628(tid)
                if result.get("error")=="tab_element_not_found":
                    result["hint"]="Элемент устарел. Повторите browser_tab_find и используйте новый element_id."
                return result
            if result.get("error") not in NOT_READY:return result
            probe=True
        remaining=end-time.monotonic()
        if remaining<=0:return loading628(tid)
        time.sleep(min(.25,remaining))

# Telegram Web K: discoverability through tools/list and live results.
ARTICLE_GUIDE46 = ("Telegram Web K: browser_slot_find(query='@article') checks channel, menu, editor, blocks. "
 "browser_slot_click(element_id='@article:attach') lists attachments. @article:new opens Article only when no draft; reuse an open editor. "
 "browser_slot_paste_text(element_id=editor,text=paragraphs) only into empty editor. "
 "Click @article:caret:N or @article:caret:N:OFFSET (paragraph 1-based, UTF-16), then browser_slot_file_upload(paths=[one absolute Windows image path]); "
 "verify figure_index and @article blocks after each image; @article:page:18 for more. "
 "Schedule: click @article:calendar, use fresh pick IDs, browser_slot_type for time, recheck @article, click fresh confirm once. "
 "Check @article:queue then find @article:message:ID. Never retry confirmation or substitute Send. "
 "Immediate publication only on explicit request: find Send/Отправить, click verified button once and verify channel.")
for _tool46 in ('find','click','paste_text','file_upload'):
    _entry46=TOOLS['browser_slot_'+_tool46]
    _entry46['description']=ARTICLE_GUIDE46+' '+_entry46['description']

def discover46(name,cmd,data):
    if cmd.get('service')!='telegram' or name not in ('browser_slot_read','browser_slot_click','browser_slot_find','browser_slot_paste_text','browser_slot_file_upload'):return
    q=cmd.get('query','').strip().casefold()
    item=cmd.get('element_id','')
    target=data.get('result')
    target=target if isinstance(target,dict) else {}
    clip=item=='@article:attach' or target.get('tag')=='attach-menu-button' or target.get('aria','').casefold() in ('прикрепить','attach','add attachment')
    article=q in ('article','статья')
    if article and not data.get('count'):
        data['fallback_hint']="Telegram: browser_slot_find(query='@article') → inspect editor and menu. If no draft, browser_slot_click(element_id='@article:new')."
    if not data.get('ok'):return
    state=data if q=='@article' or 'blocks' in data and 'menu' in data else {}
    for delay in ([.14,.2,.35,.45] if clip else [0]):
        if delay:time.sleep(delay)
        if delay or not state:
            state=bridge(dict(id=uuid.uuid4().hex,op='slot_find',service='telegram',profile=cmd['profile'],query='@article'))
        if state.get('menu') or not clip:break
    if not state.get('ok'):
        data['article_probe_error']=state.get('error','unavailable')
        return
    menu=state.get('menu') or []
    editor=state.get('editor')
    if clip or menu:
        data['menu']=menu
        data['menu_observed']=bool(menu)
    if clip or menu or editor or article or q.startswith('@article') or item.startswith('@article'):
        data['article_hint']=ARTICLE_GUIDE46
        if editor:
            data['article_editor']=editor
            data['article_next']='Existing editor: inspect @article blocks before editing. Do not start a second article.'
        elif clip and not menu:data['article_next']='No menu observed. Recheck @article and channel permissions.'
        if menu:data['menu_hint']='browser_slot_find(query=visible label) then browser_slot_click(element_id=match ID).'

def once628(name,cmd):
    if name in ("browser_action","browser_tab_click","browser_tab_paste_text","browser_tab_file_upload","browser_tab_type","browser_open","browser_slot_click","browser_slot_type","browser_slot_paste_text","browser_slot_file_upload"):
        with LOCK4:return dispatch4(name,cmd)
    return dispatch4(name,cmd)

def dispatch4(name,c):
    if name=="browser_slot_find" and c.get("query","").startswith("@audio:"):return audio57(c)
    op=c.get("action",c["op"])
    if op=="diagnostics":return diagnostics4()
    if "group" in c and c.get("tab_id") and op!="move_tab":return fail4("unexpected_group")
    token=c.pop("lease",None)
    group=c.get("tab_id",":").split(":")[1]
    if name=="browser_tabs" and c.get("group","").strip().casefold() in ("mira","mira:dot","dot",bridge(dict(op="groups",id=uuid.uuid4().hex)).get("dot_title","Dot").casefold()):
        group=c["group"]="mira"
    if c.get("group") and not group:
        group=c["group"]
        if not re.fullmatch("[a-f0-9]{32}|owner",group):
            groups=bridge(dict(op="groups",id=uuid.uuid4().hex)).get("groups",[])
            matches=[x["id"] for x in groups if x["name"].casefold()==group.strip().casefold()]
            if len(matches)!=1:return fail4("group_missing_or_ambiguous")
            group=matches[0];c["group"]=group
    read=op in READ4 or op in ("groups","tabs","read_tab","tab_find","slots","slot_read","slot_find","tab_screenshot","slot_screenshot","full","crop")
    with LOCK4:
        for g in {group,c.get("group","")}:
            if not g:continue
            f=ROOT4/(g+".mode")
            mode=f.read_text().strip() if f.exists() else "0"
            if mode=="2":leases.pop(g,None);return fail4("owner_stopped")
            if mode=="1" and not read:return fail4("owner_read_only")
            if mode=="3" and c.get("paths") and any(not Path(p).resolve().is_relative_to(folder5(g).resolve()) for p in c["paths"]):return fail4("exchange_only")
            l=leases.get(g)
            if l and l[2]<=time.monotonic():leases.pop(g,None);l=None
            if not l:scopes693.pop(g,None)
            if l and not read and g in scopes693 and op!='release' and (op=='acquire' or c.get('tab_id')!=scopes693[g] or op=='move_tab'):return fail4('handoff_scope')
            if token and not l and op!="acquire" and g==group:return fail4("lease_expired")
            if not read:
                expire693()
                if any(h['group']==g and h['state'] in ('pending','accepted') for h in HAND693.values()):return fail4('handoff_waiting')
            if l and not read and token!=l[0]:return fail4("group_busy")
            if l and token==l[0]:leases[g]=(token,l[1],time.monotonic()+120)
        if re.fullmatch("[a-f0-9]{32}|owner",group):
            try:
                who='unknown'
                ROOT4.mkdir(exist_ok=True)
                (ROOT4/(group+'.last')).write_text(who+' · '+str(op)[:26]+' · '+time.strftime('%H:%M:%S'),encoding='utf-8')
            except OSError:pass
        if op=="acquire":
            if group not in {x["id"] for x in bridge(dict(op="groups",id=uuid.uuid4().hex)).get("groups",[])}:return fail4("group_missing")
            t=leases[group][0] if group in leases else uuid.uuid4().hex
            leases[group]=(t,re.sub(r'[^\w .-]','',c.get("agent","AI"))[:40],time.monotonic()+120)
            return dict(ok=True,lease=t,ttl=120)
        if op=="release":
            if not token:return fail4("lease_required")
            leases.pop(group,None);scopes693.pop(group,None);return dict(ok=True)
    if name=="browser_page" and op=="controls":
        d=bridge(c)
        if d.get("ok") and op=="controls" and not d.get("items"):d["hint"]="No match. Shorten query, remove offset, inspect frames or wait_loaded."
        return d
    if op=="feed":
        samples=[];first=None
        for _ in range(min(c.get("limit",3),10)):
            d=bridge(dict(c,id=uuid.uuid4().hex))
            if not d.get("ok"):return d
            if first is None:first=d.get("before")
            samples.append([d.get("y"),d.get("height")])
            if len(samples)>2 and samples[-1]==samples[-2]==samples[-3]:break
            time.sleep(.5)
        return dict(ok=True,positions=samples,changed=samples[0]!=samples[-1] or samples[0][0]!=first)
    if op=="downloads":
        r=bridge(dict(c,id=uuid.uuid4().hex,action="transfers"))
        if r.get("ok"):r["files"]=[dict(name=p.name,bytes=p.stat().st_size,state="completed") for p in list(folder5(group).glob("*")) if p.is_file() and not p.is_symlink() and re.fullmatch(r"(?:image|document)-[a-f0-9]{32}\.\w+",p.name)][:50]
        return r
    if op.startswith("wait_"):
        stop=time.monotonic()+min(20,max(.2,c.get("timeout_ms",5000)/1000))
        while True:
            d=bridge(dict(c,id=uuid.uuid4().hex,action="status" if op=="wait_loaded" else op))
            if d.get("ready") or d.get("state")=="loaded":return d
            if not d.get("ok") and d.get("error")!="tab_not_ready":return d
            if time.monotonic()>=stop:return fail4("wait_timeout")
            time.sleep(.25)
    return paste_unicode_via_bridge(c) if name=="browser_slot_paste_text" else bridge(c)
for k,s in TOOLS.items():
    if k.startswith("browser_tab_") or k in ("browser_read","browser_open","browser_account","browser_tabs"):
        s["inputSchema"]["properties"]["lease"]={"type":"string","description":"Optional active group lease"}

def uniq_json(raw):
    def pairs(xs):
        d={}
        for k,v in xs:
            if k in d:raise ValueError("duplicate key")
            d[k]=v
        return d
    return json.loads(raw,object_pairs_hook=pairs)

class OrdinaryUploadSizeError(ValueError): pass
class SlotUploadSizeError(ValueError): pass

def normalized_args(name,args):
    if not isinstance(args,dict) or name not in TOOLS:
        raise ValueError("Invalid tool")
    if name in {"browser_tab_file_upload","browser_tab_paste_text","browser_tab_screenshot"}:
        tid=args.get("tab_id")
        if not isinstance(tid,str) or not re.fullmatch(r"ordinary:[a-f0-9]{32}:[a-f0-9]{32}",tid):
            raise ValueError("Invalid tab")
        schema=TOOLS[name]["inputSchema"]
        if set(args)-set(schema["properties"]) or set(schema["required"])-set(args):
            raise ValueError("Invalid tab fields")
        out={"id":uuid.uuid4().hex,"op":name[8:],"tab_id":tid}
        if name=="browser_tab_screenshot":return out
        eid=args.get("element_id","")
        if not isinstance(eid,str):raise ValueError("Invalid element")
        if name=="browser_tab_paste_text":
            if not re.fullmatch(r"neona-tab-[a-f0-9]{10}-[0-9]{1,2}",eid):raise ValueError("Invalid element")
            val=args["text"]
            if not isinstance(val,str) or len(val.encode("utf-8"))>262144:raise ValueError("Invalid text")
            return dict(out,element_id=eid,text=val.replace("\r\n","\n").replace("\r","\n"))
        if eid and not re.fullmatch(r"nbfile-[0-9a-f]{32}-[0-9]{1,2}",eid):raise ValueError("Invalid input")
        if "inspect_only" in args and type(args["inspect_only"]) is not bool:
            raise ValueError("Invalid inspect flag")
        paths=args.get("paths",[]) if isinstance(args.get("paths",[]),list) else [args["paths"]]
        if (not args.get("inspect_only") and len(paths)<1) or len(paths)>8:
            raise ValueError("Invalid file count")
        total=0
        import ntpath
        resolved=[]
        for path in paths:
            if not isinstance(path,str) or not path or len(path)>1024:
                raise ValueError("Invalid file path")
            if not re.fullmatch(r"[a-zA-Z]:[\\/].+",path) or not ntpath.isabs(path) or path.startswith(("\\\\","//")):
                raise ValueError("Local absolute Windows file path required")
            f=Path(path)
            if not f.is_file() or f.is_symlink():
                raise ValueError("File missing or link")
            n=f.stat().st_size
            if n<=0 or n>536870912:
                raise OrdinaryUploadSizeError("Ordinary tab file must be nonempty and at most 512 MiB")
            total+=n
            if total>536870912:
                raise OrdinaryUploadSizeError("Ordinary tab upload total exceeds 512 MiB")
            resolved.append(str(f.resolve()))
        return dict(out,element_id=eid,paths=resolved,inspect_only=args.get("inspect_only",False))
    if name in {"browser_tab_find","browser_tab_click","browser_tab_type"}:
        required={"browser_tab_find":{"tab_id","query"},"browser_tab_click":{"tab_id","element_id"},"browser_tab_type":{"tab_id","element_id","text"}}[name]
        if set(args)!=required or not all(isinstance(v,str) for v in args.values()):
            raise ValueError("Invalid ordinary tab fields")
        if not re.fullmatch(r"ordinary:(?:owner|[a-f0-9]{32}):[a-f0-9]{32}" if name=="browser_tab_find" else r"ordinary:[a-f0-9]{32}:[a-f0-9]{32}",args["tab_id"]):
            raise ValueError("Invalid owner tab")
        if name=="browser_tab_find" and not (0<len(args["query"])<=200 and args["query"].strip()):
            raise ValueError("Invalid query")
        if name!="browser_tab_find" and not re.fullmatch(r"neona-tab-[a-f0-9]{10}-[0-9]{1,2}",args["element_id"]):
            raise ValueError("Invalid ordinary element")
        if name=="browser_tab_type" and len(args["text"])>1600:
            raise ValueError("Invalid ordinary text length")
        ops={"browser_tab_find":"tab_find","browser_tab_click":"tab_click","browser_tab_type":"tab_type"}
        return {"id":uuid.uuid4().hex,"op":ops[name],**args}
    if name=="browser_slot_file_upload":
        if set(args) not in ({"service","profile","paths"},{"service","profile","paths","inspect_only"}):
            raise ValueError("Invalid upload arguments")
        if args["service"] not in {"telegram","whatsapp","max","vk","instagram"}:
            raise ValueError("Invalid service")
        if args["profile"] not in {"work","personal"}:
            raise ValueError("Invalid profile")
        if "inspect_only" in args and type(args["inspect_only"]) is not bool:
            raise ValueError("Invalid inspect flag")
        paths=args["paths"] if isinstance(args["paths"],list) else [args["paths"]]
        if (not args.get("inspect_only") and len(paths)<1) or len(paths)>8:
            raise ValueError("Invalid file count")
        total=0
        import ntpath
        resolved=[]
        for path in paths:
            if not isinstance(path,str) or not path or len(path)>1024:
                raise ValueError("Invalid file path")
            if not ntpath.isabs(path) or path.startswith(("\\\\","//")):
                raise ValueError("Local absolute Windows file path required")
            f=Path(path)
            if not f.is_file() or f.is_symlink():
                raise ValueError("File missing or link")
            n=f.stat().st_size
            if n<=0 or n>536870912:
                raise SlotUploadSizeError("Messenger slot file must be nonempty and at most 512 MiB")
            total+=n
            if total>536870912:
                raise SlotUploadSizeError("Messenger slot upload total exceeds 512 MiB")
            resolved.append(str(f.resolve()))
        return {"id":uuid.uuid4().hex,"op":"slot_file_upload",
                "service":args["service"],"profile":args["profile"],
                "paths":resolved,"inspect_only":args.get("inspect_only",False)}
    if name=="browser_slot_paste_text":
        if set(args) not in ({"service","profile","text"},{"service","profile","text","element_id"}):
            raise ValueError("Invalid paste arguments")
        if args["service"] not in {"telegram","whatsapp","max","vk","instagram"}:
            raise ValueError("Invalid service")
        if args["profile"] not in {"work","personal"}:
            raise ValueError("Invalid profile")
        if not isinstance(args["text"],str) or len(args["text"])>50000:
            raise ValueError("Invalid text length")
        if len(args["text"].encode("utf-8"))>524288:
            raise ValueError("Paste UTF8 payload exceeds limit")
        eid=args.get("element_id","active")
        if not isinstance(eid,str) or not (eid in ("active","active_editable") or args["service"]=="vk" and re.fullmatch(r"@vk:send:[1-9][0-9]{0,15}",eid) or re.fullmatch(r"neona-[a-f0-9]{10}-[0-9]+",eid)):
            raise ValueError("Invalid editable identifier")
        return {"id":uuid.uuid4().hex,"op":"slot_paste_text",
                "service":args["service"],"profile":args["profile"],
                "element_id":eid,"text":args["text"]}
    if name=="browser_slot_type":
        allowed={"service","profile","element_id","text"}
        if not isinstance(args,dict) or not {"service","profile","text"}.issubset(args) or not set(args).issubset(allowed):
            raise ValueError("Invalid text arguments")
        if args["service"] not in {"telegram","whatsapp","max","vk","instagram"}:
            raise ValueError("Invalid service")
        if args["profile"] not in {"work","personal"}:
            raise ValueError("Invalid profile")
        if not isinstance(args["text"],str) or len(args["text"])>4000:
            raise ValueError("Invalid text")
        eid=args.get("element_id","active")
        if not isinstance(eid,str) or not (eid in {"active","active_editable"} or re.fullmatch(r"neona-[a-f0-9]{10}-[0-9]+",eid)):
            raise ValueError("Invalid editable identifier")
        return {"id":uuid.uuid4().hex,"op":"slot_type","service":args["service"],
                "profile":args["profile"],"element_id":eid,"text":args["text"]}
    schema=TOOLS[name]["inputSchema"]
    required=set(schema.get("required",[]))
    if set(args)!=required:
        raise ValueError("Invalid args")
    for k,value in args.items():
        if not isinstance(value,str):
            raise ValueError("Invalid argument")
        if k!="text" and not value.strip():
            raise ValueError("Invalid argument")
        if len(value)>4000:
            raise ValueError("Invalid argument")
    if name=="browser_open":
        u=urlsplit(args["url"])
        if u.scheme!="https" or not u.hostname or u.username or u.password:
            raise ValueError("Invalid HTTPS target")
    if name in ("browser_tabs","browser_open") and len(args["group"])>100:
        raise ValueError("Invalid group")
    if name in ("browser_read","browser_account"):
        if not re.fullmatch(r"ordinary:(?:owner|[a-f0-9]{32}):[a-f0-9]{32}",args["tab_id"]):
            raise ValueError("Invalid tab")
    slot_tools={"browser_slot_read","browser_slot_find","browser_slot_click","browser_slot_type","browser_slot_screenshot"}
    if name in slot_tools:
        if args["service"] not in {"telegram","whatsapp","max","vk","instagram"}:
            raise ValueError("Invalid service")
        if args["profile"] not in {"work","personal"}:
            raise ValueError("Invalid profile")
    if name=="browser_slot_find" and len(args["query"])>200:
        raise ValueError("Invalid query")
    if name in ("browser_slot_click","browser_slot_type"):
        if not (name=="browser_slot_click" and args["service"]=="telegram" and re.fullmatch(r"(?:@article:(?:(?:context|delete):[0-9]{1,22}|attach|new|schedule|calendar|queue|caret:[0-9]{1,4}(?::[0-9]{1,6})?|pick:[0-9a-f]{12}|confirm:[0-9a-f]{12})|@tg:(?:calendar|queue|(?:pick|confirm):[0-9a-f]{12}))",args["element_id"])) and not (name=="browser_slot_click" and args["service"]=="vk" and re.fullmatch(r"(?:@enter:neona-[a-f0-9]{10}-[0-9]+|@vk:calendar-close|@vk:open:[1-9][0-9]{0,15}|@vk:clips:[1-9][0-9]{0,15}|@vk:post-delete-(?:prepare|confirm|cancel):-[1-9][0-9]{0,15}_[1-9][0-9]{0,15}:[a-f0-9]{24}|@vk:dm-(?:prepare|confirm|cancel):[1-9][0-9]{0,15}:[1-9][0-9]{0,15}:[a-f0-9]{24}|@vk:(?:sync|managed|more|[1-9][0-9]{0,15}:(?:focus|nostory|compose|post|publish|(?:delete|pin):[1-9][0-9]{0,15}|remove:[1-9][0-9]{0,15}:[1-9][0-9]{0,15})))",args["element_id"])) and not (name=="browser_slot_click" and args["service"]=="instagram" and re.fullmatch(r"https://(?:www[.])?instagram[.]com/(?:p|reel|tv)/[A-Za-z0-9_-]{1,48}/?",args["element_id"])) and not re.fullmatch(r"neona-[a-f0-9]{10}-[0-9]+",args["element_id"]):
            raise ValueError("Invalid element")
    if name=="browser_slot_type" and len(args["text"])>4000:
        raise ValueError("Invalid text")
    operations={
        "browser_groups":"groups",
        "browser_tabs":"tabs",
        "browser_open":"open_tab",
        "browser_read":"read_tab",
        "browser_account":"account_tab",
        "browser_slots":"slots",
        "browser_slot_read":"slot_read",
        "browser_slot_screenshot":"slot_screenshot",
        "browser_slot_find":"slot_find",
        "browser_slot_click":"slot_click",
        "browser_slot_type":"slot_type"
    }
    cmd={"id":uuid.uuid4().hex,"op":operations[name]}
    cmd.update(args)
    return cmd

def paste_unicode_via_bridge(command):
    with _pipe_guard:
        return paste63(command)
def paste63(command):
    """Submit one MCP text through the existing same-user named pipe in-memory chunks.
    Every individual bridge packet stays below the 8 KiB command ceiling.
    """
    raw=command["text"].encode("utf-8")
    token=uuid.uuid4().hex
    meta={"transfer":token,"service":command["service"],"profile":command["profile"]}
    seq=0
    try:
        phase="begin"
        started=bridge({"id":uuid.uuid4().hex,"op":"paste_begin",
                        **meta,"element_id":command["element_id"],
                        "utf8_bytes":len(raw),"sha256":hashlib.sha256(raw).hexdigest()})
        if not started.get("ok"):
            return {"id":command["id"],"ok":False,"error":started.get("error","paste_begin_failed")}
        content=command["text"]
        for offset in range(0,len(content),570):
            phase="chunk"
            piece=content[offset:offset+570]
            result=bridge({"id":uuid.uuid4().hex,"op":"paste_chunk",
                           "transfer":token,"seq":seq,"text":piece})
            if not result.get("ok"):
                return {"id":command["id"],"ok":False,
                        "error":result.get("error","paste_chunk_failed"),"chunk":seq}
            seq+=1
        phase="commit"
        result=bridge({"id":uuid.uuid4().hex,"op":"paste_commit",**meta})
        result["id"]=command["id"]
        result["chunks"]=seq
        return result
    except Exception as exc:
        return dict(ok=False,id=command["id"],error="paste_"+phase+"_failed",reason="connect_timeout" if str(exc)=="bridge_connect_timeout" else type(exc).__name__,check_editor_before_retry=phase=="commit")
    finally:
        # Cleanup is idempotent and only affects the in-memory transfer token.
        try:
            bridge({"id":uuid.uuid4().hex,"op":"paste_abort","transfer":token})
        except Exception:
            pass


# VK publishing contract: visible agent guidance, no implicit account switching.
VK_ROUTE_HINT671 = ("VK community publishing and scheduling: use the messenger block, not ordinary tabs. "
    "Choose the explicitly requested profile work/personal; browser_slot_read(service='vk',profile=...). "
    "Use browser_slot_read/find/click/file_upload/paste_text; @vk:help gives the full route. "
    "Do not switch profiles or leave an existing draft; verify group/admin and queue. "
    "Ordinary tabs are for reading unless the owner explicitly requests that route.")
def vk_group_url671(value):
    try:
        u=urlsplit(value or "")
        if u.scheme!="https" or u.hostname not in ("vk.ru","vk.com","www.vk.ru","www.vk.com") or u.username or u.password:return None
        m=re.fullmatch(r"/(?:club|public|wall-)([1-9][0-9]{0,15})/?",u.path)
        return m.group(1) if m else ""
    except ValueError:return None
def vk_clip_processing671(text,url):
    try:
        u=urlsplit(url or "")
        if u.scheme!="https" or u.hostname not in ("vk.ru","vk.com","www.vk.ru","www.vk.com") or u.username or u.password:return None
        m=re.fullmatch(r"/clips/upload-([1-9][0-9]{0,15})/?",u.path)
        if not m:return None
        t=str(text or "")
        if "Публикация клипа" not in t:return None
        ready="Клип загружен и обработан" in t
        p=re.search(r"Загружено\s*(\d{1,3})\s*%",t)
        clip=re.search(r"https://(?:www\.)?vk\.(?:ru|com)/clip-"+m.group(1)+r"_[0-9]+",t)
        return dict(state="processed" if ready else "processing",ready=ready,progress=int(p.group(1)) if p else None,
                    clip_url=clip.group(0) if clip else None,retry_safe=False,scheduled=False,
                    next="Verify the exact date/time; close the calendar separately; then schedule once and inspect the queue." if ready else
                         "File selection or clip ID is NOT completed upload. Wait and read this same slot periodically; processing may take several minutes. Never re-upload just because progress is 0%.")
    except ValueError:return None
for _n671 in ("browser_open","browser_page","browser_tab_file_upload"):
    TOOLS[_n671]["description"] += " " + VK_ROUTE_HINT671
for _n671 in ("browser_slot_read","browser_slot_find","browser_slot_click","browser_slot_file_upload"):
    TOOLS[_n671]["description"] += " VK: open exact numeric community in selected slot via browser_slot_click element_id=@vk:open:GROUP_ID. Read state; do not use ordinary tabs for new VK publishing. For clips, wait until 'Клип загружен и обработан'; never duplicate upload on timeout."
VK_HELP["route"]=VK_ROUTE_HINT671
VK_HELP["open_group"]="browser_slot_click(service='vk',profile=explicit,element_id='@vk:open:GROUP_ID'), then read exact group and management. Existing drafts block navigation."
VK_HELP["video_state"]="browser_slot_read returns vk_clip_processing: processing/processed. 0% is pending, not failed. Clip ID is not a scheduled clip. Wait on this slot; check final queue and avoid re-upload."
def enrich_vk671(name,cmd,data):
    if not isinstance(data,dict):return
    if name=="browser_open":
        group=vk_group_url671(cmd.get("url"))
        if group is not None:
            data["vk_slot_route_hint"]=VK_ROUTE_HINT671
            if group:
                data["vk_managed_group"]=group
                data["next_vk_slot_click"]={"service":"vk","element_id":"@vk:open:"+group,"profile_required":"explicit work or personal"}
    elif name=="browser_read" and data.get("host") in ("vk.ru","vk.com","www.vk.ru","www.vk.com"):
        data["vk_slot_route_hint"]=VK_ROUTE_HINT671
    elif name=="browser_slot_read" and cmd.get("service")=="vk":
        state=vk_clip_processing671(data.get("visible_text"),data.get("url"))
        if state is not None:data["vk_clip_processing"]=state

for _n672 in ("browser_open","browser_page","browser_action","browser_read","browser_tab_find","browser_tab_click","browser_tab_file_upload"):
    TOOLS[_n672]["description"] += " Owner may enable messenger-only mode for VK, Instagram, Telegram, WhatsApp. If ordinary_messenger_only, use browser_slot_* with selected service and explicit work/personal; never retry the ordinary tab. Only owner checkbox can disable it."
# MCP 1.2.1: recovery hints for a timed-out slot or a UI transition after selection.
# Preserve the original outcome and never synthesize success or replay a write.
def enrich_recovery675(name,cmd,data):
    if not isinstance(data,dict) or data.get("ok") is not False:
        return
    service,profile=cmd.get("service"),cmd.get("profile")
    if service not in ("vk","telegram","whatsapp","instagram","max") or profile not in ("personal","work") or not name.startswith("browser_slot_"):
        return
    err=data.get("error")
    changed=err=="slot_changed_after_upload" and name=="browser_slot_file_upload"
    if err!="browser_timeout_no_retry" and not changed:
        return
    data.update(retry_safe=False,read_only_recovery=True,next_tool="browser_slot_read",
                next_arguments={"service":service,"profile":profile},
                recovery_delay_seconds=3,max_read_attempts=3)
    guide="Подожди 3 секунды и вызови browser_slot_read с указанными next_arguments (тот же сервис и профиль). Если страница ещё загружается, повтори только чтение до 3 раз с паузой. Не открывай обычную вкладку и не переключай аккаунт. "
    if changed:
        data["upload_verified"]=False
        if data.get("cdp_selected") is True:
            data["recovery_state"]="selection_dispatched_unverified"
            intro="Файл уже выбран и передан браузеру; после этого интерфейс изменился. Приём/обработка на сайте ещё не подтверждены. НЕ загружай файл второй раз. "
        else:
            data["recovery_state"]="action_outcome_unknown"
            intro="После попытки выбора файла интерфейс изменился; результат неизвестен. НЕ загружай файл второй раз. "
        if service=="vk" and any(isinstance(x,str) and x.lower().endswith(".mp4") for x in data.get("file_names",[])):
            tail="Проверь, что это исходное сообщество/редактор, видны нужный файл или превью и статус «Клип загружен и обработан» (для клипа) либо готовое видео (для поста). Только после подтверждения продолжи настройку даты и очереди. Если результат не подтверждён, остановись и сообщи точный статус; не добавляй дубль."
        else:
            tail="Проверь исходный чат/редактор и наличие нужного вложения. Продолжай только после подтверждения; если результат неясен, остановись, не создавай дубль."
    elif name=="browser_slot_read" or (name=="browser_slot_file_upload" and cmd.get("inspect_only") is True):
        data["recovery_state"]="read_incomplete"
        intro="Не дождались ответа при чтении; это не подтверждает сбой сайта или потерю авторизации. "
        tail="После успешного чтения проверь нужный чат/группу и продолжай. Если три чтения не помогли, сообщи точный блокер."
    else:
        data["recovery_state"]="action_outcome_unknown"
        intro="Операция могла уже выполниться, но ответ не получен за 12 секунд. НЕ повторяй нажатие, загрузку, отправку или удаление вслепую. "
        tail="Сверь текущий редактор, вложение и очередь/результат. Продолжай только с подтверждённого состояния. Если исход неясен, остановись и сообщи точный блокер."
    data["hint"]=intro+guide+tail
    data["next"]=data["hint"]

VK_HELP["recovery"]="Если browser_timeout_no_retry или slot_changed_after_upload: выполните next_tool с next_arguments. После таймаута НЕ повторять изменения; после выбора файла НЕ загружать повторно; читать тот же слот, проверять текущий редактор, обработку и очередь."
for _n675 in ("browser_slot_read","browser_slot_click","browser_slot_file_upload","browser_slot_find","browser_slot_type","browser_slot_paste_text"):
    TOOLS[_n675]["description"]+=" For browser_timeout_no_retry or slot_changed_after_upload follow next_tool/next_arguments; never replay an uncertain write or attachment."

class Endpoint(ThreadingHTTPServer):
    daemon_threads=True
    allow_reuse_address=False
    def server_bind(self):
        if hasattr(socket,"SO_EXCLUSIVEADDRUSE"):
            self.socket.setsockopt(socket.SOL_SOCKET,socket.SO_EXCLUSIVEADDRUSE,1)
        super().server_bind()
    def handle_error(self,request,address):
        pass


# Metadata-only MCP activity monitor, local to the loopback server.
from datetime import datetime, timezone
MCP_MONITOR_LOCK=threading.RLock()
MCP_MONITOR_LIMIT=300
MCP_MONITOR_RUNS={}
MCP_MONITOR_ORDER=deque()
MCP_MONITOR_GROUPS={}
MCP_MONITOR_ACTIONS=set(READ4+ACT4)
MCP_MONITOR_SERVICES={"telegram","whatsapp","max","vk","instagram"}
MCP_MONITOR_KNOWN_HOSTS={"chatgpt.com","vk.ru","vk.com","web.telegram.org","web.whatsapp.com","web.max.ru","instagram.com","pinterest.com","github.com","drive.google.com","docs.google.com"}
def mcp_monitor_time():
    return datetime.now(timezone.utc).isoformat(timespec="milliseconds")
def mcp_monitor_group(args):
    g=args.get("group","")
    tid=args.get("tab_id","")
    if not g and isinstance(tid,str):
        if tid=="mira:dot":g="mira"
        elif re.fullmatch(r"ordinary:(?:owner|[a-f0-9]{32}):[a-f0-9]{32}",tid):g=tid.split(":")[1]
    if not isinstance(g,str):return ""
    if g=="owner":return "Без группы"
    if g=="mira":return "Dot"
    if g in MCP_MONITOR_GROUPS:return MCP_MONITOR_GROUPS[g]
    if g and not re.fullmatch(r"[a-f0-9]{32}",g):
        return g if g in MCP_MONITOR_GROUPS.values() else "Именованная группа"
    return "Группа не определена" if g else ""
def mcp_monitor_begin(name,args):
    if not isinstance(name,str) or name not in TOOLS or name=="browser_diagnostics":return None
    if not isinstance(args,dict):args={}
    with MCP_MONITOR_LOCK:
        action=args.get("action")
        action=action if isinstance(action,str) and action in MCP_MONITOR_ACTIONS else ""
        service=args.get("service");service=service if isinstance(service,str) and service in MCP_MONITOR_SERVICES else ""
        profile=args.get("profile");profile=profile if service and profile in ("work","personal") else ""
        route=mcp_monitor_group(args)
        if name=='browser_ops' and isinstance(args.get('slot_id'),str) and re.fullmatch('(vk|max|telegram|whatsapp|instagram):(personal|work)',args['slot_id']):service,profile=args['slot_id'].split(':')
        if name=='browser_ops' and action in ('accept','resume','cancel','status') and isinstance(args.get('ticket'),str):
            h=HAND693.get(args['ticket'],{})
            args=dict(args,tab_id=h.get('tab_id',''))
            if h.get('slot_id'):service,profile=h['slot_id'].split(':')
        host=""
        try:
            h=urlsplit(args.get("url","")).hostname
            if h in MCP_MONITOR_KNOWN_HOSTS:host=h
        except (ValueError,TypeError,AttributeError):pass
        run=uuid.uuid4().hex; now=time.monotonic()
        MCP_MONITOR_RUNS[run]={"id":run,**meta693(args),"started_utc":mcp_monitor_time(),"finished_utc":None,
          "tool":name,"action":action,"group":route,"service":service,"profile":profile,"slot_id":service+":"+profile if service and profile else "",
          "host":host,"status":"running","duration_ms":None,"_started":now}
        MCP_MONITOR_ORDER.append(run)
        while len(MCP_MONITOR_ORDER)>MCP_MONITOR_LIMIT:
            MCP_MONITOR_RUNS.pop(MCP_MONITOR_ORDER.popleft(),None)
        journal_save()
        return run
def mcp_monitor_finish(run,status,data=None):
    if not run:return
    with MCP_MONITOR_LOCK:
        row=MCP_MONITOR_RUNS.get(run)
        if not row or row["status"]!="running":return
        if isinstance(data,dict):
            if row["tool"]=="browser_groups" and data.get("ok"):
                for g in data.get("groups",[]):
                    if isinstance(g,dict) and isinstance(g.get("id"),str) and isinstance(g.get("name"),str):
                        MCP_MONITOR_GROUPS[g["id"]]=g["name"][:80]
            host=data.get("host")
            if isinstance(host,str) and host in MCP_MONITOR_KNOWN_HOSTS:row["host"]=host
        if isinstance(data,dict):
            code=data.get('error')
            if isinstance(code,str) and code in SAFE_ERRORS:row['error']=code
            elif data.get('dispatched') is True and data.get('verified') is False:row['error']='dispatch_not_confirmed'
            elif status!='ok':row['error']='failed'
            if not row['tab_id'] and isinstance(data.get('tab_id'),str) and re.fullmatch(TAB693,data['tab_id']):
                row['tab_id']=data['tab_id'];row['group_id']=row['tab_id'].split(':')[1]
        row.update(status=status if status in ("ok","error","invalid","interrupted") else "error",
                   finished_utc=mcp_monitor_time(),duration_ms=max(0,round((time.monotonic()-row["_started"])*1000)))
        journal_save()
def mcp_monitor_snapshot():
    with MCP_MONITOR_LOCK:
        rows=[{k:v for k,v in MCP_MONITOR_RUNS[r].items() if not k.startswith("_")} for r in reversed(MCP_MONITOR_ORDER) if r in MCP_MONITOR_RUNS]
    waits=[];reserved=[];transfers=[]
    if LOCK4.acquire(blocking=False):
        try:
            expire693()
            now=time.monotonic()
            for h in HAND693.values():
                if h['state'] not in ('accepted','pending'):
                    transfers.append(dict(route=h['tab_id'] or h.get('slot_id'),state='expired' if h.get('expired') else h['state'],stamp=h['updated']))
                    continue
                route=h['tab_id'] or h.get('slot_id')
                waits.append(dict(ticket=h['ticket'],tab_id=route,route=route,state=h['state'],reason=h['reason'],kind='waiting',stamp=h['updated'],ttl=max(0,int(h['_until']-now))))
            for g,(token,_,until) in list(leases.items()):
                if until>now and g not in [h['group'] for h in HAND693.values() if h['state'] in ('pending','accepted')] and re.fullmatch(ID693,g) and allowed693(g):
                    reserved.append(dict(route=scopes693.get(g,g),kind='reserved',ttl=int(until-now)))
        finally:LOCK4.release()
    return {"journal":journal_state,"waiting":waits,"reserved":reserved,"transfers":transfers[::-1],"version":VERSION,"observed_utc":mcp_monitor_time(),"events":rows,"running":sum(r["status"]=="running" for r in rows),"scope":"Only MCP tool calls; not user browser activity. A successful tool call is not a verified publication."}

MCP_MONITOR_HTML='<!doctype html><html lang="ru"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Активность</title><style>\n*{box-sizing:border-box}body{background:#f3f6fb;color:#172840;font:15px \'Segoe UI\',sans-serif;margin:0;padding:22px}main{max-width:1140px;margin:auto}h1{font-size:24px;margin:0}p,small,time{color:#52637b}p{margin:6px 0 16px}nav{display:grid;grid-template-columns:repeat(auto-fit,minmax(135px,1fr));gap:9px;margin:16px 0}button,article,details{background:white;border:1px solid #dfe6ef;border-radius:12px;padding:13px;text-align:left;font:inherit;color:inherit;overflow-wrap:anywhere}button,summary{cursor:pointer}button[aria-pressed=true],button:hover{border-color:#406bc2;background:#eaf1ff}strong{display:block;font-size:25px}article,details{margin:9px 0}summary{list-style:none}summary:before{content:\'＋\';float:left;margin-right:8px}details[open] summary:before{content:\'−\'}section{display:grid;grid-template-columns:minmax(0,1.25fr) minmax(0,1fr) auto;gap:12px;align-items:center}small,time{display:block;font-size:13px;margin-top:4px}em{border-radius:8px;padding:5px 9px;font:600 13px \'Segoe UI\';background:#ecf1f8;color:#375277} .active{background:#d5f6ed;color:#005c4b}.bad{background:#ffe6e6;color:#942937}.verify{background:#fff0c9;color:#744900;max-width:200px}.help{background:#ffefbf;color:#805200}.recent{background:#e4eeff;color:#2556a5}li{padding:9px 0;border-top:1px solid #edf0f6}ol{margin:10px 0 0;padding-left:28px}#note{font-weight:600} @media(max-width:700px){section{grid-template-columns:1fr}body{padding:12px}em{justify-self:start}}\n</style><main><h1>Активность помощников</h1><p>Группа показывает место работы. Личность помощника не подтверждена.</p><div id="note"></div><nav></nav><div id="requests"></div><div id="list"></div></main><script>\nconst words={opened:\'Проверка открытых страниц\',dialog:\'Проверка диалога\',transfers:\'Проверка передачи файлов\',viewport:\'Проверка области просмотра\',downloads:\'Проверка загрузок\',errors:\'Проверка ошибок\',cancel_download:\'Отмена загрузки\',feed:\'Просмотр ленты\',format:\'Форматирование\',insert:\'Вставка\',point_double:\'Двойное нажатие\',point_hover:\'Наведение\',point_drag:\'Перетаскивание\',accept_dialog:\'Подтверждение диалога\',dismiss_dialog:\'Закрытие диалога\',cleanup:\'Проверка временных вкладок\',double:\'Двойное нажатие\',hover:\'Наведение\',drag:\'Перетаскивание\',key:\'Нажатие клавиши\',check:\'Проверка переключателя\',document:\'Сохранение документа\',resource:\'Чтение ресурса\',full:\'Снимок страницы\',crop:\'Снимок области\',move_tab:\'Перемещение вкладки\',create_group:\'Создание группы\',rename_group:\'Изменение имени группы\',close_group:\'Закрытие группы\',tab_state:\'Проверка вкладки\',controls:\'Проверка кнопок и полей\',links:\'Поиск ссылок\',frames:\'Проверка встроенных страниц\',click:\'Нажатие кнопки\',point_click:\'Нажатие на странице\',fill:\'Заполнение поля\',read:\'Чтение страницы\',snapshot:\'Проверка страницы\',state:\'Обзор вкладок\',timeline:\'Просмотр истории\',preview:\'Проверка шага\',request:\'Запрос помощи\',accept:\'Принятие запроса\',resume:\'Продолжение работы\',cancel:\'Отмена запроса\',status:\'Проверка состояния\',close_tab:\'Закрытие вкладки\',new_tab:\'Открытие вкладки\',activate_tab:\'Выбор вкладки\',navigate:\'Переход по адресу\',acquire:\'Получение доступа\',release:\'Освобождение доступа\',scroll:\'Прокрутка\',search:\'Поиск на странице\',reload:\'Обновление страницы\',back:\'Переход назад\',forward:\'Переход вперёд\',images:\'Поиск изображений\',headings:\'Чтение заголовков\',tables:\'Чтение таблиц\',verify:\'Проверка результата\',clear:\'Очистка поля\',select:\'Выбор варианта\',download:\'Скачивание файла\',browser_groups:\'Проверка групп\',browser_tabs:\'Обзор вкладок\',browser_slots:\'Проверка профилей\',browser_page:\'Проверка страницы\',browser_read:\'Чтение страницы\',browser_open:\'Открытие вкладки\',browser_account:\'Проверка входа\',browser_diagnostics:\'Диагностика подключения\',find:\'Поиск элемента\',type:\'Ввод текста\',screenshot:\'Снимок страницы\',paste_text:\'Вставка текста\',file_upload:\'Прикрепление файла\'};\nconst reasons={captcha:\'Пройдите проверку на сайте\',login_required:\'Войдите в профиль вручную\',verify_effect:\'Проверьте результат действия\',agent_review:\'Требуется проверка помощником\',human_check:\'Проверьте страницу вручную\'};\nconst q=s=>document.querySelector(s),el=(tag,txt=\'\',cls=\'\')=>{let x=document.createElement(tag);x.textContent=txt;x.className=cls;return x};\nlet data,filter=\'all\',names={groups:{},tabs:{}},numbers=new Map(),opened=new Set();\nfunction place(r){let t=r.tab_id||r.slot_id||\'\',slot=r.service?r.service+\':\'+r.profile:t;if(/^(telegram|vk|max|instagram|whatsapp):/.test(slot))return slot.split(\':\')[0].toUpperCase()+\' · \'+(slot.endsWith(\':work\')?\'Рабочий профиль\':slot.endsWith(\':personal\')?\'Личный профиль\':\'Профиль\');if(t===\'mira:dot\')return \'Dot\';let g=r.group_id||t.split(\':\')[1],label=names.groups[g]||(g?\'Рабочая группа\':\'Браузер\');if(!t)return label;if(!numbers.has(t))numbers.set(t,numbers.size+1);return label+\' · \'+(names.tabs[t]||r.host||\'Вкладка\')+\' №\'+numbers.get(t)}\nconst clock=x=>x?new Date(x).toLocaleString(\'ru-RU\',{day:\'2-digit\',month:\'2-digit\',hour:\'2-digit\',minute:\'2-digit\',second:\'2-digit\'}):\'\';\nfunction when(r){return clock(r.started_utc)+(r.finished_utc?\' → \'+clock(r.finished_utc)+\' · \'+(r.duration_ms<1000?r.duration_ms+\' мс\':(r.duration_ms/1000).toFixed(1)+\' с\'):r.recovered_utc?\' · Восстановлено \'+clock(r.recovered_utc):\'\')}\nconst uncertain=new Set(["already_submitted_check_queue", "attachment_unconfirmed_check_preview", "dispatch_not_confirmed", "dispatch_unconfirmed", "effect_unconfirmed", "effect_unknown", "instagram_navigation_unconfirmed", "schedule_unconfirmed_check_queue", "send_unconfirmed_check_history", "slot_click_timeout", "slot_type_timeout", "upload_unconfirmed", "verify_effect", "vk_dm_changed_check_history_no_retry", "vk_dm_failed_check_history_no_retry", "vk_dm_timeout_check_dialog_no_retry", "vk_wall_delete_changed_check_wall_no_retry", "vk_wall_delete_failed_check_wall_no_retry", "vk_wall_delete_timeout_check_wall_no_retry"]);\nfunction kind(r){return uncertain.has(r.error)?\'verify\': r.status===\'running\'?\'active\':r.status===\'ok\'?\'ok\':\'bad\'}\nfunction action(r){if(r.status===\'running\'&&[\'browser_read\',\'browser_page\',\'browser_slot_read\'].includes(r.tool)&&[\'\',\'read\',\'controls\'].includes(r.action))return r.action===\'controls\'?\'Проверяет кнопки и поля\':\'Читает страницу\';return words[r.action]||words[r.tool]||words[r.tool.replace(/^browser_(tab|slot)_/,\'\')]||(/^wait_/.test(r.action)?\'Ожидание страницы\':\'Действие в браузере\')}\nfunction state(r){if(kind(r)===\'verify\')return \'Результат не подтверждён — проверьте\';return ({ok:\'Завершено\',running:\'Работает\',interrupted:\'Прервано\',invalid:\'Ошибка запроса\',error:\'Возникла ошибка\'})[r.status]}\nfunction draw(){\n if(!data)return;let age=Date.now()-Date.parse(data.observed_utc),stale=!(age>=-1000&&age<12000);\n q(\'#note\').textContent=stale?\'Нет свежих данных. Текущая работа неизвестна.\':\'Обновлено \'+clock(data.observed_utc)+\' · местное время · счётчики по маршрутам, помощь по запросам\'+(data.journal===\'ok\'?\'\':\' · запись истории недоступна\');\n let groups=new Map(),waits=stale?[]:data.waiting.filter(x=>x.ttl*1000>age);\n for(let r of data.events){if(stale&&r.status===\'running\')continue;let k=r.tab_id||r.slot_id||r.group_id||\'general\';if(!groups.has(k))groups.set(k,[]);groups.get(k).push(r)}\n let rows=[...groups].map(([k,a])=>{let r=a.find(x=>x.status===\'running\')||a[0],delta=Date.now()-Date.parse(r.finished_utc);return {k,a,r,recent:kind(r)===\'ok\'&&delta>=0&&delta<45000}}).sort((x,y)=>Number(kind(y.r)===\'active\')-Number(kind(x.r)===\'active\'));\n let keys=[[\'active\',\'Сейчас работают\'],[\'recent\',\'Недавно работали\'],[\'help\',\'Ждут помощи\'],[\'ok\',\'Завершено\'],[\'verify\',\'Проверить результат\'],[\'bad\',\'Ошибки\'],[\'all\',\'Все маршруты\']];\n let match=(x,f)=>f===\'all\'||(f===\'recent\'?x.recent:f===\'active\'?kind(x.r)===\'active\':x.a.some(y=>kind(y)===f));\n let nav=q(\'nav\');if(!nav.children.length)for(let [f,title] of keys){let btn=el(\'button\',title);btn.append(el(\'strong\'));btn.onclick=()=>{filter=f;draw()};nav.append(btn)}\n keys.forEach(([f],i)=>{let btn=nav.children[i];btn.lastChild.textContent=f===\'help\'?waits.length:rows.filter(x=>match(x,f)).length;btn.setAttribute(\'aria-pressed\',String(filter===f))});\n let req=q(\'#requests\');req.replaceChildren();if([\'help\',\'all\'].includes(filter))for(let w of waits){let a=el(\'article\',\'\',\'help\');a.append(el(\'b\',place(w)),el(\'div\',(w.state===\'accepted\'?\'Запрос принят · \':\'Нужна помощь · \')+reasons[w.reason]),el(\'small\',\'Откройте «Помощь» вверху окна\'));req.append(a)}\n let list=q(\'#list\');list.replaceChildren();for(let x of rows.filter(x=>match(x,filter))){let a=[\'ok\',\'bad\',\'verify\'].includes(filter)?x.a.filter(y=>kind(y)===filter):x.a,r=[\'ok\',\'bad\',\'verify\'].includes(filter)?a[0]:x.r;\n let d=el(\'details\'),s=el(\'summary\'),line=el(\'section\'),left=el(\'b\',place(r)),right=el(\'div\',action(r));left.append(el(\'small\',\'Последняя активность · \'+clock(x.a[0].finished_utc||x.a[0].recovered_utc||x.a[0].started_utc)+\' · шагов \'+a.length));right.append(el(\'time\',when(r)));line.append(left,right,el(\'em\',x.recent&&r===x.r?\'Недавно работал\':state(r),kind(r)));s.append(line);d.append(s);\n let ol=el(\'ol\');for(let z of (data.transfers||[])){if(z.route!==x.k)continue;let li=el(\'li\',({expired:\'Срок запроса истёк\',cancelled:\'Запрос отменён\',resumed:\'Продолжение разрешено\'})[z.state]);li.append(el(\'time\',clock(z.stamp)));ol.append(li)}for(let y of a){let li=el(\'li\',action(y)+\' · \'+state(y));li.append(el(\'time\',when(y)));ol.append(li)}d.append(ol);d.open=opened.has(x.k);d.ontoggle=()=>{if(d.isConnected)d.open?opened.add(x.k):opened.delete(x.k)};list.append(d)}\n if(!list.children.length&&!req.children.length)list.append(el(\'p\',\'Здесь пока нет событий.\'))\n}\nlet fetching=false;async function refresh(){if(fetching)return;fetching=true;let c=new AbortController(),timer=setTimeout(()=>c.abort(),4000);try{let r=await fetch(\'/activity/events\',{cache:\'no-store\',signal:c.signal});if(!r.ok)throw Error();data=await r.json()}catch{if(!data)q(\'#note\').textContent=\'Сервер недоступен\'}finally{clearTimeout(timer);fetching=false;draw()}}\nwindow.routes694=x=>{names=x};refresh();setInterval(refresh,2000);\n</script></html>'
# 693. Только типизированные метаданные. Секреты доступа не входят в журнал.
import secrets
import hmac
TAB693=r'ordinary:(?:owner|[a-f0-9]{32}):[a-f0-9]{32}'
ID693=r'[a-f0-9]{32}'
HAND693={}
scopes693={}
OPS693='state snapshot timeline preview request accept resume cancel status activity_open activity_status activity_close'.split()
MCP_MONITOR_ACTIONS.update(OPS693)
TOOLS['browser_ops']=dict(description='state: permitted groups/tabs + slots. snapshot(tab_id,offset,text_offset,revision): fresh semantic refs. timeline(step/group/tab_id/outcome) and preview(step) never execute writes. request(tab_id,lease,reason) or request(slot_id,reason) [slot pause only, shared access after resume] yields private claim, share only with designated recipient. accept(ticket,claim) rotates group lease. resume/cancel(ticket,lease). status(ticket). activity_open(group) opens one read-only, non-activating auxiliary MCP Activity window; returns private ticket/claim and exact next_arguments. activity_status/close(group,ticket,claim) only for that agent-created window; never closes owner-adopted windows. Keep the claim private and close your own view when done. Human approval remains separate.',inputSchema=dict(type='object',additionalProperties=False,required=['action'],properties={**{k:dict(type='string') for k in 'slot_id step group tab_id revision outcome ticket claim lease'.split()},'action':dict(type='string',enum=OPS693),'reason':dict(type='string',enum=['human_check','agent_review','login_required','captcha','verify_effect']),'offset':dict(type='integer',minimum=0,maximum=100000),'text_offset':dict(type='integer',minimum=0,maximum=100000)}))
def valid693(c):
    p=TOOLS['browser_ops']['inputSchema']['properties']
    if not isinstance(c,dict) or set(c)-set(p) or 'action' not in c:raise ValueError()
    for k,v in c.items():
        if p[k]['type']=='integer':
            if type(v)!=int or not 0<=v<=100000:raise ValueError()
        elif type(v)!=str or len(v)>100 or ('enum' in p[k] and v not in p[k]['enum']):raise ValueError()
        elif k in ('ticket','claim','lease','step') and not re.fullmatch(ID693,v):raise ValueError()
        elif k=='tab_id' and not re.fullmatch(TAB693,v):raise ValueError()
        elif k=='group' and not re.fullmatch(ID693+'|owner',v):raise ValueError()
    a=c['action']
    if a.startswith('activity_'):
        required={'action','group'} if a=='activity_open' else {'action','group','ticket','claim'}
        if set(c)!=required or not re.fullmatch(ID693,c['group']):raise ValueError()
        return c.copy()
    required={'snapshot':['tab_id'],'preview':['step'],'request':['tab_id','reason','lease'],'accept':['ticket','claim'],'resume':['ticket','lease'],'cancel':['ticket','lease'],'status':['ticket']}
    if 'slot_id' in c:
        if a!='request' or 'tab_id' in c or 'lease' in c:raise ValueError()
        required[a]=['slot_id','reason']
    if set(required.get(a,[]))-set(c):raise ValueError()
    return c.copy()

def meta693(args):
    t=args.get('tab_id')
    t=t if isinstance(t,str) and (t=='mira:dot' or re.fullmatch(TAB693,t)) else ''
    g=t.split(':')[1] if t.startswith('ordinary:') else args.get('group')
    g=g if isinstance(g,str) and re.fullmatch(ID693+'|owner',g) else ''
    return dict(tab_id=t,group_id=g,agent='unknown',session='unknown',local=datetime.now().astimezone().isoformat(timespec='seconds'))
def allowed693(g):
    if not re.fullmatch(ID693+'|owner',g):return False
    p=ROOT4/(g+'.mode')
    return not p.exists() or p.read_text().strip() in ('0','1','3')
def tabs693(g):
    if not allowed693(g):return fail4('owner_stopped')
    return dispatch4('browser_tabs',prepare4('browser_tabs',dict(group=g)))
def exact693(t):
    d=tabs693(t.split(':')[1])
    if not d.get('ok') or t in d.get('blocked_tab_ids',[]):return None
    return next((x for x in d.get('tabs',[]) if x.get('tab_id')==t),None)
def revision693(x,c):
    v=hashlib.sha256(json.dumps(x,sort_keys=True,ensure_ascii=True).encode()).hexdigest()
    if v==c.get('revision'):return dict(ok=True,unchanged=True,revision=v)
    return dict(ok=True,revision=v,unchanged=False,**x)
def route693(slot):
    z={k:v for k,v in slot.items() if k in ('service','profile','state','slot_id','initialized','navigation_status','selected_by_owner')}
    service=z.get('service');profile=z.get('profile')
    z.update(next_tool='browser_slots',next_arguments={})
    if service in MCP_MONITOR_SERVICES and profile in ('work','personal') and z.get('slot_id')==service+':'+profile and z.get('state')=='opened' and z.get('initialized') is True and not blocked693(z):
        z.update(next_tool='browser_slot_read',next_arguments=dict(service=service,profile=profile),requires_open=True)
    return z
def state693(c):
    d=dispatch4('browser_groups',prepare4('browser_groups',{}))
    if not d.get('ok'):return d
    groups=[x for x in d['groups'] if not x.get('closed') and allowed693(x['id']) and c.get('group',x['id'])==x['id']]
    start=c.get('offset',0);out=[]
    for x in groups[start:start+8]:
        r=tabs693(x['id']);rows=[]
        for y in r.get('tabs',[]):
            if y.get('tab_id') in r.get('blocked_tab_ids',[]):continue
            z={k:y[k] for k in 'tab_id state active active_in_group owner agent_opened title close_reason close_requires_page_check next_tool next_arguments epoch'.split() if k in y}
            u=urlsplit(y.get('url') or '')
            z['site']=u.hostname;z['url']=u._replace(query='',fragment='').geturl() if not u.username and not u.password else ''
            if z.get('next_tool')=='browser_action' and (z.get('next_arguments') or {}).get('action')=='close_tab':
                z['close_option']=dict(next_tool=z['next_tool'],next_arguments=z['next_arguments'],requires_page_check=True)
            z.update(active=bool(y.get('active')),active_in_group=bool(y.get('active_in_group')),window_active=y.get('window_active'))
            if z.get('state')!='loaded':z.update(next_tool='browser_tabs',next_arguments=dict(group=x['id']))
            else:z.update(next_tool='browser_ops',next_arguments=dict(action='snapshot',tab_id=z['tab_id']))
            rows.append(z)
        out.append(dict(id=x['id'],name=x['name'],tabs=rows,available=bool(r.get('ok'))))
    slots=dispatch4('browser_slots',prepare4('browser_slots',{}))
    return revision693(dict(groups=out,slots=[route693(slot) for slot in slots.get('slots',[])],slots_available=bool(slots.get('ok')),next=start+8 if len(groups)>start+8 else None),c)
def snapshot693(c):
    t=c['tab_id'];before=exact693(t)
    if not before or before.get('state')!='loaded':return fail4('live_tab_required')
    def page(a,**kw):return dispatch4('browser_page',prepare4('browser_page',dict(action=a,tab_id=t,**kw)))
    controls=page('controls',limit=20,offset=c.get('offset',0))
    if not controls.get('ok'):return controls
    body=page('read',query='@main693',limit=1200,offset=c.get('text_offset',0))
    if not body.get('ok'):return body
    after=exact693(t)
    if not after or after.get('state')!='loaded' or any(before.get(k)!=after.get(k) for k in ('epoch','url')):return fail4('page_changed')
    fields='ref role label expanded pressed disabled checked selected invalid required frame action'.split()
    items=[{k:e[k] for k in fields if k in e} for e in controls.get('items',[])]
    return revision693(dict(tab_id=t,epoch=after.get('epoch'),active=bool(after.get('active')),active_in_group=bool(after.get('active_in_group')),window_active=after.get('window_active'),items=items,main=body.get('text',''),next=controls.get('next'),text_next=body.get('next'),shadow_roots=controls.get('shadow_roots'),frames=body.get('frames'),unavailable=body.get('unavailable'),next_tool='browser_page',next_arguments=dict(action='controls',tab_id=t,offset=controls.get('next') or 0)),c)
def history693(c):
    with MCP_MONITOR_LOCK:
        rows=[dict(MCP_MONITOR_RUNS[i]) for i in reversed(MCP_MONITOR_ORDER) if i in MCP_MONITOR_RUNS]
    rows=[{k:v for k,v in r.items() if not k.startswith('_')} for r in rows if all(c.get(k,r[f])==r[f] for k,f in [('step','id'),('group','group_id'),('tab_id','tab_id'),('outcome','status')]) and (not r['group_id'] or allowed693(r['group_id']))]
    n=c.get('offset',0)
    return rows[n:n+50]
def expire693():
    for h in HAND693.values():
        if h['state'] in ('pending','accepted'):
            l=leases.get(h['group'])
            if not l or l[0]!=h['_lease'] or l[2]<=time.monotonic() or h['_until']<=time.monotonic() or ('slot_id' not in h and not allowed693(h['group'])):
                if l and l[0]==h['_lease']:leases.pop(h['group'],None);scopes693.pop(h['group'],None)
                h.update(state='cancelled',expired=True,updated=mcp_monitor_time())
def transfer693(c):
    a=c['action']
    with LOCK4:
        expire693()
        if a=='request':
            t=c['tab_id'];g=t.split(':')[1];l=leases.get(g)
            if g in scopes693 and scopes693[g]!=t:return fail4('handoff_scope')
            if g=='owner' or not l or l[0]!=c['lease'] or l[2]<=time.monotonic():return fail4('lease_expired')
            if any(x['group']==g and x['state'] in ('pending','accepted') for x in HAND693.values()):return fail4('handoff_busy')
            tab=exact693(t)
            if not tab or tab.get('state')!='loaded':return fail4('live_tab_required')
            if len(HAND693)>=128:
                old=next((k for k,x in HAND693.items() if x['state'] in ('cancelled','resumed')),None)
                if not old:return fail4('queue_full')
                HAND693.pop(old)
            key=uuid.uuid4().hex;claim=secrets.token_hex(16)
            recent=[dict(step=r['id'],tool=r['tool'],status=r['status']) for r in history693(dict(tab_id=t)) if r['status']!='running'][:3]
            h=HAND693[key]=dict(ticket=key,tab_id=t,group=g,reason=c['reason'],history=recent,state='pending',updated=mcp_monitor_time(),last_check=tab['state'],_lease=l[0],_claim=hashlib.sha256(claim.encode()).digest(),_until=l[2],_epoch=tab.get('epoch'))
            return dict(ok=True,ticket=key,claim=claim,state='pending',expires_in=max(0,int(l[2]-time.monotonic())))
        h=HAND693.get(c['ticket'])
        if not h:return fail4('unknown_ticket')
        g=h['group'];extra={}
        if not allowed693(g):return fail4('owner_stopped')
        if a!='status':
            if h['state'] not in ('accepted','pending'):return fail4('handoff_closed')
            if a=='accept':
                if h['state']!='pending' or not hmac.compare_digest(h['_claim'],hashlib.sha256(c['claim'].encode()).digest()):return fail4('invalid_claim')
            elif c['lease']!=h['_lease']:return fail4('lease_required')
            if a=='cancel':
                h['state']='cancelled';leases.pop(g,None);scopes693.pop(g,None)
            else:
                tab=exact693(h['tab_id']);expire693()
                if h['state']=='cancelled' or not tab or tab.get('state')!='loaded':return fail4('recheck_required')
                if a=='accept':
                    if h['_epoch']!=tab.get('epoch'):return fail4('page_changed')
                    token=secrets.token_hex(16);until=time.monotonic()+120
                    scopes693[g]=h['tab_id'];leases[g]=(token,'unknown',until);h.update(state='accepted',_lease=token,_until=until)
                    extra=dict(lease=token,ttl=120)
                elif h['state']=='accepted':h['state']='resumed'
                else:return fail4('accept_first')
                h['last_check']=tab['state']
            h['updated']=mcp_monitor_time()
        return dict(ok=True,**{k:v for k,v in h.items() if not k.startswith('_')},**extra,next_tool='browser_ops',next_arguments=dict(action='snapshot',tab_id=h['tab_id']))
AUX694={}
def activity694(c):
    a=c['action'];g=c['group']
    if not allowed693(g):return fail4('owner_stopped')
    with LOCK4:
        if g not in {x['id'] for x in bridge(dict(op='groups',id=uuid.uuid4().hex)).get('groups',[])}:return fail4('group_missing')
        def call(action,group,view):
            return bridge(dict(op='activity_aux',id=uuid.uuid4().hex,action=action,group=group,view=view))
        if a=='activity_open':
            if AUX694:
                previous=next(iter(AUX694.values()))
                current=call('status',previous['group'],previous['view'])
                if current.get('ok'):return fail4('activity_busy')
                AUX694.clear()
            view=uuid.uuid4().hex;claim=secrets.token_hex(16)
            result=call('open',g,view)
            if not result.get('ok'):return result
            AUX694[view]=dict(group=g,view=view,digest=hashlib.sha256(claim.encode()).digest())
            return dict(ok=True,state='open',ticket=view,claim=claim,scope='view_only',next_tool='browser_ops',next_arguments=dict(action='activity_close',group=g,ticket=view,claim=claim))
        view=c['ticket'];row=AUX694.get(view)
        if not row or row['group']!=g or not hmac.compare_digest(row['digest'],hashlib.sha256(c['claim'].encode()).digest()):return fail4('invalid_claim')
        result=call('close' if a=='activity_close' else 'status',g,view)
        if a=='activity_close' and result.get('ok') or result.get('error') in ('activity_not_owned','activity_owned_by_user'):AUX694.pop(view,None)
        return result

def ops693(c):
    a=c['action']
    if a.startswith('activity_'):return activity694(c)
    if a=='state':return state693(c)
    if a=='snapshot':return snapshot693(c)
    if a=='timeline':return dict(ok=True,events=history693(c),retention=300)
    if a=='preview':
        rows=history693(c)
        if not rows or not rows[0]['tab_id'] or rows[0]['tool']!='browser_page' or rows[0]['action'] not in ('controls','read','headings') or rows[0]['status']!='ok':return fail4('not_replayable')
        return dict(snapshot693(dict(tab_id=rows[0]['tab_id'])),preview=True,executed_original=False)
    if 'slot_id' in c or 'slot_id' in HAND693.get(c.get('ticket'),{}):return dict(slot693(c),exclusive_after_resume=False,capability='pause_only')
    return transfer693(c)

# Передача только уже открытого service:profile. Никакого slot_read при проверке.
def open693(slot):
    if not re.fullmatch(r'[a-z]{2,20}:(?:work|personal)',slot):return False
    d=bridge(dict(op='slots',id=uuid.uuid4().hex))
    return d.get('ok') and any(x.get('slot_id')==slot and x.get('initialized') and x.get('state')=='opened' for x in d.get('slots',[]))
def slot693(c):
    with LOCK4:
        expire693()
        a=c['action'];slot=c.get('slot_id','')
        if a=='request':
            if not open693(slot):return fail4('open_slot_required')
            if any(h['group']==slot and h['state'] in ('pending','accepted') for h in HAND693.values()):return fail4('handoff_busy')
            if len(HAND693)>=128:
                k=next((k for k,h in HAND693.items() if h['state'] in ('cancelled','resumed')),None)
                if not k:return fail4('queue_full')
                HAND693.pop(k)
            key=uuid.uuid4().hex;token=secrets.token_hex(16);claim=secrets.token_hex(16)
            leases[slot]=(token,'unknown',time.monotonic()+120)
            hist=[dict(step=r['id'],tool=r['tool'],status=r['status']) for r in history693({}) if r.get('slot_id')==slot and r['status']!='running'][:3]
            HAND693[key]=dict(ticket=key,slot_id=slot,tab_id='',group=slot,state='pending',history=hist,reason=c['reason'],updated=mcp_monitor_time(),last_check='opened',_claim=hashlib.sha256(claim.encode()).digest(),_lease=token,_until=leases[slot][2])
            return dict(ok=True,state='pending',ticket=key,claim=claim,lease=token,ttl=120)
        h=HAND693[c['ticket']];slot=h['slot_id'];extra={}
        if a!='status':
            if h['state'] not in ('pending','accepted'):return fail4('handoff_closed')
            if a=='accept':
                if h['state']!='pending' or not hmac.compare_digest(h['_claim'],hashlib.sha256(c['claim'].encode()).digest()):return fail4('invalid_claim')
            elif h['_lease']!=c['lease']:return fail4('lease_required')
            if a!='cancel' and (not open693(slot) or time.monotonic()>=h['_until']):return fail4('recheck_required')
            if a=='accept':
                token=secrets.token_hex(16);leases[slot]=(token,'unknown',time.monotonic()+120)
                h.update(state='accepted',_lease=token,_until=leases[slot][2]);extra=dict(lease=token,ttl=120)
            elif a=='cancel' or h['state']=='accepted':
                h['state']='cancelled' if a=='cancel' else 'resumed';leases.pop(slot,None)
            else:return fail4('accept_first')
            h['updated']=mcp_monitor_time()
        return dict(ok=True,**{k:v for k,v in h.items() if not k.startswith('_')},**extra,next_tool='browser_slots',next_arguments={})
def blocked693(cmd):
    if not cmd.get('service') or not cmd.get('profile'):return False
    with LOCK4:
        expire693()
        return any(h.get('slot_id')==cmd['service']+':'+cmd['profile'] and h['state'] in ('pending','accepted') for h in HAND693.values())

# Никаких команд из файла. Только метаданные существующей вкладки.
JOBS693=ROOT4/'checks693.json'
job_lock693=threading.Lock()
def atomic693(path,text):
    path.parent.mkdir(exist_ok=True)
    tmp=path.with_name(path.name+'.'+uuid.uuid4().hex+'.tmp')
    tmp.write_text(text,encoding='utf-8');os.replace(tmp,path)
def runjob693(j,now):
    if not isinstance(j,dict) or j.get('enabled') is not True or j.get('kind')!='tab_state':return 'disabled'
    t=j.get('tab_id','');period=j.get('seconds')
    if not isinstance(t,str) or not re.fullmatch('ordinary:'+ID693+':'+ID693,t) or type(period)!=int or period not in (0,300,900,3600,86400):return 'invalid'
    if not re.fullmatch(ID693,str(j.get('id',''))):return 'invalid'
    g=t.split(':')[1]
    with LOCK4:
        if not allowed693(g) or (g in leases and leases[g][2]>time.monotonic()):return 'busy'
    if not job_lock693.acquire(False):return 'busy'
    try:
        stamp=ROOT4/('job693-'+hashlib.sha256(t.encode()).hexdigest()[:32])
        bucket=int(now)//period if period else j['id']
        key=str(period)+'-'+str(bucket)
        if stamp.exists() and stamp.read_text()==key:
            job_lock693.release();return 'duplicate'
        atomic693(stamp,key)
        event=mcp_monitor_begin('browser_ops',dict(action='tab_state',tab_id=t))
        def worker():
            try:
                tab=exact693(t)
                mcp_monitor_finish(event,'ok' if tab and tab.get('state')=='loaded' else 'error')
            except Exception:mcp_monitor_finish(event,'error')
            finally:job_lock693.release()
        th=threading.Thread(target=worker,daemon=True);th.start()
    except Exception:
        job_lock693.release();raise
    th.join(5)
    if th.is_alive():mcp_monitor_finish(event,'interrupted');return 'timeout'
    return 'finished'
MCP_MONITOR_ACTIONS.add('tab_state')
def scheduler693():
    while True:
        time.sleep(10)
        try:
            if JOBS693.exists() and JOBS693.stat().st_size<16384:
                jobs=uniq_json(JOBS693.read_text(encoding='utf-8'))
                if type(jobs)==list and len(jobs)<=8:
                    for job in jobs:
                        if runjob693(job,time.time()) in ('timeout','busy'):continue
        except Exception:pass
# Состояние окна. Здесь нет содержимого страниц и секретов доступа.
def ux694(snapshot,now):
    def age(stamp):
        try:return (now-datetime.fromisoformat(stamp.replace('Z','+00:00'))).total_seconds()
        except (AttributeError,ValueError,TypeError,OverflowError):return float('inf')
    if not 0<=age(snapshot.get('observed_utc'))<12:return []
    with MCP_MONITOR_LOCK:
        live={k for k,v in MCP_MONITOR_RUNS.items() if v.get('status')=='running'}
    rows={}
    for r in snapshot['events']:
        if not isinstance(r,dict):continue
        t=r.get('tab_id') or r.get('slot_id')
        if not isinstance(t,str) or not t:continue
        if r.get('status')=='running':
            if isinstance(r.get('id'),str) and r['id'] in live:rows[t]=dict(route=t,kind='running',stamp=r.get('started_utc'))
        elif t not in rows:
            stamp=r.get('finished_utc') or r.get('recovered_utc')
            elapsed=age(stamp)
            if elapsed<0 or elapsed==float('inf'):continue
            kind=('recent' if elapsed<45 else 'idle') if r.get('status')=='ok' else ('error' if elapsed<30 else 'idle')
            if r.get('error') in VERIFY_ERRORS:kind='verify' if elapsed<45 else 'idle'
            rows[t]=dict(route=t,kind=kind,stamp=stamp)
    result=[x for x in rows.values() if x['kind']!='idle']
    return snapshot.get('waiting',[])+result+snapshot.get('reserved',[])

def pulse693():
    while True:
        try:
            snap=mcp_monitor_snapshot()
            rows=ux694(snap,datetime.now(timezone.utc))
            if journal_state!='disabled':
                journal_safe()
                atomic693(JDIR/'activity694.json',json.dumps(dict(at=snap['observed_utc'],rows=rows),separators=(',',':')))
            old={}
            for row in rows:
                if row['kind'] in ('waiting','running','error'):old.setdefault(row['route'],row['kind'])
            atomic693(ROOT4/'activity693.txt','\n'.join(t+' '+s for t,s in old.items()))
        except Exception:pass
        time.sleep(2)

def suggestion694(cmd,data):
    if data.get('error') in VERIFY_ERRORS or data.get('dispatched') is True and data.get('verified') is False:
        data['result_notice']='Результат не подтверждён — проверьте. Не повторяйте действие автоматически.'
        if data.get('error')!='verify_effect':return
    if data.get('ok') or data.get('error') not in ('login_required','captcha','verify_effect','human_check'):return
    t=cmd.get('tab_id','')
    if t and re.fullmatch(TAB693,t) and t.split(':')[1]!='owner':
        # Токен остаётся у вызывающего клиента.
        data['help_request']=dict(next_tool='browser_ops',next_arguments=dict(action='request',reason=data['error'],tab_id=t),required_from_caller=['lease'])
    elif cmd.get('service') in MCP_MONITOR_SERVICES and cmd.get('profile') in ('personal','work'):
        data['help_request']=dict(next_tool='browser_ops',next_arguments=dict(action='request',reason=data['error'],slot_id=cmd['service']+':'+cmd['profile']))
# Восстановление только метаданных. Отдельный каталог текущего пользователя.
import subprocess as _sp
JDIR=ROOT4/'journal693'
JFILE=JDIR/'events.json'
journal_state='disabled'
SAFE_ERRORS=frozenset(['activity_scope', 'activity_unavailable', 'activity_owned_by_user', 'activity_not_owned', 'activity_busy', 'accept_first', 'account_script_unavailable', 'action_missing', 'activation_not_visible', 'activation_required', 'activation_requires_live_tab', 'already_submitted_check_queue', 'article_chooser_changed', 'article_editor_missing', 'article_editor_not_detected', 'article_file_chooser_timeout', 'article_image_required', 'article_not_ready', 'article_one_image_required', 'article_paste_mismatch_inspect_draft', 'article_profile_mismatch', 'article_step_failed', 'assignment_required', 'attachment_unconfirmed_check_preview', 'audio_decode_failed', 'blocked', 'blocked_type', 'browser_bridge_unavailable', 'browser_stopping', 'busy', 'button_obstructed', 'calendar_changed_refind', 'cancelled', 'captcha', 'capture_failed', 'capture_invalid_jpeg', 'capture_no_data', 'capture_safety_timeout', 'capture_sensitive_page_denied', 'capture_timeout', 'capture_too_large', 'caret_stale_reselect', 'changed_or_stopped', 'close_failed', 'comment_not_unique', 'completed_job_required', 'context_changed', 'create_missing', 'devtools_file_input_failed', 'devtools_runtime_failed', 'dialog', 'dialog_open', 'dialog_pending', 'dispatch_not_confirmed', 'dispatch_unconfirmed', 'dot_capture_invalid', 'dot_capture_not_ready_or_sensitive', 'dot_changed_during_capture', 'dot_loading', 'dot_tab_missing', 'dot_url_mismatch', 'dot_webview_pending', 'download_busy', 'download_folder_unavailable', 'download_pending', 'draft_already_open', 'duplicate_request', 'editor_changed_refind', 'editor_not_ready', 'editor_read_only', 'editor_required', 'editor_selection_lost', 'effect_unconfirmed', 'effect_unknown', 'element_missing', 'element_not_editable', 'empty_form_required', 'empty_search', 'error_page', 'exchange_only', 'failed', 'ffmpeg_missing', 'figure_pending_or_misplaced', 'file_input_changed', 'file_input_not_resolved', 'file_link_denied', 'file_missing', 'file_not_selected', 'file_unreadable', 'file_verify_failed', 'files_too_large', 'focus_lost', 'frame_gone', 'frame_timeout', 'frame_uninspectable', 'group_busy', 'group_id_required', 'group_limit', 'group_missing', 'group_missing_or_ambiguous', 'group_unavailable', 'handoff_busy', 'handoff_closed', 'handoff_scope', 'handoff_waiting', 'history_empty', 'http_error', 'human_check', 'instagram_navigation_unconfirmed', 'invalid_claim', 'invalid_element', 'invalid_fields', 'invalid_file_path', 'invalid_file_paths', 'invalid_file_size', 'invalid_format', 'invalid_https_url', 'invalid_input', 'invalid_job', 'invalid_key', 'invalid_offset', 'invalid_or_duplicate_label', 'invalid_parameters', 'invalid_pdf', 'invalid_query', 'invalid_seconds', 'job_missing', 'lease_expired', 'lease_required', 'list_media_first', 'live_tab_required', 'login_required', 'managed_tab_missing', 'manual_access_denied', 'manual_access_revoked', 'max_pdf_interrupted', 'max_pdf_native_failed', 'max_pdf_navigation_denied', 'max_pdf_response_unverified', 'max_pdf_timeout', 'max_pdf_type', 'max_pdf_type_or_size', 'max_pdf_unverified', 'media_changed', 'media_transfer_failed', 'menu_not_unique', 'menu_script_unavailable', 'message_not_in_view', 'mira_dom_failed', 'mira_draft_busy_or_stale', 'mira_login_required', 'mira_stale_or_busy', 'mira_unknown_editor', 'mira_unsupported', 'mira_verify_draft', 'mira_wrong_page', 'missing_tab', 'monaco_not_ready', 'move_agent_running', 'move_core_missing', 'move_core_unavailable', 'move_failed', 'move_no_tab', 'move_not_owner_tab', 'move_popup_blank', 'move_popup_pending', 'move_profile_mismatch', 'move_queue_busy', 'move_same_group', 'move_source_busy', 'move_source_closed', 'move_source_group_missing', 'move_stopping', 'move_tab_loading', 'move_tab_missing', 'move_tab_quarantined', 'move_target_busy', 'move_target_closed', 'move_target_key_collision', 'move_target_missing', 'navigation_scheme_denied', 'no_cards', 'no_direct_source', 'no_visible_media', 'no_visible_message_text', 'nonempty_editor', 'nonempty_or_changed_editor', 'not_checkbox', 'not_complete_file', 'not_editable', 'not_found', 'not_image', 'not_link', 'not_owner_tab', 'not_replayable', 'not_rich_editor', 'not_seekable', 'not_select', 'not_verified', 'not_vk_post_search', 'offset_out_of_range', 'only_empty_inactive_agent_groups', 'only_idle_background_agent_tabs', 'open_failed', 'open_groups_first', 'open_managed_first', 'open_slot_required', 'operation_failed', 'option_missing', 'owner_or_unknown_tab', 'owner_paused', 'owner_profile_forbidden', 'owner_read_only', 'owner_selected_tab', 'owner_stopped', 'page_changed', 'page_changed_during_close_check', 'page_changed_during_read', 'page_close_check_unavailable', 'page_read_timeout', 'page_script_failed', 'page_unavailable', 'paragraph_missing', 'password', 'paste_bad_sequence', 'paste_bad_size', 'paste_chromium_insert_failed', 'paste_chunk_missing', 'paste_chunk_too_large', 'paste_editor_prepare_failed', 'paste_fallback_failed', 'paste_integrity_mismatch', 'paste_invalid_metadata', 'paste_missing_bytes', 'paste_profile_mismatch', 'paste_selection_lost', 'paste_sequence_missing', 'paste_size_overrun', 'paste_slot_changed', 'paste_text_mismatch', 'paste_transfer_busy', 'paste_transfer_missing', 'paste_verification_missing', 'paste_verify_failed', 'paste_wrong_sequence', 'pdf_or_link_required', 'pinned_tab', 'popup_not_ready', 'post_changed_refresh_posts', 'post_choice_missing', 'post_not_loaded', 'post_not_visible', 'preserve_existing_draft', 'preview_needed', 'preview_required', 'profile_inspection_failed', 'profile_mismatch', 'profile_or_origin_mismatch', 'protected_capture', 'protected_or_disabled', 'protected_or_missing', 'queue_full', 'read_timeout', 'recheck_required', 'refresh_viewport', 'resource_type_mismatch', 'resource_unavailable', 'same_origin_only', 'save_failed', 'schedule_dialog_missing', 'schedule_unconfirmed_check_queue', 'scheduled_time_not_explicit', 'scheduled_view_required', 'scoped_media_unverified', 'scroll_failed', 'search_field_missing', 'search_focus_failed', 'seek_timeout', 'select_managed_first', 'selection_changed', 'send_unconfirmed_check_history', 'sensitive_page', 'size_mismatch', 'slot_changed', 'slot_changed_before_upload', 'slot_changed_during_capture', 'slot_changed_during_find', 'slot_changed_during_read', 'slot_changed_during_type', 'slot_click_timeout', 'slot_find_timeout', 'slot_missing', 'slot_not_open', 'slot_read_timeout', 'slot_script_failed', 'slot_type_timeout', 'stale_element', 'stream_or_access_restricted', 'surrounding_text_changed', 'switch_unknown', 'tab_busy', 'tab_changed', 'tab_changed_during_capture', 'tab_close_blocked', 'tab_closed', 'tab_limit_32', 'tab_load_failed', 'tab_loading', 'tab_missing', 'tab_not_initialized', 'tab_not_loaded', 'tab_not_ready', 'tab_quarantined', 'tab_unavailable', 'target_missing', 'target_not_visible', 'target_obstructed', 'telegram_image_required', 'text_not_applied', 'timeout', 'transfer_error', 'unavailable', 'unexpected_calendar_action', 'unexpected_group', 'unexpected_submit', 'ungrouped_open_denied', 'unknown_article_action', 'unknown_command', 'unknown_tab', 'unknown_ticket', 'unsafe_folder', 'unsupported_audio_source', 'unsupported_media_type', 'unsupported_operation', 'unsupported_or_large_document', 'unsupported_site', 'upload_input_selection_failed', 'upload_inspection_failed', 'upload_preview_inspection_failed', 'upload_preview_unavailable', 'upload_settling_wait', 'upload_still_running', 'upload_unconfirmed', 'use_browser_tab_find_monaco_then_tab_paste_text', 'use_file_upload', 'use_viewport', 'verification_required', 'verify_effect', 'verify_menu_target', 'vk_busy', 'vk_clip_draft_present', 'vk_dialog_or_draft_present', 'vk_dm_changed_check_history_no_retry', 'vk_dm_failed_check_history_no_retry', 'vk_dm_invalid_command', 'vk_dm_timeout_check_dialog_no_retry', 'vk_dm_unverified', 'vk_existing_attachments_check_before_retry', 'vk_navigation_denied', 'vk_navigation_verify', 'vk_no_result', 'vk_page_required', 'vk_profile_mismatch', 'vk_required', 'vk_wall_delete_changed_check_wall_no_retry', 'vk_wall_delete_failed_check_wall_no_retry', 'vk_wall_delete_invalid_command', 'vk_wall_delete_timeout_check_wall_no_retry', 'vk_wall_delete_unverified', 'vk_wrong_group', 'vk_wrong_slot_profile', 'wait_timeout', 'window_focus_required', 'workspace_busy', 'workspace_denied', 'workspace_operation_failed', 'wrong_group', 'zoom_percent_expected_50_to_200', 'zoom_unavailable'])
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
def journal_safe():
    for p in (ROOT4,JDIR,JFILE):
        if p.is_symlink() or p.exists() and p.stat().st_file_attributes&1024:raise ValueError()
    if JFILE.exists() and (not JFILE.is_file() or JFILE.stat().st_nlink!=1):raise ValueError()
def journal_save():
    global journal_state
    if journal_state=='disabled':return
    tmp=JDIR/(uuid.uuid4().hex+'.tmp')
    try:
        journal_safe()
        rows=[{k:MCP_MONITOR_RUNS[i].get(k,'' if k=='error' else None) for k in journal_keys} for i in MCP_MONITOR_ORDER]
        if rows:journal_check(rows[-1])
        raw=json.dumps(rows,separators=(',',':'),allow_nan=False).encode()
        if len(raw)>262144 or len(rows)>300:raise ValueError()
        with tmp.open('xb') as f:
            f.write(raw);f.flush();os.fsync(f.fileno())
        os.replace(tmp,JFILE);journal_state='ok'
    except Exception:journal_state='write_error'
    finally:
        try:tmp.unlink(missing_ok=True)
        except OSError:pass
def journal_load():
    global journal_state
    try:
        journal_safe()
        ROOT4.mkdir(exist_ok=True)
        acl=r"""
$ErrorActionPreference='Stop'
$p=$env:NEONA_JOURNAL_DIR
$s=[Security.Principal.WindowsIdentity]::GetCurrent().User
if(!(Test-Path -LiteralPath $p)){
 $a=New-Object Security.AccessControl.DirectorySecurity
 $a.SetAccessRuleProtection($true,$false)
 $a.SetOwner($s)
 $a.AddAccessRule([Security.AccessControl.FileSystemAccessRule]::new($s,'FullControl','ContainerInherit,ObjectInherit','None','Allow'))
 [void][IO.Directory]::CreateDirectory($p,$a)
}
foreach($f in @($p,(Join-Path $p 'events.json'))){
 if(Test-Path -LiteralPath $f){
 $a=Get-Acl -LiteralPath $f
 if($a.GetOwner([Security.Principal.SecurityIdentifier]).Value -ne $s.Value){exit 4}
 if($f -eq $p -and !$a.AreAccessRulesProtected){exit 5}
 foreach($r in $a.GetAccessRules($true,$true,[Security.Principal.SecurityIdentifier])){
 if($r.IdentityReference.Value -ne $s.Value){exit 6}
 }
 }
}
"""
        ps=Path(os.environ['SystemRoot'])/'System32/WindowsPowerShell/v1.0/powershell.exe'
        _sp.run([str(ps),'-NoProfile','-NonInteractive','-Command',acl],env=dict(os.environ,NEONA_JOURNAL_DIR=str(JDIR)),creationflags=_sp.CREATE_NO_WINDOW,timeout=8,check=True,stdout=_sp.DEVNULL,stderr=_sp.DEVNULL)
        journal_safe()
    except Exception:return
    journal_state='ok'
    if not JFILE.exists():return
    try:
        if JFILE.stat().st_size>262144:raise ValueError()
        with JFILE.open('rb') as f:raw=f.read(262145)
        if len(raw)>262144:raise ValueError()
        rows=uniq_json(raw.decode('utf-8'))
        if type(rows)!=list or len(rows)>300:raise ValueError()
        restored={}
        for x in rows:
            journal_check(x)
            if x['id'] in restored:raise ValueError()
            if x['status']=='running':x.update(status='interrupted',recovered_utc=mcp_monitor_time())
            x.update(group=x['group_id'],agent='unknown',session='unknown',host='',slot_id=(x['service']+':'+x['profile']) if x['profile'] else '',local=datetime.fromisoformat(x['started_utc']).astimezone().isoformat(timespec='seconds'))
            restored[x['id']]=x
        MCP_MONITOR_RUNS.update(restored);MCP_MONITOR_ORDER.extend(restored)
        journal_save()
    except Exception:journal_state='corrupt'
journal_load()

class Handler(BaseHTTPRequestHandler):
    protocol_version="HTTP/1.1"
    server_version="NeonaBrowserMCP/1"
    sys_version=""
    def setup(self):
        super().setup()
        self.connection.settimeout(35)
    def log_message(self,*_):
        pass
    def reply(self,status,obj=None,extra=None):
        data=b"" if obj is None else json.dumps(obj,ensure_ascii=True,separators=(",",":")).encode("ascii")
        self.send_response(status)
        if obj is not None:self.send_header("Content-Type","application/json")
        if extra:
            for k,v in extra.items():self.send_header(k,v)
        self.send_header("Content-Length",str(len(data)))
        self.send_header("Cache-Control","no-store")
        self.send_header("Connection","close")
        self.end_headers()
        if data:self.wfile.write(data)
        self.close_connection=True
    def boundary(self):
        hosts=self.headers.get_all("Host",[])
        origins=self.headers.get_all("Origin",[])
        allowed={f"localhost:{PORT}",f"127.0.0.1:{PORT}"}
        return (self.client_address[0]=="127.0.0.1" and len(hosts)==1 and hosts[0].lower() in allowed
                and (not origins or len(origins)==1 and origins[0].lower() in {"http://"+x for x in allowed})
                and self.headers.get("Transfer-Encoding") is None)
    def do_GET(self):
        if not self.boundary():return self.reply(403)
        if self.path=="/diagnostics":return self.reply(200,diagnostics4())
        if self.path in ("/healthz","/readyz"):
            # Health describes MCP transport, not availability of the desktop browser.
            return self.reply(200,{"service":"neona-browser-mcp","transport":"local"})
        return self.reply(405 if self.path=="/mcp" else 404)
    def do_DELETE(self):
        return self.reply(405)
    def do_POST(self):
        trace=None
        if not self.boundary():return self.reply(403)
        if self.path!="/mcp":return self.reply(404)
        if self.headers.get_content_type()!="application/json":return self.reply(415)
        lens=self.headers.get_all("Content-Length",[])
        if len(lens)!=1 or not lens[0].isdigit():return self.reply(400)
        size=int(lens[0])
        if size<2 or size>MAX_BODY:return self.reply(413)
        try:
            q=uniq_json(self.rfile.read(size).decode("utf-8"))
            if not isinstance(q,dict) or q.get("jsonrpc")!="2.0":return self.reply(400)
            method=q.get("method")
            params=q.get("params",{})
            if not isinstance(params,dict):return self.reply(400)
            if "id" not in q:return self.reply(202)
            rid=q["id"]
            if not(type(rid) is int or isinstance(rid,str) and len(rid)<=128):return self.reply(400)
            meta=params.get("_meta",{})
            if not isinstance(meta,dict):return self.reply(400)
            modern=(meta.get("io.modelcontextprotocol/protocolVersion")==MODERN)
            def result(v):
                mcp_monitor_finish(trace,"error" if v.get("isError") else "ok",v.get("structuredContent"))
                if modern:v["resultType"]="complete"
                self.reply(200,{"jsonrpc":"2.0","id":rid,"result":v})
            def error(code,message):
                mcp_monitor_finish(trace,"invalid" if code==-32602 else "error")
                self.reply(200,{"jsonrpc":"2.0","id":rid,"error":{"code":code,"message":message}})
            if method=="initialize":
                v=params.get("protocolVersion")
                return result({"protocolVersion":v if v in VERSIONS else VERSIONS[-1],
                               "serverInfo":SERVER_INFO,"capabilities":CAPS})
            if method=="server/discover":
                return result({"resultType":"complete","supportedVersions":[*VERSIONS,MODERN],
                               "capabilities":CAPS,
                               "_meta":{"io.modelcontextprotocol/serverInfo":SERVER_INFO},
                               "cacheScope":"private","ttlMs":0})
            if method=="ping":return result({})
            if method=="tools/list":
                return result({"tools":[{"name":name,**schema} for name,schema in TOOLS.items()]})
            if method!="tools/call":return error(-32601,"Unsupported method")
            name=params.get("name")
            trace=mcp_monitor_begin(name,params.get("arguments",{}))
            try:
                cmd=prepare4(name,params.get("arguments",{}))
            except (OrdinaryUploadSizeError,SlotUploadSizeError) as exc:
                return error(-32602,str(exc))
            except (ValueError,TypeError):
                return error(-32602,"Invalid arguments")
            try:
                data=fail4('handoff_waiting') if blocked693(cmd) else dict(TG_HELP) if name=="browser_slot_find" and cmd.get("service")=="telegram" and cmd.get("query")=="@tg:help" else dict(VK_HELP) if name=='browser_slot_find' and cmd.get('service')=='vk' and cmd.get('query') in ('@vk','@vk:help') else vk_groups(cmd) if name=='browser_slot_click' and cmd.get('element_id')=='@vk:sync' else vk_send(cmd) if name=="browser_slot_paste_text" and cmd.get("element_id","").startswith("@vk:send:") else run628(name,cmd)
                try:discover46(name,cmd,data)
                except Exception as exc:data["article_probe_error"]=type(exc).__name__
                if data.get("ok") and cmd.get("service")=="vk" and name in ("browser_slot_read","browser_slot_find","browser_slot_type","browser_slot_paste_text"):
                    for field in (data.get("matches") or data.get("elements") or []):
                        if isinstance(field,dict) and field.get("placeholder")=="Поиск по постам" and field.get("type")=="search" and field.get("element_id"):
                            field["submit_element_id"]="@enter:"+field["element_id"]
                            field["submit_hint"]="Найти посты: после ввода вызови browser_slot_click с element_id из submit_element_id. Затем browser_slot_read."
                    if name in ("browser_slot_type","browser_slot_paste_text") and cmd.get("element_id","").startswith("neona-"):
                        data["post_search_hint"]="Только для поля «Поиск по постам» нажми Enter через browser_slot_click с element_id=@enter:"+cmd["element_id"]
                if data.get("ok") and name in ("browser_slots","browser_groups"):
                    dot=dict(id="mira",name=data.pop("dot_title","Dot"),tabs=1,tab_id="mira:dot",use="browser_read(tab_id='mira:dot'), browser_tab_find, browser_tab_paste_text then browser_tab_click(send_element_id) only if explicitly asked")
                    data["dedicated_tab"]=dot
                    if name=="browser_slots":
                        data["state_hint"]="not_open = профиль ещё не открыт. Вызови browser_slot_read с service и profile, чтобы открыть его и проверить загрузку. opened не подтверждает авторизацию."
                    if name=="browser_groups":
                        data["groups"].append(dot)
                        data["dom"]="browser_page: controls, links, headings, tables, frames, search; browser_action with refs. Use browser_read for Dot."
                if name=="browser_slot_read" and data.get("ok"):
                    data["hint"]="VK: browser_slot_find @posts:text for post menus, @viewport, @zoom:85. Check headers + destination first. Use element_id directly with browser_slot_paste_text / browser_slot_click. More via browser_slot_find. For file_upload inspect_only=true paths=[]."
                    data["elements"]=[{k:v for k,v in e.items() if v or k=="editable"} for e in data.get("elements",[])]
                if name=="browser_slot_file_upload" and data.get("inspection"):
                    for e in data["inspection"].get("inputs",[]):e.pop("outer",None);e.pop("parents",None)
                    for e in data["inspection"].get("controls",[]):e.pop("className",None)
                if name=="browser_tabs" and data.get("ok") and not any(t.get("tab_id")=="mira:dot" for t in data.get("tabs",[])):
                    data["hint"]="Для вкладок без группы доступны browser_page, browser_read и browser_tab_find. Для изменений используйте именованную группу." if any(t.get("tab_id","").startswith("ordinary:owner:") for t in data["tabs"]) else "Use title + tab_id to identify working tabs. A temporary agent tab with close_reason=null has next_tool/next_arguments for exact close; it will still check unsaved input and ongoing work. If close_reason is present, keep the tab. Use browser_page→browser_action for site controls."
                if name=="browser_page" and cmd.get("tab_id","").startswith("ordinary:owner:") and data.get("ok"):
                    data["hint"]="Вкладка без группы. Используйте browser_page и browser_tab_find для чтения. Для действий нужна именованная группа."
                if name=='browser_action' and cmd.get('action') in ('click','activate_tab','close_tab'):
                    if data.get('error')=='activation_required':
                        data.update(next_tool='browser_action',next_arguments=dict(action='activate_tab',tab_id=cmd['tab_id']),dispatched=False,verified=False)
                    elif cmd['action']=='close_tab' and data.get('ok'):
                        data.update(verified=True,next_tool='browser_tabs',next_arguments=dict(group=cmd['tab_id'].split(':')[1]))
                    elif cmd['action']=='click':
                        data.update(verified=False,next_tool='browser_page',next_arguments=dict(action='controls',tab_id=cmd['tab_id']))
                if name!='browser_ops':
                    enrich_vk671(name,cmd,data)
                    enrich_recovery675(name,cmd,data)
                suggestion694(cmd,data)
                recent.append(time.strftime("%H:%M:%S")+" "+str(cmd.get("action",name))+" "+("OK" if data.get("ok") else "failed"))
                if name=="browser_groups" and data.get("ok"):data["mcp"]={"version":VERSION,"tools":list(TOOLS),"count":len(TOOLS)}
                # Preserve the already-connected browser_read tool for ChatGPT.
                # The dedicated browser_account action may not yet be cached by
                # ChatGPT, so attach its verified visible-menu result to reads.
                if name=="browser_read" and data.get("ok") is True and not (ROOT4/(cmd["tab_id"].split(":")[1]+".mode")).exists() and data.get("host") in ("chatgpt.com","www.chatgpt.com"):
                    profile_cmd={"id":uuid.uuid4().hex,"op":"account_tab","tab_id":cmd["tab_id"]}
                    try:
                        account_result=bridge(profile_cmd)
                        if account_result.get("ok") is True:
                            data["account"]=account_result.get("account",{})
                    except Exception:
                        # Page text still succeeds if profile menu is unavailable.
                        data["account"]={"login_state":"unavailable"}
                content=[{"type":"text","text":json.dumps(data,ensure_ascii=False)}]
                if (cmd.get("action") in ("viewport","crop","full") or name in {"browser_slot_screenshot","browser_tab_screenshot"} or
                    (name=="browser_slot_find" and cmd.get("query") in ("@visual.screenshot","@attachment","@save"))) and data.get("ok"):
                    # Only allow the browser's own screenshots in its isolated temp folder.
                    root=(Path(tempfile.gettempdir())/"neona-browser-mcp-visual").resolve()
                    p=Path(data.get("image_path","")).resolve(strict=True)
                    if p.parent!=root or not p.name.startswith("NeonaVisual-") or p.suffix.lower()!=".jpg":
                        raise ValueError("Invalid browser capture path")
                    img=p.read_bytes()
                    if not (100<=len(img)<=6*1024*1024 and img[:2]==bytes((255,216))):
                        raise ValueError("Invalid browser capture bytes")
                    content.append({"type":"image","data":base64.b64encode(img).decode("ascii"),"mimeType":"image/jpeg"})
                if name=="browser_slot_find" and cmd.get("query","").startswith("@audio:") and data.get("ok"):
                    content.append(dict(type="audio",mimeType="audio/wav",data=base64.b64encode(Path(data["path"]).read_bytes()).decode("ascii")))
                return result({"content":content,"structuredContent":data,"isError":not data["ok"]})
            except Exception:
                # The underlying OS process info, credentials, and page data
                # are never included in HTTP errors or stdout.
                info={"ok":False,"error":"browser_bridge_unavailable"}
                recent.append(time.strftime("%H:%M:%S")+" "+str(name)+" browser_bridge_unavailable")
                return result({"content":[{"type":"text","text":json.dumps(info)}],
                               "structuredContent":info,"isError":True})
        except (ValueError,TypeError,UnicodeError,OSError,json.JSONDecodeError):
            return self.reply(400)
        finally:
            mcp_monitor_finish(trace,"interrupted")

# Local monitor is not served on the MCP/tunnel listener.
MONITOR_PORT=18788
class MonitorHandler(Handler):
    def boundary(self):
        hosts=self.headers.get_all("Host",[])
        origins=self.headers.get_all("Origin",[])
        allowed={f"127.0.0.1:{MONITOR_PORT}"}
        return (self.client_address[0]=="127.0.0.1" and len(hosts)==1 and hosts[0].lower() in allowed
                and (not origins or len(origins)==1 and origins[0].lower() in {"http://"+x for x in allowed})
                and self.headers.get("Transfer-Encoding") is None)
    def do_GET(self):
        if not self.boundary():return self.reply(403)
        if self.path=="/activity/events":return self.reply(200,mcp_monitor_snapshot())
        if self.path=="/activity":
            data=MCP_MONITOR_HTML.encode("utf-8")
            self.send_response(200)
            self.send_header("Content-Type","text/html; charset=utf-8")
            self.send_header("Content-Length",str(len(data)))
            self.send_header("Cache-Control","no-store")
            self.send_header("X-Frame-Options","DENY")
            self.send_header("X-Content-Type-Options","nosniff")
            self.send_header("Content-Security-Policy","default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; frame-ancestors 'none'")
            self.send_header("Connection","close")
            self.end_headers();self.wfile.write(data);self.close_connection=True
            return
        return self.reply(404)
    def reject_write(self):
        # Keep the read-only monitor read-only. Drain only a small, bounded
        # legitimate loopback request so Windows does not reset the 405 response.
        lengths=self.headers.get_all("Content-Length",[])
        if self.boundary() and len(lengths)==1 and lengths[0].isdigit() and len(lengths[0])<=4:
            count=int(lengths[0])
            if 0<count<=4096:
                try:
                    self.connection.settimeout(1)
                    self.rfile.read(count)
                except OSError:
                    pass
        return self.reply(405)
    def do_POST(self):return self.reject_write()
    def do_DELETE(self):return self.reject_write()

def main():
    s=Endpoint(("127.0.0.1",PORT),Handler)
    # A busy optional monitor port must not stop MCP or the browser.
    try:
        monitor=ThreadingHTTPServer(("127.0.0.1",MONITOR_PORT),MonitorHandler)
        threading.Thread(target=monitor.serve_forever,daemon=True).start()
    except OSError:
        pass
    import sys,os
    if len(sys.argv)==2 and re.fullmatch('[0-9a-f]{32}',sys.argv[1]):
        (Path(os.environ['LOCALAPPDATA'])/'NeonaBrowserControl'/'OpenAI'/sys.argv[1]).touch()
        threading.Thread(target=lambda:(sys.stdin.buffer.read(),os._exit(0)),daemon=True).start()
    for fn in (pulse693,scheduler693):threading.Thread(target=fn,daemon=True).start()
    s.serve_forever(poll_interval=0.25)

if __name__=="__main__":
    main()
