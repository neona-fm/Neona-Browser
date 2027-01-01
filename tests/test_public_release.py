"""Offline release checks. No website clicks, no account, no real publication."""
import importlib.util, pathlib,sys,unittest
bundle=pathlib.Path(sys.argv.pop(1))
spec=importlib.util.spec_from_file_location("release_server",bundle/"server.py")
server=importlib.util.module_from_spec(spec);spec.loader.exec_module(server)
class PublicRelease(unittest.TestCase):
    def command(self,tool,**kw):
        return server.prepare4(tool,dict(service="vk",profile="personal",**kw))
    def test_explicit_group_send_preview(self):
        result=self.command("browser_slot_paste_text",element_id="@vk:send:42",text='{"text":"Тест","paths":[],"publish":false}')
        self.assertEqual(result["element_id"],"@vk:send:42")
    def test_group_navigation_and_no_unscoped_mutation(self):
        self.assertEqual(self.command("browser_slot_click",element_id="@vk:managed")["element_id"],"@vk:managed")
        self.assertEqual(self.command("browser_slot_click",element_id="@vk:42:compose")["element_id"],"@vk:42:compose")
        for cmd in ("@vk:compose","@vk:publish","@vk:42:testopts","@vk:delete:1"):
            with self.subTest(cmd=cmd),self.assertRaises(ValueError):self.command("browser_slot_click",element_id=cmd)
    def test_tools_and_public_port(self):
        self.assertEqual(len(server.TOOLS),23)
        self.assertEqual(server.VERSION,"2.0.0")
        self.assertEqual(server.MONITOR_PORT,18788)
        self.assertIn("browser_ops",server.TOOLS)
        self.assertIn("activate_tab",server.ACT4)
        self.assertEqual(server.PORT,18787)
        self.assertEqual(server.PIPE,r"\\.\pipe\Neona.Browser.Public.v1")
        self.assertIn("@vk:send:GROUP_ID",server.TOOLS["browser_slot_paste_text"]["description"])
    def test_help_requires_group(self):
        self.assertIn("GROUP_ID",server.VK_HELP["send"])
        self.assertFalse(server.VK_HELP["params"]["publish"])
if __name__=="__main__":unittest.main()
