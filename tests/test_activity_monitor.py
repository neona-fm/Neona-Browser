import ast, json, threading, time, uuid, re, http.client
from collections import deque
from urllib.parse import urlsplit
from datetime import datetime, timezone
from http.server import BaseHTTPRequestHandler,ThreadingHTTPServer
from pathlib import Path
import sys
import runpy,tempfile,os
sandbox=tempfile.TemporaryDirectory()
os.environ['LOCALAPPDATA']=sandbox.name
module=runpy.run_path(sys.argv[1])['mcp_monitor_begin'].__globals__
for key in ('Handler','MonitorHandler','mcp_monitor_begin','mcp_monitor_finish','mcp_monitor_snapshot'):globals()[key]=module[key]
gate=threading.Event();entered=threading.Event()
def prepare4(name,args):
 if not isinstance(args,dict) or 'invalid' in args:raise ValueError('bad')
 return dict(args,id='fixture',op='work4',tab_id='ordinary:'+'a'*32+':'+'b'*32)
def run628(name,cmd):
 if cmd.get('action')=='click':entered.set();gate.wait(5)
 if cmd.get('action')=='fill':return {'ok':False,'error':'PRIVATE_TOKEN_ABC'}
 return {'ok':True,'dispatched':True,'host':'chatgpt.com'}
def discover46(*a):pass
def enrich_vk671(*a):pass
def enrich_recovery675(*a):pass
module.update({k:globals()[k] for k in ('prepare4','run628','discover46','enrich_vk671','enrich_recovery675')})
server=ThreadingHTTPServer(('127.0.0.1',0),Handler);PORT=server.server_port;threading.Thread(target=server.serve_forever,daemon=True).start()
monitor=ThreadingHTTPServer(('127.0.0.1',0),MonitorHandler);MONITOR_PORT=monitor.server_port;threading.Thread(target=monitor.serve_forever,daemon=True).start()
module.update(PORT=PORT,MONITOR_PORT=MONITOR_PORT)
def request(path,body=None,headers=None):
 c=http.client.HTTPConnection('127.0.0.1',MONITOR_PORT if path.startswith('/activity') else PORT,timeout=10);h=headers or {};c.request('POST' if body is not None else 'GET',path,json.dumps(body).encode() if body is not None else None,headers={'Content-Type':'application/json',**h});r=c.getresponse();data=r.read();c.close();return r.status,data
try:
 assert request('/activity')[0]==200
 c=http.client.HTTPConnection('127.0.0.1',PORT,timeout=5);c.request('GET','/activity/events');assert c.getresponse().status==404;c.close()
 assert request('/activity/events',{'test':1})[0]==405
 assert request('/activity/events',headers={'Origin':'https://example.com'})[0]==403
 assert request('/activity/events',headers={'Host':'evil.example'})[0]==403
 b={'jsonrpc':'2.0','id':1,'method':'tools/call','params':{'name':'browser_action','arguments':{'action':'click','url':'https://chatgpt.com/SECRET_QUERY?token=PRIVATE_TOKEN_ABC','text':'PRIVATE_TEXT_ABC','group':'privatepayload'}}}
 t=threading.Thread(target=lambda:request('/mcp',b));t.start();assert entered.wait(3)
 first=json.loads(request('/activity/events')[1]);assert first['running']==1 and first['events'][0]['status']=='running' and first['events'][0]['host']=='chatgpt.com';assert 'PRIVATE' not in json.dumps(first) and 'SECRET_QUERY' not in json.dumps(first) and 'privatepayload' not in json.dumps(first)
 gate.set();t.join(3);assert not t.is_alive();snap=json.loads(request('/activity/events')[1]);assert snap['running']==0 and snap['events'][0]['status']=='ok' and snap['events'][0]['duration_ms']>=0
 b['params']['arguments']={'action':'fill','text':'PRIVATE_TEXT_ABC'};assert request('/mcp',b)[0]==200;snap=json.loads(request('/activity/events')[1]);assert snap['events'][0]['status']=='error' and 'PRIVATE' not in json.dumps(snap)
 b['params']['arguments']={'action':'click','invalid':True};assert request('/mcp',b)[0]==200;snap=json.loads(request('/activity/events')[1]);assert snap['events'][0]['status']=='invalid'
 before=len(snap['events']);request('/activity/events');assert len(json.loads(request('/activity/events')[1])['events'])==before
 for i in range(310):r=mcp_monitor_begin('browser_action',{'action':'read'});mcp_monitor_finish(r,'ok')
 assert len(mcp_monitor_snapshot()['events'])==300
 print('PASS live start/end, errors, invalid arguments, no secret data, bounded ring, HTTP origin/host boundary, monitor does not log itself')
finally: server.shutdown();server.server_close();monitor.shutdown();monitor.server_close()
