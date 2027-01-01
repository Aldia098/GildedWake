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

const fs=require('node:fs'),dest=name=>path.resolve('../test-results/金碟导览-'+name+'.png');
const phase=async want=>assert.equal(await val('s.run?.phase??null'),want,'phase '+want);
const shot=async name=>{await val('Promise.all([...document.images].map(x=>x.decode()))');await p.screenshot({path:dest(name),fullPage:true})};
const settle=async()=>{await p.evaluate(()=>new Promise(ok=>requestAnimationFrame(()=>requestAnimationFrame(ok))))};
async function bounds(tag){
 await settle();
 const bad=await p.evaluate(()=>[...document.querySelectorAll('html, main, main button, main .info, main h2, main .medal-strip, main section, main label, main .items,main .listitem')].filter(el=>el.clientWidth&&el.scrollWidth>el.clientWidth+2).map(el=>[el.className,el.innerText.slice(0,12),el.scrollWidth-el.clientWidth]));
 if(bad.length)over.push([tag,bad]);
}
await go('Timeline');
const jump=p.locator('.event-line').filter({hasText:'虚景跳跳乐大挑战'}).first();
assert((await jump.innerText()).includes('未加入巡回'));
const rescue=p.locator('.event-line').filter({hasText:'小雏鸟的营救者'}).first();
assert((await rescue.innerText()).includes('未加入巡回')&&await rescue.locator('[data-act="go:Cliffhanger"]').count()===1);
await jump.locator('button').click();assert.equal((await state()).solo,3);
assert.equal(await val('fixture.leap.length'),27);
assert.equal(await val('s.run'),null);
assert.equal(await p.locator('input[data-key="gate3"]').count(),0);
await click('page:3');await on('gate3');assert.equal(await val('s.run'),null);await click('page:12');assert((await jump.innerText()).includes('已加入巡回'));
await shot('跳跳乐时间表');
await jump.locator('button').click();await shot('跳跳乐设置');
await pick('leapMap',1);await on('leapAutoStart');await on('leapAutoLeave');await click('start:leap');
await phase('leapWalk');await click('advance');await phase('leapQueue');await click('advance');await phase('leapReady');
await p.waitForTimeout(1180);await phase('leapReady');await click('advance');await phase('leapPlan');await click('advance');await phase('leapRun');
await val("s.run.elapsed=10;tick();animateGuide(true,stageStamp+92*4)");await shot('跳跳乐进度');
await p.keyboard.press('ArrowUp');await phase('leapHold');await click('leapContinue');await click('giveBack');await phase('leapHold');const at=await val('s.run.elapsed');await p.waitForTimeout(300);assert.equal(at,await val('s.run.elapsed'));
await click('leapContinue');await click('pause');assert((await state()).run.paused);await click('pause');await click('advance');await phase('leapChest');
assert(await val('leapWaiting(s.run)'));assert((await text()).includes('确认结束'));
await val('s.run.elapsed=2;tick()');await phase('leapChest');assert.equal(await val('s.results.length'),0);
await click('advance');await phase('leapReview');
const balance=await val('s.mgp');assert.equal(await val('s.results.length'),1);assert((await text()).includes('9 / 10'));
await click('advance');await phase(null);assert.equal(await val('s.mgp'),balance);
await on('leapAutoStart');await on('leapAutoLeave');await click('start:leapHere');await phase('leapPlan');await click('stop');await phase(null);
await go('GateRunner');for(let k=0;k<3;k++)await on('gate'+k);
assert.deepEqual(await val('gateList()'),['虚景跳跳乐大挑战']);
await click('start:gate');for(let name of ['leapWalk','leapQueue','leapPlan','leapRun','leapChest','leapResult','filler']){
 await phase(name);
 if(name==='leapChest'){assert(!(await val('leapWaiting(s.run)')));assert((await text()).includes('自动确认结束'))}
 await click('advance')
}
await phase('leapWalk');await click('leapSkip');await phase('filler');await click('advance');await phase('leapWalk');
await on('after');for(let k=0;k<6;k++)await click('advance');await phase(null);
assert.equal(await val("s.results.filter(row=>row.what===gateNames[3]).length"),3);
await val("go('ChocoboBreeding');s.wait=true;s.run={kind:'raise',phase:'wait',route:gateList(),counts:{},elapsed:0};if(!waitMessage().includes(gateNames[3]))throw Error('fledgling');s.run=null;draw()");
await go('LeapOfFaith');
for(let i=0;i<27;i++){
 const row=await val("s.leapMap="+i+";start('leapHere');advance();s.run.elapsed=10;tick();({phase:s.run.phase,d:s.run.leap,n:document.querySelectorAll('.prize').length})");
 assert.equal(row.phase,'leapRun');assert.equal(row.n,10);assert(row.d.planned>0&&row.d.planned<=10);
 await val("advance();advance();advance()");await phase(null);
}
for(const w of [320,360,390,480,580,620,720,800,880,924,980,1000,1040,1130,1200,1380,1550]){
 await p.setViewportSize({width:w,height:920});
 for(const name of ['Timeline','GateRunner','LeapOfFaith']){
  await val("go('"+name+"')");await bounds(w+' '+name);
 }
 await val("start('leapHere');advance();s.run.elapsed=9;tick()");await bounds(w+' live');
 if(w===390)await shot('跳跳乐窄版');
 await val('stop()');
}
console.log('overflows',JSON.stringify(over).slice(0,680),'errors',errs,'external',external);
assert.deepEqual(errs,[]);assert.deepEqual(external,[]);assert.deepEqual(over,[]);
console.log('PASS: schedule, opt-in, standalone, manual and auto entry, pause, resume, result, tour, stop-after, skip, bird wait, 27 layouts, 17 widths.');
}finally{await b.close()}})().catch(e=>{console.error(e);process.exitCode=1});
