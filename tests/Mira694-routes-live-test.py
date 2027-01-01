import pathlib,sys,tempfile,os,runpy
with tempfile.TemporaryDirectory() as d:
 os.environ['LOCALAPPDATA']=d;os.environ['APPDATA']=d
 m=runpy.run_path(sys.argv[1])['routes694'].__globals__
 ids=[format(i+1,'032x') for i in range(10)]
 target='ordinary:'+ids[-1]+':'+'b'*32
 regular='ordinary:'+ids[0]+':'+'c'*32
 blocked='ordinary:'+ids[1]+':'+'d'*32
 calls=[]
 def rpc(method,params):
  n=params['name'];calls.append((n,params.get('arguments',{})))
  if n=='browser_groups':return dict(structuredContent=dict(ok=True,groups=[dict(id='owner',name='Owner',tabs=1)]+[dict(id=g,name='Group '+str(i),tabs=1 if i in (0,1,9) else 0) for i,g in enumerate(ids)]))
  if n=='browser_tabs':
   g=params['arguments']['group'];t={ids[-1]:target,ids[0]:regular,ids[1]:blocked}[g]
   return dict(structuredContent=dict(ok=True,blocked_tab_ids=[blocked] if t==blocked else [],tabs=[dict(tab_id=t,owner='agent_temporary' if t==target else 'owner_or_unknown',url='https://example.com/path?secret=value')]))
  if n=='browser_ops':return dict(structuredContent=dict(ok=True,groups=[dict(name='First only',available=True,tabs=[dict(tab_id=regular,owner='owner_or_unknown',url='https://example.com/')])]))
  raise ValueError(n)
 m['rpc']=rpc
 routes=m['routes694']()
 assert target in routes and regular in routes and blocked not in routes, 'RED: owner provenance strings/capped state hide permitted tabs'
 assert all('secret' not in x and 'path' not in x for x in routes.values())
 print('PASS actual owner provenance, all named groups, blocked tabs excluded')
