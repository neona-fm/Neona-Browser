"""Offline route and safety checks for scoped VK transfers."""
import importlib.util,pathlib,sys,unittest
bundle=pathlib.Path(sys.argv.pop(1))
spec=importlib.util.spec_from_file_location("release_server",bundle/"server.py")
server=importlib.util.module_from_spec(spec);spec.loader.exec_module(server)
class ScopedVK(unittest.TestCase):
    def cmd(self,tool,**kw):return server.prepare4(tool,dict(service="vk",profile="personal",**kw))
    def test_scoped_help(self):
        self.assertIn("complete=false",server.VK_HELP["post_media"])
        self.assertIn("delete_for_all=true",server.VK_HELP["dm"])
    def test_scoped_queries(self):
        for q in ("@vk:post-media","@vk:post-media:-12345_67","@vk:post-file:-12345_67:"+"a"*32,"@vk:dm:123"):
            self.assertEqual(self.cmd("browser_slot_find",query=q)["query"],q)
    def test_dm_tokens(self):
        for op in ("prepare","confirm","cancel"):
            good=f"@vk:dm-{op}:123:456:"+"a"*24
            self.assertEqual(self.cmd("browser_slot_click",element_id=good)["element_id"],good)
        for bad in ("@vk:dm-confirm:123:456:bad","@vk:dm-confirm", "@vk:dm-prepare:0:9:"+"a"*24):
            with self.assertRaises(ValueError):self.cmd("browser_slot_click",element_id=bad)
if __name__=="__main__":unittest.main()
