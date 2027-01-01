import tempfile,sys,subprocess,os,runpy
from datetime import datetime,timezone,timedelta
from pathlib import Path
from unittest.mock import patch
if len(sys.argv)==1:
    with tempfile.TemporaryDirectory() as root:
        for phase in ('crash','reload'):
            subprocess.run([sys.executable,'-I',__file__,phase],env=dict(os.environ,LOCALAPPDATA=root),check=True,timeout=35)
    sys.exit()
m=runpy.run_path('server.py')['pulse693'].__globals__
base='ordinary:'+'a'*32+':'
a,b,c=[base+i*32 for i in 'bcd']
def start(t):return m['mcp_monitor_begin']('browser_page',dict(action='controls',tab_id=t))
if sys.argv[1]=='crash':
    start(a)
    assert m['journal_state']=='ok'
    os._exit(0)
snap=m['mcp_monitor_snapshot']
r=snap()['events'][0]
assert r['status']=='interrupted' and r['finished_utc'] is None and r['duration_ms'] is None
recovery=datetime.fromisoformat(r['recovered_utc'])
i=start(b)
out=m['ROOT4']/'activity693.txt'
def tick(data):
    with patch.dict(m,{'mcp_monitor_snapshot':lambda:data}),patch.object(m['time'],'sleep',side_effect=StopIteration):
        try:m['pulse693']()
        except StopIteration:pass
    assert out.exists(),'pulse did not write activity693.txt'
    return set(out.read_text().splitlines())
data=snap()
assert tick(data)=={a+' error',b+' running'}
bad=dict(r,tab_id=c,recovered_utc='not-a-date')
assert tick(dict(data,events=[bad,*data['events']]))=={a+' error',b+' running'}
for age in (29,30,600):
    instant=recovery+timedelta(seconds=age)
    class Clock(datetime):
        @classmethod
        def now(cls,tz=None):return instant
    with patch.dict(m,{'datetime':Clock}):
        assert tick(dict(data,observed_utc=instant.isoformat()))==({a+' error',b+' running'} if age<30 else {b+' running'})
assert b+' running' not in tick(dict(data,observed_utc=(recovery-timedelta(seconds=13)).isoformat()))
m['mcp_monitor_finish'](i,'ok')
assert b+' running' not in tick(data)
assert r['finished_utc'] is None and r['duration_ms'] is None
assert 'Восстановлено' in m['MCP_MONITOR_HTML']
print('PASS crash/reload + unrelated running, bad timestamp, 29/30/600 seconds, stale snapshot + finished id, UI recovery')
