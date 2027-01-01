"""Offline local UI smoke. No real client files or connections."""
import os,sys,tempfile,runpy,json,io
from pathlib import Path
from unittest.mock import patch
import tkinter as tk
from tkinter import filedialog,messagebox,ttk
with tempfile.TemporaryDirectory() as temp:
 os.environ.update(APPDATA=temp,LOCALAPPDATA=temp)
 m=runpy.run_path('server.py')['pulse693'].__globals__
 o=runpy.run_path('LocalTools.py')['desktop694'].__globals__
 assert m['ROOT4']==o['ROOT']==Path(temp)/'NeonaBrowserControl'
 assert m['PORT']==18787 and m['MONITOR_PORT']==18788
 assert m['VERSION']=='2.0.0' and set(m['TOOLS'])==set(o['TOOLS']) and len(m['TOOLS'])==23
 assert o['END']=='http://127.0.0.1:18787/mcp'
 p=o['CLIENTS']['Code'];p.parent.mkdir(parents=True);p.write_bytes(b'{"servers":{}}')
 for mode,reply in [('preview',''),('apply',''),('apply','APPLY'),('rollback','ROLLBACK')]:
  o['config']('Code',mode,lambda _:reply)
  assert ('neona' in json.loads(p.read_bytes())['servers'])==(reply=='APPLY')
 run=m['mcp_monitor_begin']('browser_page',dict(action='controls',text='SECRET'))
 m['mcp_monitor_finish'](run,'error',dict(error='effect_unknown'))
 dest=Path(temp)/'export.json'
 with patch.object(filedialog,'asksaveasfilename',return_value=str(dest)),patch.object(messagebox,'showinfo'),patch.object(messagebox,'showerror',side_effect=AssertionError):
  o['desktop694']('export')
 assert 'SECRET' not in dest.read_text('utf8') and json.loads(dest.read_bytes())['events'][0]['error']=='effect_unknown'
 m['bridge']=lambda c:dict(ok=True,slots=[dict(slot_id='vk:work',initialized=True,state='opened')])
 w=m['ops693'](dict(action='request',slot_id='vk:work',reason='human_check'))
 def mockrpc(method,params):
  assert method=='tools/call'
  return {'structuredContent':m['ops693'](m['valid693'](params['arguments']))}
 o.update(health=lambda:None,rpc=mockrpc)
 def respond(root):
  root.withdraw()
  panel=root.winfo_children()[0]
  field=next(c for c in panel.winfo_children() if isinstance(c,ttk.Entry))
  yes=panel.winfo_children()[-1].winfo_children()[0]
  assert field.cget('show') and m['HAND693'][w['ticket']]['state']=='pending'
  field.insert(0,w['claim']);yes.invoke()
  assert m['HAND693'][w['ticket']]['state']=='accepted'
  yes.invoke()
 with patch.object(tk.Tk,'mainloop',respond),patch.object(tk.Tk,'deiconify'),patch.object(messagebox,'showinfo'),patch.object(messagebox,'showerror',side_effect=AssertionError),patch.object(sys,'stdin',io.StringIO(w['ticket']+' vk:work\n')):
  o['desktop694']('respond')
 assert m['HAND693'][w['ticket']]['state']=='resumed'
 print('PASS Tk export, private claim, explicit accept/resume, config preview/apply/rollback, 23 tools')
