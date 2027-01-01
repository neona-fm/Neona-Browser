"""Offline public MCP smoke/contract tests; no real website or file upload."""
import importlib.util,sys,pathlib,unittest
bundle=pathlib.Path(sys.argv.pop(1))
spec=importlib.util.spec_from_file_location('release_server',bundle/'server.py')
server=importlib.util.module_from_spec(spec);spec.loader.exec_module(server)
class Recovery(unittest.TestCase):
 def cmd(self,tool,**kw):return server.prepare4(tool,dict(service='vk',profile='personal',**kw))
 def test_new_routes(self):
  for token in ('@vk:open:42','@vk:clips:42','@vk:calendar-close','@vk:post-delete-prepare:-42_7:'+'a'*24,'@vk:post-delete-confirm:-42_7:'+'a'*24,'@vk:post-delete-cancel:-42_7:'+'a'*24):
   self.assertEqual(self.cmd('browser_slot_click',element_id=token)['element_id'],token)
  for token in ('@vk:open:0','@vk:open:42/../','@vk:compose','@vk:42:testopts','@vk:post-delete-confirm:-42_7:bad'):
   with self.assertRaises(ValueError):self.cmd('browser_slot_click',element_id=token)
 def test_help_and_processing(self):
  self.assertIn('next_tool',server.VK_HELP['recovery'])
  self.assertIn('@vk:calendar-close',server.VK_HELP['scheduling'])
  self.assertIn('@vk:post-delete',server.VK_HELP['post_delete'])
  d=server.vk_clip_processing671('Публикация клипа\nЗагружено 0%','https://vk.ru/clips/upload-42')
  self.assertEqual(d['state'],'processing');self.assertFalse(d['ready']);self.assertFalse(d['retry_safe'])
  self.assertTrue(server.vk_clip_processing671('Публикация клипа\nКлип загружен и обработан','https://vk.ru/clips/upload-42')['ready'])
  self.assertIsNone(server.vk_clip_processing671('Публикация клипа','https://vk.ru.evil.example/clips/upload-42'))
 def test_recovery(self):
  for profile in ('work','personal'):
   for name,err,state,extra in (
    ('browser_slot_read','browser_timeout_no_retry','read_incomplete',{}),
    ('browser_slot_click','browser_timeout_no_retry','action_outcome_unknown',{}),
    ('browser_slot_file_upload','slot_changed_after_upload','selection_dispatched_unverified',{'cdp_selected':True,'file_names':['clip.mp4'],'message_sent':False}),
    ('browser_slot_file_upload','slot_changed_after_upload','action_outcome_unknown',{})):
    data=dict(ok=False,error=err,**extra)
    server.enrich_recovery675(name,dict(service='vk',profile=profile),data)
    self.assertFalse(data['ok']);self.assertEqual(data['error'],err);self.assertEqual(data['recovery_state'],state)
    self.assertEqual(data['next_tool'],'browser_slot_read');self.assertEqual(data['next_arguments'],dict(service='vk',profile=profile));self.assertFalse(data['retry_safe'])
    if err=='slot_changed_after_upload':self.assertFalse(data['upload_verified'])
  d=dict(ok=False,error='owner_stopped');server.enrich_recovery675('browser_slot_read',dict(service='vk',profile='personal'),d);self.assertNotIn('next_tool',d)
 def test_public_port(self):
  self.assertEqual(server.PORT,18787);self.assertEqual(server.PIPE,r'\\.\pipe\Neona.Browser.Public.v1')
  self.assertEqual(len(server.TOOLS),23)
if __name__=='__main__':unittest.main()
