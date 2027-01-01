from pathlib import Path
import subprocess,tempfile
h=Path('Browser.cs').read_text('utf-8-sig')
src="""using System;using System.Web.Script.Serialization;
class Test {
"""+h[h.index('    sealed class Signal694'):h.index('    readonly DispatcherTimer pulse693')]+h[h.index('    static double Age694'):h.index('    async void Poll694')]+r"""
static void Main(){
 var d=new JavaScriptSerializer().Deserialize<Feed694>("{\"at\":\"2027-01-01T10:00:00.000+00:00\",\"rows\":[{\"route\":\"vk:work\",\"kind\":\"running\"}]}");
 var s=d.rows[0];if(!Fresh694(s,11.99)||Fresh694(s,12))throw new Exception();
 s.kind="recent";s.stamp=DateTimeOffset.UtcNow.AddSeconds(-44).ToString("o");if(!Fresh694(s,1))throw new Exception();
 s.stamp=DateTimeOffset.UtcNow.AddSeconds(-46).ToString("o");if(Fresh694(s,1))throw new Exception();
 s.kind="waiting";s.ttl=7;if(Fresh694(s,7)||!Fresh694(s,6))throw new Exception();
 Console.WriteLine("Native feed parsing + stale + expiry PASS");
}
}"""
with tempfile.TemporaryDirectory() as d:
 p=Path(d)/'native.cs';p.write_text(src)
 subprocess.run([r'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe','/nologo','/r:System.Web.Extensions.dll','/out:'+str(p.with_suffix('.exe')),str(p)],check=True)
 subprocess.run([str(p.with_suffix('.exe'))],check=True)
assert 'notified694.Add(x.ticket)' in h and 'x.state=="pending"' in h
assert 'Background=selectedTab?' in h and 'card694.Children.Add(Badge694(tab.Id))' in h
assert 'Select(' not in h.split('async void Poll694')[1].split('void Attach694')[0]
