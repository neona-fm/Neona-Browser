import pathlib,socket,threading,runpy,tempfile,os,sys
from http.server import ThreadingHTTPServer
with tempfile.TemporaryDirectory() as d:
 os.environ['LOCALAPPDATA']=d
 m=runpy.run_path(sys.argv[1])['MonitorHandler'].boundary.__globals__
 server=ThreadingHTTPServer(('127.0.0.1',0),m['MonitorHandler']);port=server.server_port;m['MONITOR_PORT']=port
 th=threading.Thread(target=server.serve_forever,daemon=True);th.start()
 try:
  with socket.create_connection(('127.0.0.1',port),timeout=3) as s:
   s.sendall(('POST /activity/events HTTP/1.1\r\nHost: 127.0.0.1:%d\r\nContent-Length: 10\r\nContent-Type: application/json\r\nConnection: close\r\n\r\n'%port).encode()+b'12345')
   s.settimeout(.15)
   try:x=s.recv(1)
   except socket.timeout:x=b''
   assert not x,'RED: rejection closed before permitted small body arrived'
   s.sendall(b'67890');s.settimeout(2)
   r=s.recv(4096)
   assert b' 405 ' in r,r
   assert not m['mcp_monitor_snapshot']()['events']
  print('PASS short rejected POST drained, 405, no event or action')
 finally:server.shutdown();server.server_close()
