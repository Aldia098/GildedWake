const {chromium}=require("playwright-core"),path=require('path'),url=require('url'),assert=require('assert');
(async()=>{const b=await chromium.launch({executablePath:process.env.CHROME_PATH||'C:/Program Files/Google/Chrome/Application/chrome.exe',headless:true,args:['--disable-background-networking','--disable-default-apps','--disable-sync']});
try{
const p=await b.newPage({viewport:{width:1320,height:820},offline:true});
const errs=[], external=[], over=[];p.setDefaultTimeout(2100);p.on('pageerror',err=>errs.push(err.message));p.on('request',r=>{if(!/^file:|^data:/.test(r.url()))external.push(r.url())})
await p.goto(url.pathToFileURL(path.resolve('../金碟夜航-像素导览.html')).href);await p.evaluate(()=>document.fonts.ready);
const click=async a=>p.locator((await p.locator('dialog[open]').count()?'dialog[open] ':'')+'[data-act="'+a+'"]:visible').first().click();
const pick=async(k,v)=>p.locator('[data-key="'+k+'"]:visible').first().selectOption(String(v));
const text=()=>p.locator('body').innerText();
const val=x=>p.evaluate(x);
const on=async k=>p.locator('[data-key="'+k+'"]').locator('..').click();
const go=async key=>{await click('dialog:library');await click('go:'+key)};
const page=async i=>{if(!i||i===5||i===13)return click('page:'+i);await go(await val('directory.find(x=>x[4]==='+i+')[1]'))};
const setNum=async(k,n)=>{const box=p.locator('[data-key="'+k+'"]:visible').first();await box.fill(String(n));await box.press('Tab')};
const state=()=>val('({page:s.page,mini:s.mini,triad:s.triad,solo:s.solo,deck:s.deckPage,run:s.run,zone:zoneId})');
const checkEntry=async([g,key,title,art,d,cmd])=>{
 const st=await state();
 assert.equal(st.run,null,'unexpected action '+key);assert.equal(st.page,d,key);
 assert.equal(st.deck,key==='Deck','deck '+key);
 if(cmd){const [field,value]=cmd.split(':');assert.equal(st[field],+value,'selection '+key)}
 assert((await p.locator('main').innerText()).trim().length>2,key+' missing panel');
 assert.equal(await p.locator('dialog[open]').count(),0,'modal obscures '+key);
};
const shot=file=>p.screenshot({path:'../test-results/'+file+'.png',fullPage:true,animations:'disabled'});
async function overflow(spot){
 const a=await p.evaluate(()=>{
 const els=Array.from(document.querySelectorAll('#app,#mast,.entry,.marquee,.items,.crumb,.hall,main,section,.field,.actions,.nameplate,.info,.check,footer,#title,.tile,dialog,.hint,.counter,.gr, .row, .tags,button:not(.mascot,.task)')).filter(el=>el.getBoundingClientRect().width>1 && el.scrollWidth>el.clientWidth+2);
 if(document.documentElement.scrollWidth>window.innerWidth+1)els.push(document.body);
 return els.map(el=>[el.tagName,el.id,el.className,el.scrollWidth-el.clientWidth,el.innerText.slice(0,15)]);
 });
 if(a.length)over.push([spot,a.slice(0,4)]);
}

await shot('hall');
assert.equal(await val('document.querySelector("#next-event").textContent'),await val('gateList()[0]'));
await val('openedAt=performance.now()-491000;tick()');assert.equal(await val('document.querySelector("#next-event").textContent'),await val('gateNames[0]'));await val('openedAt=performance.now();tick()');
const entries=await val('directory'),regions=await val('zones');
assert.equal(entries.length,28);assert.equal(regions.length,7);
assert.equal(new Set(regions.flatMap(z=>z.links)).size,24);
assert.equal(await val("division(110)"),"120羽力级");assert.equal(await val("division(1)"),"初始级");
assert.equal(await val("division(241)"),"300羽力级");assert.equal(await val("fixture.tables.length"),11);
for(const z of regions) {
 await click('area:'+z.id);
 assert.equal(await val('zoneId'),z.id);assert.equal(await val('s.run'),null);
 assert.equal(await p.locator('#zoneBox .dest').count(),z.links.length);
 for(const key of z.links) {
   await click('go:'+key);await checkEntry(entries.find(x=>x[1]===key));await page(0);assert.equal(await val('zoneId'),z.id,key+' on return');
 }
}
for(const entry of entries){await go(entry[1]);await checkEntry(entry)}
await page(5);await click('wide:1');await page(0);assert.equal(await val("isWide()"),true);
for(const z of regions) {
 await click('area:'+z.id);
 for(const key of z.links) {
   await click('go:'+key);await checkEntry(entries.find(x=>x[1]===key));await page(0);assert.equal(await val('zoneId'),z.id,'wide '+key+' on return');
 }
}
await page(5);await click('wide:0');await page(0);assert.equal(await val('isWide()'),false);
await go('MonsterToss');await click('start:mini');await click('pause');await go('MooglesPaw');assert.equal(await val('watching()'),false);
await click('task');assert.equal(await val('s.mini'),4);assert.equal(await val('s.run.paused'),true);await click('stop');
await go('CardTour');await click('start:mini');await click('pause');await go('Deck');assert.equal(await val('s.deckPage'),true);await click('task');assert.equal(await val('s.deckPage'),false);await click('stop');
await page(0);await click('area:triad');await click('pinItem:CardTour');await click('area:gate');
await click('dialog:library');await click('openPin:CardTour');await checkEntry(entries.find(x=>x[1]==='CardTour'));
await page(0);await click('pinItem:CardTour');assert.equal(await val('s.pins.length'),0);
await p.keyboard.press('/');await p.fill('#finder','矿脉掘金');await p.keyboard.press('Enter');assert.equal(await val('s.mini'),1);
await page(0);await click('dialog:library');await p.fill('#finder','重击水晶塔');await p.keyboard.press('Enter');assert.equal(await val('s.mini'),3);
await go("Deck");await click('fold:optimize');await setNum('deckTimeout',7);await click('dialog:clearCache');await click('clearCache');assert.equal(await val('s.deckCache.length'),0);
await click('go:TripleTriad');await pick('triadStop',1);await click('start:mini');await click('advance');await click('advance');assert.equal(await val('s.run'),null);assert.equal(await val('s.deckCache.length'),1);await pick('triadStop',0);
await go("Deck");await pick("deck",2);await click("go:TripleTriad");assert.equal(await val("s.deck"),2);
await page(0);await click('page:3');await shot('tour');await click('dialog:fill');assert.equal(await p.locator('dialog .items button').count(),12);await click('fill:4');await click('dismiss');await click('up:4');assert.equal(await val('s.fill[1].game'),4);
await click('down:4');assert.equal(await val('s.fill[2].game'),4);await click('up:4');
await click('fold:item6');await pick('slot.6.opponent',3);await setNum('slot.6.limit',2);assert.equal(await val('s.fill.find(a=>a.uid===6).limit'),2);
await click('fold:item6');await click('fill:4');await click('fill:0');await click('fill:6');await click('dialog:fill');await click('fill:0');await click('fill:6');await click('dismiss');
await page(0);const nextName=await val('document.querySelector("#next-event").textContent');await click('tour');assert.equal(await val('s.run.label'),'巡回 · '+nextName);await click('advance');assert.equal(await val('s.run.phase'),'filler');await click('pause');await page(0);await page(4);await click('task');assert.equal(await val('s.page'),3);await click('advance');await click('stop');
await page(0);await page(4);await shot('arcade');await click('mini:1');await click('dec:rounds');await click('start:mini');await click('advance');await click('advance');assert.equal(await val('s.run'),null);assert((await text()).includes('矿脉探索'));
for(const i of [6,7,8,9,10,11]){
 await page(0);await page(i);
 if(i===6)await pick('triad',2);
 if(i===7)await pick('mahjong',1);
 if(i===8)await on('queue');
 if(i===9)await on('auto');
 if(i===10)await click('roll');
 if(i===11)await click('solo:2');
 await click('start:mini');
 for(let j=0;j<4&&await val('s.run!==null');j++)await click('advance');
 assert.equal(await val('s.run'),null);
}
assert.equal(await val('s.scratchLeft'),2);assert.equal(await val('s.raffleLeft'),2);await page(13);await shot('records');
await go('JumboCactpot');await pick('lottoMode',1);
const num=p.locator('[data-ticket]').first();await num.fill('3');assert(await p.locator('[data-act="start:mini"]').isDisabled());
await num.fill('0007');assert(!await p.locator('[data-act="start:mini"]').isDisabled());
await click('start:mini');await click('advance');assert((await val('s.results[0].detail')).includes('0007'));
await go('OutOnALimb');await click('fold:machine');await on('machine.mgpLimit');const target=await val('s.mgp+10');await setNum("machine.mgpGoal",target);
await click('start:mini');await click('advance');assert.equal(await val('s.run'),null);
await click('mini:2');await click('fold:machine');assert.equal(await val('s.machineOptions[2].mgpLimit'),false);
await on('machine.takeBreak');await setNum('machine.playFor',1);await click('start:mini');await click('advance');assert.equal(await val('s.run.phase'),'break');
await click('advance');await click('stop');
await page(0);await click('tour');await on('after');await click('advance');assert.equal(await val('s.run'),null);
await page(12);await on('notify');await on('quiet');await click('moreEvents');assert.equal(await p.locator('.event-line').count(),18);await on('showEvent1');assert.equal(await p.locator('.event-line').count(),12);
await go('Mahjong');await pick('mahjong',10);await pick('mahjongStop',2);await click('inc:minutes');assert.equal(await val('s.minutes'),65);
await go('KeyboundBrawler');await click('fold:typing');await click('inc:minDelay');await click('inc:maxDelay');
await page(0);await page(1);await click('dialog:stats');await click('dismiss');await click('dialog:goal');await pick('type',1);await click('inc:wins');await click('dismiss');assert.equal(await val('s.wins'),4);
await click('dialog:goal');await pick('type',0);await click('dismiss');await shot('race');
await click('dialog:prefs');await click('fold:path');await on('steer');await on('lanes');await click('inc:laneMin');assert.equal(await val('s.laneMin'),2);await on('dynamic');await click('inc:pace');await click('fold:skills');await pick('sprint',2);await on('ability.0');assert.equal(await val('s.abilities[0]'),false);
await click('fold:raceItems');assert.equal(await p.locator('[data-key^="item."]').count(),11);await on('item.10');assert.equal(await val('s.items[10]'),false);await click('fold:more');await click('inc:delay');await click('dismiss');
await click('start:race');await click('advance');await val('s.run.elapsed=14.35;lastUpdate=performance.now()');await p.waitForTimeout(220);await shot('running');
assert((await text()).includes('本场 180羽力级'));await click('pause');await page(5);await click('task');assert.equal(await val('s.page'),1);
await click('advance');await click('stop');
await page(2);await shot('raise');await pick('mode',1);await shot('pair');assert((await text()).includes('56.25%'));
await click('dialog:color');await shot('color');await p.fill('#query','红');assert.equal(await p.locator('#all-colors button').count()>0,true);
await p.locator('#all-colors button').first().click();assert((await text()).includes('示例背包没有'));await click('fold:costs');await on('buy');await click('inc:permits');await click('inc:covers');
await click('start:raise');assert.equal(await val('s.run.phase'),'stock');await click('advance');
await click('dialog:color');await click('color:2');await click('start:raise');assert((await text()).includes('56.25%'));await click('advance');assert.equal(await val('s.run.phase'),'wait');assert(!(await text()).includes('56.25%'));await shot('waiting');await click('advance');assert.equal(await val('s.run.phase'),'finish');await click('advance');await click('advance');assert.equal(await val('s.run'),null);
await pick('mode',0);await click('start:raise');for(let i=0;i<12&&await val("s.run?.phase!=='train'");i++)await click('advance');assert.equal(await val('s.run.phase'),'train');await click('advance');assert.equal(await val('s.sessions'),0);assert.equal(await val('s.feedSpent'),1345);await click('stop');
for(let i=0;i<3;i++){await page(5);await click('skin:'+i);await page(0);assert.equal(await val('skin'),i);await shot('palette'+i)}await page(5);await click('dialog:reset');await click('reset');assert.equal(await val('s.results.length'),0);
for(const w of [1240,1060,980,901,900,820,720,590,440,380,344,320]){
 await p.setViewportSize({width:w,height:875});
 for(const wide of [false,true]){
 await p.evaluate(x=>{panoramaMode=x;s.page=0;draw()},wide);
 assert.equal(await val('isWide()'),wide&&w>=901);
 for(const z of regions){
  await val('s.page=0;draw()');await p.locator('.site-'+z.id+' .zone-name').click();
  assert.equal(await val('zoneId'),z.id);await overflow(w+'-'+z.id+'-map');
  const hit=await p.evaluate(()=>[...document.querySelectorAll('.site .zone-name')].filter(label=>{
   const {x,y,width,height}=label.getBoundingClientRect(),{x:a,y:b,width:u,height:v}=document.querySelector('.guide').getBoundingClientRect();
   return x<a-.1||x+width>a+u+.1||y<b-.1||y+height>b+v+.1||[...document.querySelectorAll('.site .zone-name')].some(other=>{
    if(label===other)return false;
    const r=other.getBoundingClientRect();return r.x<x+width&&r.right>x&&r.y<y+height&&r.bottom>y
   });
  }).map(l=>l.textContent));
  assert.deepStrictEqual(hit,[],w+' overlapping or clipped map names '+hit);
 }
 }
 await val("go('OutOnALimb');s.machineOptions[0].takeBreak=true;s.machineOptions[0].mgpLimit=true;s.open='machine';draw()");await overflow(w+'-arcade-advanced');
 await val("go('GateRunner');s.open='item6';draw()");await overflow(w+'-fill-advanced');
 await val("go('Deck');s.open='optimize';draw()");await overflow(w+'-decks');
 await val("go('ChocoboRacing');s.lanes=true;modalFor('prefs')");for(const id of ['path','skills','raceItems','more']){await val('s.open="'+id+'";draw()');await overflow(w+'-race-'+id)}await val("dismiss()");
 await val("go('TripleTriad');s.open='cardExtras';s.triadBalance=true;draw()");await overflow(w+'-cards');
 await val("go('Mahjong');s.mahjong=10;draw()");await overflow(w+'-duties');
 await val("go('Home');modalFor('library')");await overflow(w+'-library');await val('dismiss()');
 for(let i=0;i<15;i++) {
  await val('s.page='+i+';draw()');await overflow(w+'-'+i);
  if(i===0&&[980,720,380].includes(w))await shot('small'+w);
  if(i===4&&w===380)await shot('arcade380');
  if(i===2){await val('s.mode=1;s.open="costs";s.buy=true;draw()');await overflow(w+'-breed');
    if(w===380)await shot('narrow');await val('modalFor("color")');await overflow(w+'-colors');await val('dismiss();s.mode=0;s.open="";s.buy=false;draw()')}
 }
}
require("node:fs").writeFileSync("../test-results/overflow.json",JSON.stringify(over));console.log('errors',errs,'external requests',external,'overflow count',over.length,JSON.stringify(over).slice(0,1800));if(errs.length||external.length||over.length)process.exitCode=1;else console.log('Passed 7 zones, 24 map links, 28 menu links, aliases, pins, 3 themes, 2 layouts, 12 viewports and 15 page states, race/raise/tour/arcade/card/lottery trials.');
}finally{await b.close()}})().catch(e=>{console.error(e);process.exitCode=1})
