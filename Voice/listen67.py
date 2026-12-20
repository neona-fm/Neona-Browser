# Локальное распознавание команд Dot. Звук и расшифровки не сохраняются.
from pathlib import Path
import sys,os,queue,threading,json,re,time
os.environ['OPENBLAS_NUM_THREADS']='1'
os.environ['OMP_NUM_THREADS']='1'
os.environ['MKL_NUM_THREADS']='1'
base=Path(__file__).resolve().parent
sys.path.insert(0,str(base/'packages'))
def emit(x): print(x,flush=True)
def norm(s):return ' '.join(re.findall('[а-я]+',s.lower().replace('ё','е')))
finish=norm(sys.argv[2]) if len(sys.argv)>2 and sys.argv[2]!='--test' else 'стоп'
def decide(s,mode,wake):
    if mode=='wait' and norm(s)==wake:return 'wake'
    if mode=='record' and norm(s)==finish:return 'stop'
    return ''
def main():
    import vosk,sounddevice as sd,audioop
    vosk.SetLogLevel(-1)
    wake=norm(sys.argv[1])
    if not wake or not finish or wake==finish:return emit('phrase')
    model=vosk.Model(str(base/'vosk-model-small-ru-0.22'))
    if any(model.vosk_model_find_word(w)<0 for w in (wake+" "+finish).split()):return emit('vocabulary')
    def recognizer(mode):
        return vosk.KaldiRecognizer(model,16000)
    if '--test' in sys.argv:
        import wave
        for f in sys.argv[sys.argv.index("--test")+1:]:
            r=recognizer('wait')
            with wave.open(f) as w:
                data=audioop.ratecv(w.readframes(w.getnframes()),2,1,w.getframerate(),16000,None)[0]
            r.AcceptWaveform(data)
            s=json.loads(r.FinalResult())['text']
            emit([s,decide(s,'wait',wake),decide(s,'record',wake)])
        return
    q=queue.Queue(60)
    def control():
        for l in sys.stdin:
            if l.strip() in ('wait','record','off'):q.put(l.strip())
        os._exit(0)
    threading.Thread(target=control,daemon=True).start()
    def callback(data,frames,t,status):
        try:q.put_nowait((time.monotonic(),bytes(data)))
        except queue.Full:pass
    rate=int(sd.query_devices(kind='input')['default_samplerate'])
    mode='off';res=None;state=None
    with sd.RawInputStream(samplerate=rate,channels=1,dtype='int16',blocksize=rate//10,callback=callback):
        emit('ready')
        while True:
            x=q.get()
            if isinstance(x,str):
                mode=x;state=None
                res=recognizer(mode) if mode!='off' else None
                continue
            if mode=='off':continue
            if time.monotonic()-x[0]>4:
                res.Reset();state=None
                continue
            chunk,state=audioop.ratecv(x[1],2,1,rate,16000,state)
            if res.AcceptWaveform(chunk):
                words=json.loads(res.Result()).get('text','')
                event=decide(words,mode,wake)
                if event:
                    mode='off';res=None;emit(event)
if __name__=='__main__':
    try:main()
    except Exception as e:emit('error:'+type(e).__name__)
