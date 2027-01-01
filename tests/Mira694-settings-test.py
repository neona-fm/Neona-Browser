import pathlib,sys
root=pathlib.Path(sys.argv[1]);h=root/('Browser.cs' if (root/'Browser.cs').exists() else 'ConnectionHost693.cs');o=root/('LocalTools.py' if (root/'LocalTools.py').exists() else 'Owner693.py')
s=h.read_text('utf-8-sig');t=o.read_text('utf-8-sig')
assert 'RunOwner694(mode693,"",box)' in s,'RED: connect/jobs launch console instead of local GUI'
assert 'def settings694(' in t and "if mode in ('connect','jobs')" in t
assert 'def job_plan694(' in t and 'def routes694(' in t
print('GUI modes wired')
