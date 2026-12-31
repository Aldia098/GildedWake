const {chromium}=require('playwright-core'),fs=require('node:fs'),path=require('node:path'),url=require('node:url'),assert=require('node:assert/strict');
const out=name=>path.resolve(__dirname,'../'+name),temp=name=>path.resolve(__dirname,'../test-results/'+name);
const openURL=(layout='像素导览')=>url.pathToFileURL(out('金碟夜航-'+layout+'.html')).href;
(async()=>{
 const browser=await chromium.launch({executablePath:process.env.CHROME_PATH||'C:/Program Files/Google/Chrome/Application/chrome.exe',headless:true,args:['--disable-background-networking','--disable-default-apps','--disable-sync']});
 try{
 const errors=[];
 const page=async(width=1180,height=768,layout,hash='')=>{
  const p=await browser.newPage({offline:true,viewport:{width,height}});
  p.on('pageerror',e=>{errors.push(String(e));console.log(String(e).slice(0,170))});
  p.on('request',r=>{if(!/^file:|^data:/.test(r.url()))errors.push(r.url())});
  await p.goto(openURL(layout)+hash);await p.evaluate(()=>document.fonts.ready);
  p.setDefaultTimeout(3000);return p
 };

 const expected=['OutOnALimb','FinerMiner','CuffACur','CrystalTowerStriker','MonsterToss','MooglesPaw','SliceIsRight','AnyWayTheWindBlows','AirForceOne','LeapOfFaith','Cliffhanger','KeyboundBrawler','Mahjong','MiniCactpot','JumboCactpot','TripleTriad'];
 for(const layout of ['像素导览','全景横幅']){
  const p=await page(1180,930,layout,'#slice');
  assert.deepEqual(await p.evaluate(()=>[currentSite(),!!s.run,panoramaMode]),['SliceIsRight',false,layout==='全景横幅']);
  await p.goto(openURL(layout)+'#miner');await p.reload();
  assert.deepEqual(await p.evaluate(()=>[currentSite(),!!s.run,panoramaMode]),['FinerMiner',false,layout==='全景横幅']);
  const goTo=k=>p.evaluate(k=>go(k),k);
  const sw=p.locator('#main .site-switch');
  const state=()=>p.evaluate(()=>({sites:s.site,job:s.run?.site||null,gate:s.gate,fill:s.fill,run:!!s.run,phase:s.run?.phase||''}));
  const original=await state();
  assert.deepEqual(original.sites,[]);
  assert.deepEqual(await p.evaluate(()=>siteRoutes.map(r=>r[1])),expected);
  const others=await p.evaluate(()=>directory.filter(r=>!siteRoutes.includes(r)).map(r=>r[1]));
  for(const key of others){await goTo(key); assert.equal(await sw.count(),0,key)}
  for(const key of expected){
   await goTo(key);assert.equal(await sw.count(),1,key);
   assert.equal(await sw.getAttribute('aria-checked'),'false',key);
   await sw.click();
   assert.equal(await sw.getAttribute('aria-checked'),'true',key);
   assert.match(await p.locator('#site-help').innerText(),/等待你/);
   await p.evaluate(()=>siteArrive('wrong'));
   const before=await state();
   assert.deepEqual(before.gate,original.gate);assert.deepEqual(before.fill,original.fill);
   assert.equal(before.run,false);
   await p.locator('#main [data-act="arrive:'+key+'"]').click();
   const running=await state(); assert.equal(running.job,key,key);
   assert.equal(running.phase,key==='Cliffhanger'?'rescueClimb':key==='LeapOfFaith'?'leapPlan':'mini',key);
   const trajectory=await p.evaluate(key=>{
    const before=s.run;siteArrive(key);if(s.run!==before)throw Error('restarted');
    let stages=[];
    for(let i=0;s.run&&i<14;i++){stages.push(s.run.phase);advance()}
    return stages
   },key);
   assert.ok(!trajectory.some(t=>/Desk|Join|Walk|Queue|gate|queue|filler|gap|break|requeue|Ready/.test(t)),key+trajectory);
   if(!['Cliffhanger','LeapOfFaith','MiniCactpot','JumboCactpot'].includes(key))assert.deepEqual(trajectory,['mini'],key);
   assert.equal((await state()).run,false,key);
   assert.equal(await sw.getAttribute('aria-checked'),'true');
  }
  assert.deepEqual((await state()).sites,expected);
  await goTo('SliceIsRight'); await sw.focus();await sw.press('Space');
  assert.equal(await sw.getAttribute('aria-checked'),'false');
  await p.evaluate(()=>siteArrive('SliceIsRight'));assert.equal((await state()).run,false);
  await p.reload(); await p.evaluate(()=>document.fonts.ready);
  const again=await state();assert.equal(again.run,false);assert.deepEqual(again.sites,expected.filter(v=>v!=='SliceIsRight'));
  await goTo('SliceIsRight');assert.equal(await sw.getAttribute('aria-checked'),'false'); await sw.click();
  await p.locator('[data-act="arrive:SliceIsRight"]').click(); await sw.click();
  assert.equal((await state()).run,false);assert.equal(await sw.getAttribute('aria-checked'),'false');
  await goTo('Cliffhanger');
  await p.evaluate(()=>{s.rescueRetry=true;s.rescueDemo=2;siteArrive('Cliffhanger');advance();advance();advance()});
  assert.equal((await state()).run,false,'manual rescue must not rejoin');
  await goTo('FinerMiner');
  await p.evaluate(()=>{s.machineOptions[1].takeBreak=true;s.machineOptions[1].bell=true;s.stops[1]=false;s.machineOptions[1].mgpLimit=true;s.machineOptions[1].mgpGoal=1;siteArrive('FinerMiner')});
  assert.equal((await state()).job,'FinerMiner');
  await p.evaluate(()=>{siteToggle('OutOnALimb');siteArrive('OutOnALimb')});
  assert.equal((await state()).job,'FinerMiner');
  await p.locator('#main [data-act=stop]').click();
  assert.equal(await sw.getAttribute('aria-checked'),'true');
  await goTo('JumboCactpot');
  await p.evaluate(()=>{s.lottoMode=1;s.tickets=1;draw()});
  const data=p.locator('#main [data-ticket]').first();
  await data.fill('20');assert.ok(await p.locator('[data-act="arrive:JumboCactpot"]').isDisabled());
  await data.fill('2026');assert.ok(await p.locator('[data-act="arrive:JumboCactpot"]').isEnabled());
  await p.evaluate(()=>{s.gate.fill(false);go('GateRunner')});
  await p.evaluate(()=>start('gate'));assert.equal((await state()).run,false,'armed != tour');
  await p.evaluate(()=>{s.gate[1]=true;start('gate')});assert.equal((await state()).phase,'gate','tour while manual off');
  await p.evaluate(()=>stop());assert.equal((await state()).sites.includes('SliceIsRight'),false);
  for(const w of [320,400,680,860,1190]){
   await p.setViewportSize({width:w,height:878});
   for(const key of expected){
    await goTo(key);
    const fits=await sw.evaluate(b=>{
     const parent=b.closest('.tags'),wrapper=b.closest('#app'),r=b.getBoundingClientRect(),p=wrapper.getBoundingClientRect();
     return b.clientWidth>=b.scrollWidth-1&&parent.clientWidth>=parent.scrollWidth-1&&r.left>p.left-1&&r.right<p.right+1&&r.width>50&&r.height>18
    });
    assert.ok(fits,w+' switch '+key);
   }
  }
  await p.evaluate(()=>action('reset'));assert.deepEqual((await state()).sites,[]);
  await p.reload();assert.deepEqual((await state()).sites,[]);
  console.log(layout,expected.length,'switches, no start on toggle, no enrollment, no repeat, no wrong-game run, off mid-game, saved prefs, lottery checks, tour isolation, 5 sizes');
  await p.close();
 }
 assert.deepEqual(errors,[]);
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1})
