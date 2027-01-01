from pathlib import Path
import importlib.util,sys,unittest, tempfile
from unittest.mock import patch
server=Path(sys.argv.pop(1));realzip=Path(sys.argv.pop(1))
spec=importlib.util.spec_from_file_location('release_server',server)
m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)
class UploadSize(unittest.TestCase):
 def args(self,p):return {'tab_id':'ordinary:'+'a'*32+':'+'b'*32,'paths':list(map(str,p)),'element_id':'nbfile-'+'c'*32+'-1'}
 def test_real_large_archive(self):
  self.assertGreater(realzip.stat().st_size,50*1024*1024)
  cmd=m.normalized_args('browser_tab_file_upload',self.args([realzip]))
  self.assertEqual(cmd['paths'],[str(realzip.resolve())])
 def test_total_and_file_size_boundaries(self):
  # Mock only OS stat result; invoke actual production validation on an actual local file.
  class S:
   def __init__(self,n):self.st_size=n
  with patch.object(Path,'is_file',return_value=True),patch.object(Path,'is_symlink',return_value=False),patch.object(Path,'resolve',lambda p:p):
   for size,success in ((0,False),(536870912,True),(536870913,False)):
    with patch.object(Path,'stat',return_value=S(size)):
     if success:self.assertEqual(len(m.normalized_args('browser_tab_file_upload',self.args([realzip]))['paths']),1)
     else:
      with self.assertRaises(ValueError):m.normalized_args('browser_tab_file_upload',self.args([realzip]))
   with patch.object(Path,'stat',return_value=S(300*1024*1024)):
    with self.assertRaises(ValueError):m.normalized_args('browser_tab_file_upload',self.args([realzip,realzip]))
 def test_slot_large_archive(self):
  self.assertEqual(m.normalized_args('browser_slot_file_upload',{'service':'vk','profile':'work','paths':[str(realzip)]})['paths'],[str(realzip.resolve())])
if __name__=='__main__':unittest.main()
