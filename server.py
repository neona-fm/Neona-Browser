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
VERSION="1.1.6"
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
        "description":"Attach 1–8 existing absolute local files to an explicitly selected communication slot via its own WebView2 file input and Chromium DevTools. Does not open native dialogs or send the message. inspect_only=true previews file input candidates without attaching anything.",
        "inputSchema":{"type":"object","properties":{
            "service":{"type":"string","enum":["telegram","whatsapp","max","vk","instagram"]},
            "profile":{"type":"string","enum":["work","personal"]},
            "paths":{"oneOf":[{"type":"string"},{"type":"array","items":{"type":"string"},"minItems":1,"maxItems":8}]},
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
tab_schema("file_upload","Прикрепить 1–8 локальных файлов к обычной вкладке. Сначала inspect_only=true без paths. Для выбора поля передать element_id из inputs. Сайт может сразу начать загрузку.",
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
ACT4="download cancel_download feed format insert point_click point_double point_hover point_drag accept_dialog dismiss_dialog cleanup scroll click double hover drag key fill clear check select verify document resource full crop navigate reload back forward close_tab move_tab new_tab create_group rename_group close_group acquire release".split()
for key,actions,desc in [
 ("browser_page",READ4,"Read ordinary tab text in chunks, search, list controls and refs, links, images, tables, errors or wait. offset starts at 0. Use exact tab_id. frames gives frame IDs for frame parameter. viewport returns shot for point actions. transfers tracks downloads. opened gives popup tab. dialog checks JS dialog."),
 ("browser_action",ACT4,"document without ref saves current .pdf up to 8 MiB. Manage named groups and ordinary tabs. Use ref from browser_page, target for drag. group is exact group ID. acquire returns a lease token for exclusive changes. Only close temporary agent tabs or empty agent groups. point_click/hover/double/drag need viewport shot and image x,y, plus x2,y2 for drag. download uses link/button ref, cancel_download uses job. format value bold/italic/underline/strikeThrough/undo/redo/insertOrderedList/insertUnorderedList/removeFormat. feed scrolls up to limit steps.")]:
    props={k:{"type":"string"} for k in "tab_id group label url query ref target key value lease agent frame shot job".split()}
    props.update(action={"type":"string","enum":actions},checked={"type":"boolean"})
    for k in ("delta","limit","offset","timeout_ms","x","y","x2","y2"):props[k]={"type":"integer"}
    TOOLS[key]={"description":desc,"inputSchema":{"type":"object","properties":props,"required":["action"],"additionalProperties":False},"annotations":{"readOnlyHint":key=="browser_page","destructiveHint":key=="browser_action","openWorldHint":True}}
TOOLS["browser_diagnostics"]={"description":"Live Neona version, server tool names, leases and recent actions without page data","inputSchema":{"type":"object","properties":{},"additionalProperties":False},"annotations":{"readOnlyHint":True,"openWorldHint":False}}
def prepare4(name,args):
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
    active=[dict(group=g,agent=v[1],seconds=int(v[2]-now)) for g,v in list(leases.items()) if v[2]>now]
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
            if token and not l and op!="acquire" and g==group:return fail4("lease_expired")
            if l and not read and token!=l[0]:return fail4("group_busy")
            if l and token==l[0]:leases[g]=(token,l[1],time.monotonic()+120)
        if re.fullmatch("[a-f0-9]{32}|owner",group):
            try:
                who=re.sub(r'[^а-яА-ЯёЁa-zA-Z0-9 ._-]','',str(c.get('agent') or leases.get(group,('', 'AI'))[1]))[:32]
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
            leases.pop(group,None);return dict(ok=True)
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
            if n<=0 or n>52428800:
                raise ValueError("Unsupported file size")
            total+=n
            if total>52428800:
                raise ValueError("Files exceed upload limit")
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
            if n<=0 or n>52428800:
                raise ValueError("Unsupported file size")
            total+=n
            if total>52428800:
                raise ValueError("Files exceed upload limit")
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
        if not isinstance(eid,str) or not (eid in ("active","active_editable") or re.fullmatch(r"neona-[a-f0-9]{10}-[0-9]+",eid)):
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
        if not (name=="browser_slot_click" and args["service"]=="telegram" and re.fullmatch(r"@article:(?:(?:context|delete):[0-9]{1,22}|attach|new|schedule|calendar|queue|caret:[0-9]{1,4}(?::[0-9]{1,6})?|pick:[0-9a-f]{12}|confirm:[0-9a-f]{12})",args["element_id"])) and not (name=="browser_slot_click" and args["service"]=="vk" and re.fullmatch(r"@enter:neona-[a-f0-9]{10}-[0-9]+",args["element_id"])) and not (name=="browser_slot_click" and args["service"]=="instagram" and re.fullmatch(r"https://(?:www[.])?instagram[.]com/(?:p|reel|tv)/[A-Za-z0-9_-]{1,48}/?",args["element_id"])) and not re.fullmatch(r"neona-[a-f0-9]{10}-[0-9]+",args["element_id"]):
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


class Endpoint(ThreadingHTTPServer):
    daemon_threads=True
    allow_reuse_address=False
    def server_bind(self):
        if hasattr(socket,"SO_EXCLUSIVEADDRUSE"):
            self.socket.setsockopt(socket.SOL_SOCKET,socket.SO_EXCLUSIVEADDRUSE,1)
        super().server_bind()
    def handle_error(self,request,address):
        pass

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
                if modern:v["resultType"]="complete"
                self.reply(200,{"jsonrpc":"2.0","id":rid,"result":v})
            def error(code,message):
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
            try:
                cmd=prepare4(name,params.get("arguments",{}))
            except (ValueError,TypeError):
                return error(-32602,"Invalid arguments")
            try:
                data=run628(name,cmd)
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
                    data["hint"]="Для вкладок без группы доступны browser_page, browser_read и browser_tab_find. Для изменений используйте именованную группу." if any(t.get("tab_id","").startswith("ordinary:owner:") for t in data["tabs"]) else "browser_page(action=controls,tab_id,query optional) → browser_action(tab_id,ref,action). Use exact ref, verify effect. For long lists use next as offset."
                if name=="browser_page" and cmd.get("tab_id","").startswith("ordinary:owner:") and data.get("ok"):
                    data["hint"]="Вкладка без группы. Используйте browser_page и browser_tab_find для чтения. Для действий нужна именованная группа."
                recent.append(time.strftime("%H:%M:%S")+" "+str(cmd.get("action",name))+" "+("OK" if data.get("ok") else str(data.get("error","failed"))[:60]))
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
                    data["hint"]="Для вкладок без группы доступны browser_page, browser_read и browser_tab_find. Для изменений используйте именованную группу." if any(t.get("tab_id","").startswith("ordinary:owner:") for t in data["tabs"]) else "browser_page(action=controls,tab_id,query optional) → browser_action(tab_id,ref,action). Use exact ref, verify effect. For long lists use next as offset."
                recent.append(time.strftime("%H:%M:%S")+" "+str(name)+" browser_bridge_unavailable")
                return result({"content":[{"type":"text","text":json.dumps(info)}],
                               "structuredContent":info,"isError":True})
        except (ValueError,TypeError,UnicodeError,OSError,json.JSONDecodeError):
            return self.reply(400)

def main():
    s=Endpoint(("127.0.0.1",PORT),Handler)
    import sys,os
    if len(sys.argv)==2 and re.fullmatch('[0-9a-f]{32}',sys.argv[1]):
        (Path(os.environ['LOCALAPPDATA'])/'NeonaBrowserControl'/'OpenAI'/sys.argv[1]).touch()
        threading.Thread(target=lambda:(sys.stdin.buffer.read(),os._exit(0)),daemon=True).start()
    s.serve_forever(poll_interval=0.25)

if __name__=="__main__":
    main()