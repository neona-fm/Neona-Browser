import os,sys,tempfile,pathlib,runpy,json
with tempfile.TemporaryDirectory() as td:
 os.environ['LOCALAPPDATA']=td;os.environ['APPDATA']=td
 p=pathlib.Path(sys.argv[1]).resolve()
 m=runpy.run_path(str(p))['job_plan694'].__globals__
 key='ordinary:'+'a'*32+':'+'b'*32
 owner='ordinary:owner:'+'d'*32
 def fake_rpc(method,params):
  if params['name']=='browser_groups':return dict(structuredContent=dict(ok=True,groups=[dict(id='a'*32,name='Рабочая',tabs=1),dict(id='owner',name='Без группы',tabs=1)]))
  assert params['name']=='browser_tabs' and params['arguments']['group']=='a'*32
  return dict(structuredContent=dict(ok=True,blocked_tab_ids=[],tabs=[dict(tab_id=key,owner='owner_or_unknown',url='https://example.com/secret?q=private')]))
 m['rpc']=fake_rpc
 routes=m['routes694']()
 assert list(routes)==[key] and 'example.com' in routes[key] and 'private' not in routes[key]
 old=[]
 rows=m['job_plan694'](old,'new',routes,tab=key,seconds=300)
 assert not old and rows[0]['enabled']==False
 enabled=m['job_plan694'](rows,'enable',routes,selected=0);assert enabled[0]['enabled'] and not rows[0]['enabled']
 assert not m['job_plan694'](enabled,'disable',{},selected=0)[0]['enabled']
 for action in (lambda:m['job_plan694'](rows,'new',routes,tab=owner),lambda:m['job_plan694'](rows,'run',routes,selected=0),lambda:m['job_plan694'](rows,'enable',{},selected=0)):
  try:action();raise RuntimeError('accepted invalid')
  except ValueError:pass
 before,orig=m['read_jobs694']();assert before is None and orig==[]
 m['store_jobs694'](before,rows);b,got=m['read_jobs694']();assert got==rows
 try:m['store_jobs694'](None,enabled);raise RuntimeError('overwrote')
 except FileExistsError:pass
 print('PASS safe route labels, draft creation disabled, explicit actions, invalid routes, no overwrite')
 # Actual GUI creation (isolated synthetic data, no real config or service)
 if p.name=='LocalTools.py':
  runtime=p.parent/'runtime';os.environ['TCL_LIBRARY']=str(runtime/'tcl'/'tcl8.6');os.environ['TK_LIBRARY']=str(runtime/'tcl'/'tk8.6')
 import tkinter as tk
 from tkinter import ttk,messagebox
 m['health']=lambda:None
 for mode in ('connect','jobs'):
  root=tk.Tk();root.withdraw()
  m['settings694'](mode,root,tk,ttk,messagebox);root.withdraw()
  root.update_idletasks();root.after(130,root.quit);root.mainloop()
  root.destroy()
 print('PASS native Tk settings windows')
