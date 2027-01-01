import pathlib,sys,re
p=pathlib.Path(sys.argv[1]);s=p.read_text('utf-8-sig')
# The monitor is a dedicated WPF top-level window. It must be authorized on its own exact HWND, not by main root-owner inference.
assert 'bool OwnerDialogUiAllowed694(Window surface)' in s, 'RED: toolbar and help handlers only check main-window foreground'
assert 'if(!OwnerDialogUiAllowed694(box))return;' in s
assert 'Help694(box)' in s and 'RunOwner694("export","",box)' in s
assert 'if(!OwnerDialogUiAllowed694(dlg)||!valid())return;' in s
assert 'OwnerDialogUiAllowed694(dlg)&&valid()' in s
assert 'surface==monitorWindow685||surface==helpWindow694' in s
assert 'foreground==hwnd||GetAncestor(foreground,2)==hwnd' in s
assert 'readonlyConnector||agentParallelTest||stopping' in s
assert 'surface.IsActive' in s and 'surface.IsVisible' in s
print('PASS explicit monitor/help foreground scope; all unrelated owner guards unchanged')
