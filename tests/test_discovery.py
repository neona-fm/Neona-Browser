"""Check initialize and discovery on an ephemeral loopback listener with no live browser."""
import os,sys,runpy,threading,tempfile,json,http.client,hashlib
from pathlib import Path
with tempfile.TemporaryDirectory() as tmp:
 os.environ.update(LOCALAPPDATA=tmp,APPDATA=tmp)
 m=runpy.run_path('server.py')['prepare4'].__globals__
 assert m['EXPECTED_SHA256']==hashlib.sha256(Path('NeonaBrowser.exe').read_bytes()).hexdigest()
 assert m['PORT']==18787 and m['MONITOR_PORT']==18788
 server=m['ThreadingHTTPServer'](('127.0.0.1',0),m['Handler'])
 m['PORT']=server.server_port
 threading.Thread(target=server.serve_forever,daemon=True).start()
 def rpc(name,args):
  c=http.client.HTTPConnection('127.0.0.1',m['PORT'],timeout=5)
  c.request('POST','/mcp',json.dumps(dict(id=1,jsonrpc='2.0',method=name,params=args)),{'Content-Type':'application/json'})
  v=json.loads(c.getresponse().read());c.close()
  return v['result']
 try:
  info=rpc('initialize',dict(protocolVersion='2025-06-18',capabilities={},clientInfo={'name':'fixture','version':'2'}))
  assert info['serverInfo']['version']=='2.0.0'
  t=rpc('tools/list',{})['tools']
  expected=json.loads(Path('tools.json').read_bytes())
  assert len(t)==23 and expected==dict(version='2.0.0',tools={x['name']:{k:v for k,v in x.items() if k!='name'} for x in t})
  assert 'browser_ops' in expected['tools'] and 'activate_tab' in expected['tools']['browser_action']['inputSchema']['properties']['action']['enum']
  print('PASS initialize + exact tools/list 23')
 finally:server.shutdown();server.server_close()
