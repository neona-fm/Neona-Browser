import sys,os,tempfile,runpy,json
with tempfile.TemporaryDirectory() as d:
 os.environ['LOCALAPPDATA']=d
 m=runpy.run_path(sys.argv[1])['ops693'].__globals__
 g='a'*32;other='b'*32
 seen=[];native={}
 def bridge(c):
  seen.append(dict(c))
  if c['op']=='groups':return dict(ok=True,groups=[dict(id=g,name='QA'),dict(id=other,name='Other')])
  assert c['op']=='activity_aux'
  if c['action']=='open':
   if native:return dict(ok=False,error='activity_busy')
   native.update(group=c['group'],view=c['view']);return dict(ok=True,state='open',view=c['view'])
  if c['group']!=native.get('group') or c['view']!=native.get('view'):return dict(ok=False,error='activity_not_owned')
  if native.get('adopted'):return dict(ok=False,error='activity_owned_by_user')
  if c['action']=='close':native.clear();return dict(ok=True,state='closed',verified=True)
  return dict(ok=True,state='open')
 m['bridge']=bridge
 def call(**c):return m['ops693'](m['valid693'](c))
 try:call(action='activity_open',group='owner');raise RuntimeError('owner accepted')
 except ValueError:pass
 a=call(action='activity_open',group=g);assert a['ok'] and a['ticket'] and a['claim'] and a['next_arguments']['action']=='activity_close'
 assert not call(action='activity_close',group=other,ticket=a['ticket'],claim=a['claim'])['ok']
 assert not call(action='activity_close',group=g,ticket=a['ticket'],claim='1'*32)['ok']
 assert native
 assert call(action='activity_status',group=g,ticket=a['ticket'],claim=a['claim'])['state']=='open'
 assert not call(action='activity_open',group=other)['ok']
 native['adopted']=True;assert not call(action='activity_close',group=g,ticket=a['ticket'],claim=a['claim'])['ok'] and native
 native.clear()
 z=call(action='activity_open',group=g);assert z['ok']
 assert call(action='activity_close',group=g,ticket=z['ticket'],claim=z['claim'])['verified'] and not native
 assert not call(action='activity_close',group=g,ticket=z['ticket'],claim=z['claim'])['ok']
 assert all('claim' not in x for x in seen)
 print('PASS group scope, private capability, one view, owner adoption, exact close')
