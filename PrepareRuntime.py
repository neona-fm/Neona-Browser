"""Prepare the portable runtime from a verified public release and Python 3.11 x64 with Tcl/Tk."""
import hashlib,sys,shutil,zipfile
from pathlib import Path as P
bundle,old,python=map(P,sys.argv[1:])
assert hashlib.sha256(old.read_bytes()).hexdigest()=='92f1834cac26f84719b521e690b064546150775569942d2dca2c3635dac539f0'
with zipfile.ZipFile(old) as z:
 for f in z.infolist():
  n=f.filename
  if f.is_dir() or not (n.startswith(('runtime/','VideoLib63/','tunnel/','Voice/vosk-model-small-ru-0.22/')) or n=='WebView2Setup.exe'):continue
  assert not n.startswith(('/','\\')) and ':' not in n and '..' not in P(n).parts and not ((f.external_attr>>16)&0o170000)==0o120000
  dest=bundle/n
  dest.parent.mkdir(exist_ok=True,parents=True)
  with dest.open('xb') as out,z.open(f) as src:shutil.copyfileobj(src,out)
runtime=bundle/'runtime'
for n in ['_tkinter.pyd','tcl86t.dll','tk86t.dll']:
 shutil.copyfile(python/'DLLs'/n,runtime/n)
for name in ['tk8.6','tcl8.6','tcl8']:
 shutil.copytree(python/'tcl'/name,runtime/'tcl'/name,ignore=shutil.ignore_patterns('demos','*.pyc','__pycache__'))
dest=runtime/'Lib/site-packages/tkinter';dest.mkdir(parents=True)
for x in ['__init__','commondialog','filedialog','dialog','constants','ttk','messagebox','simpledialog','font']:
 shutil.copyfile(python/'Lib/tkinter'/(x+'.py'),dest/(x+'.py'))
shutil.copyfile(python/'LICENSE.txt',bundle/'LICENSES/Python-Tk.txt')
shutil.copyfile(python/'tcl/tk8.6/license.terms',bundle/'LICENSES/Tk-LICENSE.txt')
print('runtime ready')
