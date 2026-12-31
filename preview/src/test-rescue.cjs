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
const row=p.locator('.event-line').filter({hasText:'小雏鸟的营救者'}).first();
assert((await row.innerText()).includes('未加入巡回')&&!(await row.innerText()).includes('手动参加'));
await row.locator('[data-act="go:Cliffhanger"]').click();assert.equal((await state()).solo,4);
assert.equal(await val('s.gate[4]'),false);assert.equal(await val('s.rescueRetry'),true);await phase(null);
assert.equal(await val('document.querySelectorAll(".items [data-act^=solo]").length'),5);
assert.equal(await p.locator('input[data-key="gate4"]').count(),0);
await click('page:3');await on('gate4');assert.equal(await val('s.run'),null);await click('page:12');assert((await row.innerText()).includes('已加入巡回'));
await shot('营救时间表');
await row.locator('button').click();await shot('营救设置');
let balance=await val('s.mgp');
const scene=()=>val("document.querySelector('canvas.vignette').dataset.feature");
const status=()=>val("document.querySelector('#monitor').innerText");
const pose=()=>val("animateGuide(true);+document.querySelector('canvas.vignette').dataset.frame");
const next=async n=>{for(let i=0;i<n;i++)await click('advance')};
assert.equal(await scene(),'rescue');
await pick('rescueMap',1);assert.equal(await scene(),'colossus');
await click('start:rescue');await phase('rescueDesk');
await next(1);await phase('rescueJoin');await next(1);await phase('rescueClimb');
assert((await status()).includes('11 跳'));
await click('pause');const paused=await val('s.run.elapsed');await p.waitForTimeout(300);assert.equal(await val('s.run.elapsed'),paused);
await click('pause');await p.keyboard.press('ArrowUp');await phase('rescueHold');
const held=await val('s.run.elapsed');await p.waitForTimeout(450);assert.equal(await val('s.run.elapsed'),held);
await click('rescueResume');await phase('rescueClimb');await next(1);await phase('rescueWatch');
assert((await status()).includes('5 / 11 跳'));assert((await pose())<=11);await shot('营救巨人柱');
await next(1);await phase('rescueLast');await next(1);await phase('rescueChick');assert.equal(await val('s.mgp'),balance);
await next(1);await phase('rescueResult');assert.equal(await val('s.mgp'),balance+3000);assert((await pose())>=21);
await next(1);await phase(null);assert.equal(await val('s.mgp'),balance+3000);balance+=3000;
await pick('rescueMap',0);await pick('rescueDemo',1);await click('start:rescue');await next(4);await phase('rescueFall');
assert.equal(await val('s.mgp'),balance);await next(1);await phase('rescueDesk');assert.equal(await val('s.run.tries'),1);
await next(7);await phase(null);assert.equal(await val('s.mgp'),balance+3000);balance+=3000;
await on('rescueRetry');await click('start:rescue');await next(5);await phase(null);assert.equal(await val('s.mgp'),balance);
await on('rescueRetry');await pick('rescueDemo',2);await click('start:rescue');
await val('for(let j=0;j<19;j++)advance()');await phase('rescueFall');assert.equal(await val('s.run.tries'),3);await next(1);await phase(null);
assert((await text()).includes('已达重试上限'));assert.equal(await val('s.mgp'),balance);
await pick('rescueDemo',0);await go('GateRunner');for(let i=0;i<3;i++)await on('gate'+i);
assert.deepEqual(await val('gateList()'),['小雏鸟的营救者']);
await click('start:gate');await phase('rescueDesk');await go('Cliffhanger');await phase('rescueDesk');
assert(await val('watching()'));await click('rescueSkip');await phase('filler');await click('task');await next(1);await phase('rescueDesk');
await next(7);await phase('filler');await next(1);await phase('rescueDesk');
await on('after');await next(7);await phase(null);assert.equal(await val('s.mgp'),balance+6000);
await val("go('ChocoboBreeding');s.wait=true;s.run={kind:'raise',phase:'wait',route:gateList(),counts:{},elapsed:0};if(!waitMessage().includes(gateNames[4]))throw Error('fledgling');s.run=null;draw()");
await val("go('GateRunner');s.rescueDemo=1;start('gate');advance();advance();advance();advance()");await phase('rescueFall');await on('after');await next(1);await phase(null);
await val('s.rescueDemo=0');
for(const w of [320,360,390,480,580,620,720,775,800,880,924,950,980,1000,1040,1130,1200,1330,1380,1550]){
 await p.setViewportSize({width:w,height:920});
 for(const name of ['Timeline','GateRunner','Cliffhanger']){
   await val("go('"+name+"')");await bounds(w+' '+name);
 }
 await val("start('rescue');advance();advance();advance();s.run.elapsed=1;tick()");await bounds(w+' live');
 if(w===390)await shot('营救窄版');
 await val("action('rescueTake')");await bounds(w+' hold');await val('stop()');
}
console.log('overflows',JSON.stringify(over).slice(0,680),'errors',errs,'external',external);
assert.deepEqual(errs,[]);assert.deepEqual(external,[]);assert.deepEqual(over,[]);
console.log('PASS: rescue scheduling, two locations, takeover, retries, limits, tour, stop, bird wait, 20 widths.');
}finally{await b.close()}
})().catch(e=>{console.error(e);process.exitCode=1})
