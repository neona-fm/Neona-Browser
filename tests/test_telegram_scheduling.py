import importlib.util,sys
p=sys.argv[1];spec=importlib.util.spec_from_file_location('mcp_test',p);m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)
def call(service,eid):return m.prepare4('browser_slot_click',dict(service=service,profile='personal',element_id=eid))
for allowed in ('@tg:calendar','@tg:queue','@tg:pick:0123456789ab','@tg:confirm:0123456789ab'):
 assert call('telegram',allowed)['element_id']==allowed
for service,eid in [('telegram','@tg:send'),('telegram','@tg:confirm:now'),('vk','@tg:calendar')]:
 try:call(service,eid)
 except ValueError:pass
 else:raise AssertionError('unsafe route accepted: '+eid)
assert len(m.TOOLS)==22
print('TG_BACKGROUND_ROUTE_TESTS_OK')
