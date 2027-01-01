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
  return p
 };

 const focus=['像素导览','全景横幅'],sizes=[280,300,312,313,319,320,344,360,379,380,390,410,411,420,437,438,450,462,463,480,490,491,512,540,580,590,591,620,621,668,715,716,720,770,771,800,801,900,901,950,1000,1140,1280,1440];
 const rects = async p=>p.evaluate(()=>{
  const visible=el=>el.clientWidth>0&&el.getBoundingClientRect().width>0;
  const big=document.getElementById('mast'),small=document.getElementById('ribbon'),header=minimized?miniAt('.ribbon-title'):big;
  const out=[];
  for (const el of [header,...header.children]){
   if(!visible(el)||el.matches('.ribbon-flex,.ribbon-detail'))continue;
   const q=el.getBoundingClientRect();
   const ellipsis=minimized&&el.matches('b')&&getComputedStyle(el).textOverflow==='ellipsis'&&el.clientWidth>=24;
   if((el.scrollWidth>el.clientWidth+2&&!ellipsis)||q.left<-.1||q.right>innerWidth+.1)
    out.push([innerWidth,el.className||el.tagName,el.scrollWidth-el.clientWidth,Math.round(q.left),Math.round(q.right),el.textContent.slice(0,18)])
  }
  if(minimized){
   const q=small.getBoundingClientRect(),d=miniAt('.exit-key').getBoundingClientRect();
   const balance=miniAt('.ribbon-balance'),restore=miniAt('.return-key').getBoundingClientRect();
   if(!visible(balance)||balance.textContent!==number(s.mgp)+' 金碟币'||balance.getBoundingClientRect().right>=restore.left||
      header.textContent.split('金碟币').length!==2||Math.abs(restore.y-d.y)>.5)
    out.push([innerWidth,'balance and keys',header.textContent]);
   if (q.left<-.1||q.top<-.1||q.right>innerWidth+.1||q.bottom>innerHeight+.1||d.right>q.right||Math.abs((miniCanvas.width/64)/(miniCanvas.clientWidth/miniCanvas.clientHeight)-1)>.03)
    out.push([innerWidth,'bounds',q.x,q.y,q.width,q.height,d.right,miniCanvas.width])
  }
  return out
 });
 const fold=async p=>{await p.getByRole('button',{name:'最小化',exact:true}).click();await p.locator('#ribbon').waitFor({state:'visible'})};
 const restore=async p=>{await p.getByRole('button',{name:'还原窗口'}).click();await p.locator('#ribbon').waitFor({state:'hidden'})};
 const issues=[];
 for(const layout of focus){
  const p=await page(1180,764,layout);
  assert.deepEqual(await p.evaluate(()=>[minimized,s.run]),[false,null]);
  await fold(p);
  assert.deepEqual(await p.evaluate(()=>[minimized,s.run,miniBox.dataset.task,$('#app').inert]),[true,null,'home',true]);
  await restore(p);assert.equal(await p.evaluate(()=>s.run),null);
  await p.evaluate(()=>{s.mgp=9999999;go('ChocoboRacing');s.count=4;s.type=0;draw()});
  for(const width of sizes){
   await p.setViewportSize({width,height:670});issues.push(...await rects(p))
  }
  await p.setViewportSize({width:1170,height:690});
  await p.locator('button[data-act="start:race"]').first().click();
  await p.evaluate(()=>{if(s.run.phase==='queue')advance();s.run.elapsed=7.5;action('pause');action('page:5')});
  const paused=await p.evaluate(()=>JSON.stringify(s.run));
  await fold(p);await p.waitForTimeout(260);
  assert.deepEqual(await p.evaluate(()=>[s.page,miniBox.dataset.task,miniAt('.ribbon-detail').textContent,miniAt('output').textContent]),[5,'bird','已暂停','41%']);
  const frozen=await p.evaluate(()=>miniCanvas.toDataURL());
  await p.waitForTimeout(310);
  assert.ok(frozen===await p.evaluate(()=>miniCanvas.toDataURL()),'paused changed');
  const knob=p.locator('.ribbon-grip'),k=await knob.boundingBox();
 await knob.hover();assert.equal(await knob.evaluate(n=>getComputedStyle(n).backgroundImage),'none');
 assert.equal(await knob.evaluate(n=>getComputedStyle(n).cursor),'ew-resize');
  await p.mouse.move(k.x+k.width-4,k.y+k.height-4);await p.mouse.down();
  await p.mouse.move(k.x-625,k.y,{steps:12});await p.mouse.up();
  const resized=await p.locator('#ribbon').boundingBox();
  assert.ok(await p.evaluate(()=>{
   const old=s.mgp;
   s.mgp=622193;updateRibbon(performance.now());
   const ok=miniAt('.ribbon-balance').textContent==='622,193 金碟币';
   s.mgp=old;updateRibbon(performance.now());return ok
  }));
  assert.ok(resized.width>=300&&resized.width<=370&&resized.height<130,JSON.stringify(resized));
  issues.push(...await rects(p));
  await knob.focus();await p.keyboard.press('Home');assert.equal((await p.locator('#ribbon').boundingBox()).width,280);
  issues.push(...await rects(p));
  await p.keyboard.press('ArrowRight');assert.equal((await p.locator('#ribbon').boundingBox()).width,312);
  await p.keyboard.press('End');assert.equal((await p.locator('#ribbon').boundingBox()).width,976);
  const box=await p.locator('#ribbon').boundingBox();
  await p.mouse.move(box.x+35,box.y+55);await p.mouse.down();await p.mouse.move(1142,670,{steps:14});await p.mouse.up();
  const next=await p.locator('#ribbon').boundingBox();
  assert.ok(next.x!==box.x&&next.y!==box.y&&next.x+next.width<=1170&&next.y+next.height<=690,'drag clamped');
  await p.locator('#ribbon canvas').dblclick();
  assert.equal(await p.evaluate(()=>minimized),false);assert.equal(await p.evaluate(()=>JSON.stringify(s.run)),paused);
  assert.equal(await p.evaluate(()=>s.page),5);
  await fold(p);await p.keyboard.press('Escape');
  assert.equal(await p.evaluate(()=>minimized),false);
  await p.evaluate(()=>{showRun();s.run.elapsed=6;draw()});
  const fullPct=await p.evaluate(()=>+document.querySelector('.race-strip').dataset.progress);
  await fold(p);assert.ok(Math.abs(+await p.getAttribute('#ribbon','data-progress')-fullPct)<.02);
  await p.evaluate(()=>{window.requestAnimationFrame=()=>0});await p.waitForTimeout(70);
  for(const width of sizes){
   await p.setViewportSize({width,height:640});
   for(const type of ['race','idle','leap','rescue','pause']){
    await p.evaluate(type=>{
     s.run={kind:'race',page:1,phase:'race',elapsed:0,duration:18,done:0,course:0,paused:type==='pause',frozenClock:75};
     if(type==='idle')s.run=null;
     if(type==='leap')Object.assign(s.run,{phase:'leapRun',elapsed:12,label:'自动跳跃 · 收集奖牌',leap:{planned:10,jumps:102}});
     if(type==='rescue')Object.assign(s.run,{phase:'rescueLast',elapsed:11,label:'攀登营救',rescue:{scene:'colossus',name:'巨人柱',jumps:11}});
     moveRibbon();updateRibbon(stageStamp+200,true)
    },type);
    issues.push(...await rects(p));
   }
  }
  console.log(layout,'fold, restore, drag, double click, Escape, pause, settings, '+sizes.length+' widths');
  await p.close()
 }
 console.log('Header and strip overflow',issues.length,JSON.stringify(issues.slice(0,10)));
 assert.equal(issues.length,0);

 const p=await page(1230,764,focus[0]);
 await p.evaluate(()=>{window.requestAnimationFrame=()=>0});await p.waitForTimeout(60);
 const matrix=await p.evaluate(async()=>{
  const wrong=[],seen=new Set();
  const match=async(id,phase,ratio=null)=>{
   updateRibbon(stageStamp+710,true);
   const a=ribbonInfo();
   if(a.id!==id||miniCanvas.dataset.scene!==id||miniBox.dataset.task!==id||s.run?.phase!==phase||
      ratio!=null&&Math.abs(a.p-ratio)>1e-4||!a.name||miniAt('b').textContent!==a.name)wrong.push([id,phase,ratio,a]);
   try{await miniAt('img').decode()}catch(e){wrong.push([id,'icon'])}
   seen.add(a.id)
  };
  const pixelFrames={};
  const buffers=[...ribbonActs,'leap','rescue','colossus','bird'];
  const target=document.createElement('canvas');target.width=480;target.height=64;
  for(const id of buffers){
    let shots=new Set();
    for(let f=0;f<24;f++){
     paintRibbon(target,{id,p:.35,racing:true,track:2},f*92,false,true);
     shots.add(target.toDataURL())
    }
    pixelFrames[id]=shots.size;
    if(shots.size!==24)wrong.push([id,'frames',shots.size]);
  }
  const blank=()=>{s=initial();zoneId='race';lastMiniKey=''};
  blank();miniToggle(true);await match('home',undefined);
  for(const [page,n]of [[4,6],[6,4],[7,1],[8,1],[9,1],[10,1],[11,3]]){
   for(let i=0;i<n;i++){
    blank();s.page=page;
    if(page===4)s.mini=i;if(page===6)s.triad=i;if(page===11)s.solo=i;
    loadArcade();const plan=gamePlan();start('mini');s.run.elapsed=s.run.duration*.25;
    const first=JSON.stringify(s.run);s.page=5;await match(plan.art,'mini',.25);
    if(first!==JSON.stringify(s.run))wrong.push([plan.art,'view mutated task'])
   }
  }
  for(const t of [0,1,2,3,4,5,6,7]){
   blank();s.page=1;s.track=t;s.count=10;s.type=0;start('race');
   await match('bird','queue',0);advance();
   let last=-1000;
   for(const percent of [0,.01,1,24.55,33,51,68,82.31,98,100]){
    s.run.elapsed=percent*s.run.duration/100;
    await match('bird','race',percent/100);
    const h=ribbonInfo(),x=Number(miniCanvas.dataset.bird);
    if(x<last||x!==coursePosition(miniCanvas.width,78,h.p*100,miniCanvas.width-40+40*poleCenter/poleWidth,40)||Number(miniCanvas.dataset.course)!==s.run.course%4
       ||h.rank!==raceReadout().rank||h.energy!==raceReadout().energy)wrong.push(['mismatch',t,percent,x,h]);
    last=x
   }
   const before=s.mgp;advance();await match('bird','queue',0);
   if((t<4&&s.mgp<=before)||(t>=4&&s.mgp!==before)||s.run.done!==1)wrong.push(['result',t,s.run.done])
  }
  blank();s.page=2;s.train=true;
  s.run={kind:'raise',page:2,phase:'train',elapsed:2,duration:4,label:'升级后自动训练'};
  await match('train','train',.5);
  Object.assign(s.run,{phase:'wait',route:gateNames,duration:30,elapsed:0,counts:{}});
  s.wait=false;await match('egg','wait',0);
  s.wait=true;s.fill=[addSlot(4)];await match('air','wait',0);
  s.run.elapsed=7.5;await match('toss','wait',.25);
  s.run.elapsed=14;await match('slice','wait',14/30);
  Object.assign(s.run,{phase:'gap',kind:'gate',label:'等待下一场机遇任务',duration:10,elapsed:5});
  await match('gate','gap',.5);
  for(let i=0;i<12;i++){
   Object.assign(s.run,{phase:'filler',kind:'gate',filler:addSlot(i),duration:6,elapsed:2});
   await match(miniArt[i],'filler',1/3)
  }
  for(let i=0;i<2;i++){
   blank();s.page=11;s.solo=4;s.rescueMap=i;start('rescue');
   const id=s.run.rescue.scene;let trials=0;
   while(s.run&&trials++<18){
    const phase=s.run.phase;s.run.elapsed=s.run.duration*.5;await match(id,phase);
    if(canTakeRescue(s.run)){takeRescue();await match(id,'rescueHold');resumeRescue()}
    advance()
   }
   if(!['rescue','colossus'].includes(id)||s.run)wrong.push([id,'no finish'])
  }
  blank();s.page=11;s.solo=3;s.leapAutoLeave=true;start('leapHere');
  for(let i=0;s.run&&i<14;i++){
   const phase=s.run.phase;s.run.elapsed=s.run.duration*.6;await match('leap',phase);
   if(phase==='leapRun'){
    action('giveBack');await match('leap','leapHold',.6);action('leapContinue');await match('leap','leapRun',.6)
   }
   advance()
  }
  if(s.run)wrong.push(['leap','no finish']);
  blank();s.page=1;s.type=0;s.track=2;start('race');advance();s.run.elapsed=8;s.calm=true;
  updateRibbon(stageStamp+300,true);const still=miniCanvas.toDataURL(),a=miniCanvas.dataset.bird;
  updateRibbon(stageStamp+2100,true);if(still!==miniCanvas.toDataURL())wrong.push(['quiet motion']);
  s.run.elapsed=13;updateRibbon(stageStamp+2200,true);if(+miniCanvas.dataset.bird<=+a)wrong.push(['quiet lost progress']);
  return {seen:[...seen],frames:buffers.length,wrong,count:Object.keys(ribbonAtlas).length,cache:ribbonCache.size}
 });
 console.log('Theatres',matrix.frames,'assets',matrix.count,'cache',matrix.cache,'observed',matrix.seen.join(','),'errors',JSON.stringify(matrix.wrong.slice(0,4)));
 assert.deepEqual(matrix.wrong,[]);assert.equal(matrix.count,149);assert.ok(matrix.cache<=168);
 assert.equal(matrix.seen.length,25);
 await p.close();

 const q=await page(1130,760,focus[0],'#mini');
 const demo=await q.evaluate(()=>new Promise((resolve,reject)=>{
   const seen=new Set(),poses=new Set(),course=[],fails=[],phases=[];
   const start=performance.now();let previous=-Infinity,first=s.mgp;
   const tick=()=>{
    if(!minimized||!s.run)return reject(Error('demo stopped early'));
    const r=s.run,a=ribbonInfo(),now=performance.now(),data=miniCanvas.dataset;
    if(phases.at(-1)!==r.phase)phases.push(r.phase);
    if(r.phase==='race'){
     const x=Number(data.bird);seen.add(Math.floor(a.p*100));poses.add(data.pose);
     // Leave room for the pointed start flag. The finish pole is unchanged.
     const startX=28,finishX=miniCanvas.width-81;
     if((previous===-Infinity && x!==startX)||(a.finished&&x!==finishX)||x<previous||
        Math.abs(+miniBox.dataset.progress-a.p*100)>.15||Math.abs(x-(startX+(finishX-startX)*a.p))>1.1)fails.push([x,a.p]);
     previous=x;if(a.finished)course.push(x)
    }
    if(r.phase==='queue'&&r.done===1)return resolve({phases,poses:poses.size,positions:seen.size,finish:course.length,failures:fails.slice(0,3),done:r.done,progress:a.p,paid:s.mgp>first,ms:now-start});
    if(now-start>38000)return reject(Error('demo timed out '+r.phase));
    requestAnimationFrame(tick);
   };requestAnimationFrame(tick)
 }));
 console.log('Unassisted race',JSON.stringify(demo));
 assert.deepEqual(demo.phases,['queue','race','queue']);assert.deepEqual(demo.failures,[]);
 assert.ok(demo.finish&&demo.poses>=11&&demo.positions>=95&&demo.progress===0&&demo.done===1&&demo.paid&&demo.ms>18000);
 await restore(q);assert.equal(await q.evaluate(()=>s.run.done),1);
 await q.close();
 console.log('PASS ribbon, both layouts, 44 widths, tasks, three courses, background transition, pause, quiet, restore and one unassisted race');
 assert.deepEqual(errors,[]);
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1})
