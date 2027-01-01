import tempfile,os,sys,runpy,json,subprocess
from pathlib import Path
from datetime import datetime,timezone
if len(sys.argv)==1:
 with tempfile.TemporaryDirectory() as d:
  for phase in ['write','reload']:
   subprocess.run([sys.executable,'-I',__file__,phase],env=dict(os.environ,LOCALAPPDATA=d),check=True)
 sys.exit()
m=runpy.run_path('server.py')['pulse693'].__globals__
o=runpy.run_path('LocalTools.py')
tab='ordinary:'+'a'*32+':'+'b'*32
codes='effect_unknown attachment_unconfirmed_check_preview login_required captcha verify_effect handoff_waiting stale_element failed'.split()
if sys.argv[1]=='write':
 for code in codes+['arbitrary SECRET','https://example.org','unknown_safe_looking',{'claim':'SECRET'}]:
  i=m['mcp_monitor_begin']('browser_action',dict(action='click',tab_id=tab))
  m['mcp_monitor_finish'](i,'error',dict(ok=False,error=code))
  row=m['history693'](dict(step=i))[0]
  assert row['error']==(code if code in codes else 'failed'),(code,row['error'])
 i=m['mcp_monitor_begin']('browser_action',dict(action='click',tab_id=tab))
 m['mcp_monitor_finish'](i,'ok',dict(dispatched=True,verified=False))
 assert m['ux694'](m['mcp_monitor_snapshot'](),datetime.now(timezone.utc))[0]['kind']=='verify'
out=o['export694']()['events']
assert [x['error'] for x in out]==codes+['failed']*4+['dispatch_not_confirmed']
assert 'SECRET' not in json.dumps(out)
assert m['SAFE_ERRORS']==o['SAFE_ERRORS']
assert m['history693'](dict(outcome='error'))[-1]['error']=='effect_unknown'
assert not m['ops693'](dict(action='preview',step=out[0]['id']))['ok']
print('typed',sys.argv[1],'PASS')
