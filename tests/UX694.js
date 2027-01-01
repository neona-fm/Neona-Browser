const assert=require('assert'),fs=require('fs'),vm=require('vm');
class Node{
 constructor(){this.children=[];this.isConnected=true}
 append(...items){this.children.push(...items)}
 replaceChildren(){this.children=[]}
 setAttribute(){}
 get lastChild(){return this.children.at(-1)}
 get text(){return this.textContent+' '+this.children.map(x=>x.text).join(' ')}
}
const nodes={},doc={querySelector:k=>nodes[k]??=new Node(),createElement:()=>new Node()};
let t='ordinary:'+'a'.repeat(32)+':'+'b'.repeat(32),r={id:'SECRET',tab_id:t,tool:'browser_page',action:'controls',status:'running',started_utc:new Date().toISOString(),agent:'unknown'};
let ctx={window:{},document:doc,r,t,assert};vm.createContext(ctx);
vm.runInContext(fs.readFileSync('tests/monitor.js','utf8').split('let fetching=')[0]+
"names={groups:{[t.split(':')[1]]:'Мира для работы'},tabs:{[t]:'chatgpt.com'}};data={observed_utc:new Date().toISOString(),events:[r,{...r,status:'ok',finished_utc:r.started_utc,duration_ms:4}],waiting:[],journal:'ok'};draw();",ctx);
const body=()=>nodes['#list'].text;
assert(body().includes('Мира для работы')&&body().includes('chatgpt.com')&&body().includes('Работает')&&nodes['#list'].children.length===1);
assert(!/ordinary:|SECRET|browser_page|unknown|controls/.test(body()));
vm.runInContext("data.observed_utc=new Date(Date.now()-13000).toISOString();draw()",ctx);assert(!body().includes('Работает'));
nodes.nav.children[5].onclick();assert(nodes['#list'].text.includes('нет событий'));
console.log('Human route grouping, stale, filters, IDs PASS')
vm.runInContext("data.events=[{...r,status:'error',error:'effect_unknown',finished_utc:r.started_utc,duration_ms:4}];draw()",ctx);
nodes.nav.children[4].onclick();assert(body().includes('Результат не подтверждён — проверьте')&&!body().includes('Возникла ошибка'));
console.log('verify filter PASS')
