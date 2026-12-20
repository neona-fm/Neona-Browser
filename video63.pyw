from pathlib import Path
import sys,os,re,json,subprocess
lib=Path(__file__).parent/'VideoLib63'
sys.path.insert(0,str(Path(__file__).parent/'VideoLib63'))
folder=Path(sys.argv[1])
def report(**data):
    f=folder/'state.new'
    f.write_text(json.dumps(data),encoding='utf8')
    f.replace(folder/'state.json')
def hook(d):
    if (folder/'cancel').exists():raise RuntimeError('cancel')
    if d.get('status')=='downloading':
        report(state='working',size=d.get('downloaded_bytes',0))
try:
    import yt_dlp
    u=(folder/'url.txt').read_text(encoding='utf-8-sig').strip()
    if not re.fullmatch(r'https://(?:vkvideo\.ru/(?:video|clip)-?\d+_\d+|ok\.ru/video/\d+)',u):raise ValueError()
    import threading
    def watch():
        while not threading.Event().wait(1):
            if (folder/'cancel').exists():os._exit(3)
    threading.Thread(target=watch,daemon=True).start()
    options={'outtmpl':str(folder/'media.%(ext)s'),'windowsfilenames':True,'noplaylist':True,'quiet':True,'no_warnings':True,'progress_hooks':[hook],'retries':2,'socket_timeout':20,'overwrites':False,'format':'bv[ext=mp4][height<=1080]+ba[ext=m4a]/b[ext=mp4]/bv+ba/b','merge_output_format':'mp4','ffmpeg_location':str(lib),'cachedir':False,'max_filesize':1073741824,'nopart':False,'concurrent_fragment_downloads':3}
    with yt_dlp.YoutubeDL(options) as y:
        info=y.extract_info(u.replace('ok.ru/video/', 'ok.ru/videoembed/'),download=False)
        if info.get('is_live') or info.get('_type') in ('playlist','multi_video'):raise ValueError()
        y.process_ie_result(info,download=True)
    file=next(p for p in folder.iterdir() if p.name in ('media.mp4','media.webm','media.mkv'))
    probe=subprocess.run([str(lib/'ffprobe.exe'),'-v','error','-show_entries','stream=codec_type,width,height:format=duration','-of','json',str(file)],creationflags=subprocess.CREATE_NO_WINDOW,capture_output=True,timeout=25,check=True)
    d=json.loads(probe.stdout)
    if not any(t['codec_type']=='video' and t.get('width') for t in d['streams']):raise ValueError()
    dur=float(d['format']['duration'])
    if dur<=0 or dur+3<float(info.get('duration') or 0):raise ValueError()
    report(state='done',name=file.name,size=file.stat().st_size,duration=dur)
except Exception as e:
    report(state='error',reason=type(e).__name__)
    sys.exit(1)
