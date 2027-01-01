import os,json,tempfile,runpy,sys,time,threading,subprocess
from datetime import datetime,timezone,timedelta
from pathlib import Path
from unittest.mock import patch
with tempfile.TemporaryDirectory() as d:
 os.environ['LOCALAPPDATA']=d
 m=runpy.run_path('server.py')['pulse693'].__globals__
 o=runpy.run_path('LocalTools.py')
 assert m['journal_state']=='ok'
 g='a'*32;t='ordinary:'+g+':'+'b'*32
 def fake(c):
  if c['op']=='slots':return dict(ok=True,slots=[dict(slot_id='vk:work',state='opened',initialized=True)])
  if c['op']=='groups':return dict(ok=True,groups=[dict(id=g,name='Work')])
  if c['op']=='tabs':return dict(ok=True,tabs=[dict(tab_id=t,state='loaded',url='https://chatgpt.com/c/'+'1'*36+'?private#secret')])
  raise AssertionError(c)
 m['bridge']=fake
 def start():return m['mcp_monitor_begin']('browser_page',dict(action='controls',tab_id=t,value='SECRET',claim='SECRET',url='https://chatgpt.com/?SECRET'))
 def snap():return m['mcp_monitor_snapshot']()
 def now():return datetime.now(timezone.utc)
 def ux(delta=0):
  data=snap();clock=now()+timedelta(seconds=delta);data['observed_utc']=clock.isoformat()
  return m['ux694'](data,clock)
 def call(**c):return m['ops693'](m['valid693'](c))
 i=start();m['mcp_monitor_finish'](i,'ok')
 assert ux()[0]['kind']=='recent' and ux(44) and not ux(45)
 i=start();assert ux(100)[0]['kind']=='running'
 old=snap();assert not m['ux694'](old,now()+timedelta(seconds=12))
 with m['LOCK4']:
  results=[];th=threading.Thread(target=lambda:results.extend(ux()));th.start();th.join(1)
  assert results[0]['kind']=='running'
 m['mcp_monitor_finish'](i,'error');assert all(z['kind']!='running' for z in m['ux694'](old,now()))
 assert ux()[0]['kind']=='error' and not ux(30)
 m['scopes693'][g]=t;m['leases'][g]=('f'*32,'unknown',time.monotonic()+100)
 assert ux()[-1]['kind']=='reserved'
 m['leases'][g]=('f'*32,'unknown',0);assert not any(r['kind']=='reserved' for r in ux())
 m['leases'][g]=('f'*32,'unknown',time.monotonic()+100)
 h=call(action='request',tab_id=t,lease='f'*32,reason='captcha')
 assert ux()[0]['state']=='pending'
 assert not call(action='accept',ticket=h['ticket'],claim='d'*32)['ok']
 x=call(action='accept',ticket=h['ticket'],claim=h['claim']);assert ux()[0]['state']=='accepted'
 assert call(action='resume',ticket=h['ticket'],lease=x['lease'])['state']=='resumed'
 w=call(action='request',slot_id='vk:work',reason='human_check')
 assert ux()[0]['route']=='vk:work'
 with patch.object(m['time'],'sleep',side_effect=StopIteration):
  try:m['pulse693']()
  except StopIteration:pass
 feed=(m['JDIR']/'activity694.json').read_text()
 assert w['ticket'] in feed and w['claim'] not in feed and x['lease'] not in feed
 m['HAND693'][w['ticket']]['_until']=0
 assert not any(r['kind']=='waiting' for r in ux())
 info={'ok':False,'error':'captcha'};m['suggestion694'](dict(tab_id=t),info)
 assert info['help_request']['next_arguments']['tab_id']==t and not any(r['kind']=='waiting' for r in ux())
 assert 'private' not in json.dumps(call(action='state'))
 out=o['export694']();assert out['count']==2 and out['events'][1]['correlation_id']==i
 assert not any(k in json.dumps(out) for k in ('SECRET','claim','https://','ticket','lease','title','ref','text','group_name'))
 p=m['JFILE'];rows=json.loads(p.read_bytes());rows[0]['claim']='hidden';p.write_text(json.dumps(rows))
 try:o['export694']();assert False
 except ValueError:pass
 print('PASS short/long/lock, 45/30/12, lease expiry, scoped claim, slot, redaction, export')
