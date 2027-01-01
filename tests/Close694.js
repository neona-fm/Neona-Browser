const fs=require('fs'),assert=require('assert');
const src=fs.readFileSync('Bridge.cs','utf8').split('Task<string> CheckClosePage692')[1];
const page=src.split('CloseProbe694=@"')[1].split('";')[0];
const inner=src.split('frame694.ExecuteScriptAsync(@"')[1]?.split('");')[0];
global.window={};global.getComputedStyle=e=>({visibility:'visible',display:'block'});
const frame={src:'https://cdn.platform.openai.com/dil',hasAttribute:()=>false,getClientRects:()=>[],getBoundingClientRect:()=>({width:0,height:0})};
const editor={value:'',matches:()=>true,getClientRects:()=>[1]};
let flags='',frames=[frame],editors=[editor],buttons=[];
global.location={origin:'https://chatgpt.com'};
global.document={readyState:'complete',querySelector:s=>s.includes('iframe')&&frames.length?frame:flags&&s.includes(flags)?{}:null,
 querySelectorAll:s=>s==='iframe'?frames:s.startsWith('textarea')?editors:s.startsWith('button')?buttons:[]};
function test(expected){assert.strictEqual(eval(page),expected)}
test('dil');frame.getClientRects=()=>[1];frame.getBoundingClientRect=()=>({width:1,height:1});test('frame_uninspectable');
frame.getClientRects=()=>[];frame.src='https://cdn.platform.openai.com.fake.com/';test('frame_uninspectable');
frame.src='https://cdn.platform.openai.com/dil';location.origin='https://example.org';test('frame_uninspectable');location.origin='https://chatgpt.com';
editors=[];test('not_verified');editors=[editor];editor.value='draft';test('nonempty_editor');editor.value='';
for(const [f,r] of [['password','password'],['stop-button','busy'],['dialog','dialog']]){flags=f;test(r)}
flags='';window.onbeforeunload=true;test('not_verified');window.onbeforeunload=null;
frames=[];test('clean');location.origin='https://cdn.platform.openai.com';document.title='DIL Runner';document.hasFocus=()=>false;
assert.strictEqual(eval(inner),true);flags='input';assert.strictEqual(eval(inner),false);flags='';document.title='Wrong';assert.strictEqual(eval(inner),false);document.title='DIL Runner';location.origin='https://example.org';assert.strictEqual(eval(inner),false);
console.log('close PASS')